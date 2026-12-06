using Domain.Customers;
using Domain.Sales;
using Domain.Stores;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
    {
        public void Configure(EntityTypeBuilder<Sale> builder)
        {
            builder.ToTable("Sales", table =>
            {
                table.HasCheckConstraint("CK_Sales_Number", "[Number] >= 1");
                table.HasCheckConstraint("CK_Sales_Total", "[Total] >= 0");
            });

            builder.HasKey(s => s.Id);
            builder.Property(s => s.Id).ValueGeneratedNever();

            // Lets items and stock movements reference a sale together with its store.
            builder.HasAlternateKey(s => new { s.StoreId, s.Id });

            // Also what SaleRepository locks to hand out the next number of a store.
            builder.HasIndex(s => new { s.StoreId, s.Number }).IsUnique();
            builder.HasIndex(s => new { s.StoreId, s.CreatedAtUtc });

            builder.Property(s => s.PaymentMethod)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(s => s.Total)
                .HasPrecision(14, 2);

            builder.Property(s => s.CancellationReason)
                .HasMaxLength(Sale.CancellationReasonMaxLength);

            builder.Ignore(s => s.IsCancelled);

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(s => s.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // The keys include the store, so a sale can't point to a customer or a user of another store.
            // Restrict keeps a customer with purchases from being deleted.
            builder.HasOne<Customer>()
                .WithMany()
                .HasForeignKey(s => new { s.StoreId, s.CustomerId })
                .HasPrincipalKey(c => new { c.StoreId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(s => new { s.StoreId, s.CreatedByUserId })
                .HasPrincipalKey(u => new { u.StoreId, u.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(s => new { s.StoreId, s.CancelledByUserId })
                .HasPrincipalKey(u => new { u.StoreId, u.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(s => s.Items)
                .WithOne()
                .HasForeignKey(i => new { i.StoreId, i.SaleId })
                .HasPrincipalKey(s => new { s.StoreId, s.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(s => s.Items)
                .HasField("_items")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
