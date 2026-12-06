using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence
{
    public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Database")
                ?? "Server=localhost;Database=Valenccia;Integrated Security=True;TrustServerCertificate=True";

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new AppDbContext(optionsBuilder.Options, new NoStore());
        }

        // The EF tools only build the model and run migrations, which never read data owned by a store.
        private sealed class NoStore : ICurrentStore
        {
            public Guid? StoreId => null;
        }
    }
}
