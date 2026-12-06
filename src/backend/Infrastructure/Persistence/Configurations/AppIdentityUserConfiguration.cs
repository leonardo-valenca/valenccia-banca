using Domain.Stores;
using Domain.Users;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class AppIdentityUserConfiguration : IEntityTypeConfiguration<AppIdentityUser>
    {
        public void Configure(EntityTypeBuilder<AppIdentityUser> builder)
        {
            builder.Property(u => u.Name)
                .IsRequired()
                .HasMaxLength(User.NameMaxLength);

            // Restrict: a store is never deleted while it still has users, since their records
            // would lose their author.
            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(u => u.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(u => u.StoreId);

            // Lets records name their author together with the store, so the author is always a
            // user of the same store.
            builder.HasAlternateKey(u => new { u.StoreId, u.Id });
        }
    }
}
