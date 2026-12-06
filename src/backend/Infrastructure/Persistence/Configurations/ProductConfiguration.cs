using Domain.Catalog;
using Domain.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id).ValueGeneratedNever();
            builder.HasAlternateKey(p => new { p.StoreId, p.Id });

            builder.Property(p => p.ModelCode)
                .IsRequired()
                .HasMaxLength(Product.ModelCodeMaxLength);

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(Product.NameMaxLength);

            builder.Property(p => p.Description)
                .HasMaxLength(Product.DescriptionMaxLength);

            builder.Property(p => p.Price)
                .HasPrecision(10, 2);

            builder.HasIndex(p => new { p.StoreId, p.ModelCode }).IsUnique();
            builder.HasIndex(p => new { p.StoreId, p.Name });

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(p => p.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // The keys include the store, so the database itself refuses a product in another store's
            // category, or a variant under another store's product.
            builder.HasOne<Category>()
                .WithMany()
                .HasForeignKey(p => new { p.StoreId, p.CategoryId })
                .HasPrincipalKey(c => new { c.StoreId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(p => p.Variants)
                .WithOne()
                .HasForeignKey(v => new { v.StoreId, v.ProductId })
                .HasPrincipalKey(p => new { p.StoreId, p.Id })
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(p => p.Variants)
                .HasField("_variants")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
