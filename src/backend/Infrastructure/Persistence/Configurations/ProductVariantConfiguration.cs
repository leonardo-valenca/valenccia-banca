using Domain.Catalog;
using Domain.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
    {
        public void Configure(EntityTypeBuilder<ProductVariant> builder)
        {
            // The last guard against a negative balance, if a change ever skips the domain rules.
            builder.ToTable("ProductVariants", table =>
                table.HasCheckConstraint("CK_ProductVariants_StockQuantity", "[StockQuantity] >= 0"));

            builder.HasKey(v => v.Id);

            // The domain assigns the id. Without this, EF takes a new variant added to a loaded product
            // for an existing row, because its key is already set, and updates instead of inserting.
            builder.Property(v => v.Id).ValueGeneratedNever();

            // Lets stock movements reference a variant together with its store.
            builder.HasAlternateKey(v => new { v.StoreId, v.Id });

            builder.Property(v => v.Color)
                .IsRequired()
                .HasMaxLength(ProductVariant.ColorMaxLength);

            builder.Property(v => v.Size)
                .IsRequired()
                .HasMaxLength(ProductVariant.SizeMaxLength);

            builder.Property(v => v.Sku)
                .IsRequired()
                .HasMaxLength(ProductVariant.SkuMaxLength);

            builder.HasIndex(v => new { v.StoreId, v.Sku }).IsUnique();
            builder.HasIndex(v => new { v.ProductId, v.Color, v.Size }).IsUnique();

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(v => v.StoreId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
