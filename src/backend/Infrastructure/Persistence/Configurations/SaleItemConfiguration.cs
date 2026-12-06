using Domain.Catalog;
using Domain.Sales;
using Domain.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
    {
        public void Configure(EntityTypeBuilder<SaleItem> builder)
        {
            builder.ToTable("SaleItems", table =>
            {
                table.HasCheckConstraint("CK_SaleItems_Quantity", "[Quantity] > 0");
                table.HasCheckConstraint("CK_SaleItems_UnitPrice", "[UnitPrice] > 0");
            });

            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id).ValueGeneratedNever();

            builder.Property(i => i.UnitPrice)
                .HasPrecision(10, 2);

            builder.HasIndex(i => new { i.SaleId, i.VariantId }).IsUnique();

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(i => i.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict keeps a variant that was sold from being deleted.
            builder.HasOne<ProductVariant>()
                .WithMany()
                .HasForeignKey(i => new { i.StoreId, i.VariantId })
                .HasPrincipalKey(v => new { v.StoreId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
