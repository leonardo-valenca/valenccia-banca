using Domain.Catalog;
using Domain.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");

            builder.HasKey(c => c.Id);
            builder.Property(c => c.Id).ValueGeneratedNever();

            // Lets products reference a category together with its store. See ProductConfiguration.
            builder.HasAlternateKey(c => new { c.StoreId, c.Id });

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(Category.NameMaxLength);

            // The database collation ignores case, so "Camisetas" and "camisetas" clash.
            builder.HasIndex(c => new { c.StoreId, c.Name }).IsUnique();

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(c => c.StoreId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
