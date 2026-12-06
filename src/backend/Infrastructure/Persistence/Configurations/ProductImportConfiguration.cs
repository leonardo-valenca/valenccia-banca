using Domain.Catalog;
using Domain.Stores;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class ProductImportConfiguration : IEntityTypeConfiguration<ProductImport>
    {
        public void Configure(EntityTypeBuilder<ProductImport> builder)
        {
            builder.ToTable("ProductImports");

            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id).ValueGeneratedNever();

            // Lets stock movements reference an import together with its store.
            builder.HasAlternateKey(i => new { i.StoreId, i.Id });

            builder.Property(i => i.FileName)
                .IsRequired()
                .HasMaxLength(ProductImport.FileNameMaxLength);

            builder.HasIndex(i => new { i.StoreId, i.CreatedAtUtc });

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(i => i.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(i => new { i.StoreId, i.CreatedByUserId })
                .HasPrincipalKey(u => new { u.StoreId, u.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
