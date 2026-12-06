using Domain.Customers;
using Domain.Stores;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");

            builder.HasKey(c => c.Id);
            builder.Property(c => c.Id).ValueGeneratedNever();

            // Lets sales reference a customer together with its store.
            builder.HasAlternateKey(c => new { c.StoreId, c.Id });

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(Customer.NameMaxLength);

            builder.Property(c => c.Phone)
                .HasMaxLength(Customer.PhoneMaxLength)
                .IsUnicode(false);

            builder.Property(c => c.Email)
                .HasMaxLength(Customer.EmailMaxLength);

            builder.Property(c => c.PreferredChannel)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Ignore(c => c.IsAnonymized);

            builder.HasIndex(c => new { c.StoreId, c.Name });
            builder.HasIndex(c => new { c.StoreId, c.Phone });

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(c => c.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // The key includes the store, so the consent can't be attributed to a user of another store.
            builder.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(c => new { c.StoreId, c.CommercialContactRecordedByUserId })
                .HasPrincipalKey(u => new { u.StoreId, u.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
