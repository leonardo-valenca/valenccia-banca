using System.Linq.Expressions;
using Application.Abstractions.Persistence;
using Domain.Authentication;
using Domain.Catalog;
using Domain.Common;
using Domain.Customers;
using Domain.Sales;
using Domain.Stock;
using Domain.Stores;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence
{
    public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentStore currentStore)
        : IdentityDbContext<AppIdentityUser, IdentityRole<Guid>, Guid>(options), IUnitOfWork
    {
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        public DbSet<Store> Stores => Set<Store>();

        public DbSet<Category> Categories => Set<Category>();

        public DbSet<Product> Products => Set<Product>();

        public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

        public DbSet<StockMovement> StockMovements => Set<StockMovement>();

        public DbSet<Customer> Customers => Set<Customer>();

        public DbSet<Sale> Sales => Set<Sale>();

        public DbSet<SaleItem> SaleItems => Set<SaleItem>();

        public DbSet<ProductImport> ProductImports => Set<ProductImport>();

        // Read by the query filters on every query, so each one sees the store of its own request.
        private Guid? CurrentStoreId => currentStore.StoreId;

        // With EnableRetryOnFailure, EF Core only accepts a user transaction inside the execution
        // strategy, which may run the whole operation again after a transient failure.
        public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
            where TResult : Result
        {
            var strategy = Database.CreateExecutionStrategy();

            return strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await Database.BeginTransactionAsync(cancellationToken);

                var result = await operation(cancellationToken);

                if (result.IsSuccess)
                    await transaction.CommitAsync(cancellationToken);
                else
                    await transaction.RollbackAsync(cancellationToken);

                return result;
            });
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            EnsureChangesBelongToCurrentStore();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            EnsureChangesBelongToCurrentStore();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
            configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            var storeOwnedTypes = modelBuilder.Model.GetEntityTypes()
                .Select(type => type.ClrType)
                .Where(type => typeof(IStoreOwned).IsAssignableFrom(type))
                .ToList();

            foreach (var type in storeOwnedTypes)
                modelBuilder.Entity(type).HasQueryFilter(OnlyCurrentStore(type));
        }

        // entity => entity.StoreId == CurrentStoreId, built for each type that belongs to a store, so a
        // new one is covered without anyone remembering to add it. Without a session nothing matches.
        private LambdaExpression OnlyCurrentStore(Type entityType)
        {
            var entity = Expression.Parameter(entityType, "entity");
            var storeId = Expression.Convert(Expression.Property(entity, nameof(IStoreOwned.StoreId)), typeof(Guid?));
            var currentStoreId = Expression.Property(Expression.Constant(this), nameof(CurrentStoreId));

            return Expression.Lambda(Expression.Equal(storeId, currentStoreId), entity);
        }

        // The query filters keep other stores' data from being read; this keeps a bug from writing it.
        private void EnsureChangesBelongToCurrentStore()
        {
            if (CurrentStoreId is not { } storeId)
                return;

            foreach (var entry in ChangeTracker.Entries<IStoreOwned>())
            {
                if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && entry.Entity.StoreId != storeId)
                    throw new InvalidOperationException($"A {entry.Metadata.ClrType.Name} of another store cannot be saved in this session.");
            }
        }
    }
}
