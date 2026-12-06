using Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity
{
    // Seeded by the migrations with fixed ids and stamps, so regenerating the model never produces
    // a spurious data change. Role names match the UserRole members.
    internal static class IdentityRoles
    {
        public static readonly IdentityRole<Guid> Administrator = new()
        {
            Id = Guid.Parse("00661f98-122a-437c-833e-c10a856b74ee"),
            Name = nameof(UserRole.Administrator),
            NormalizedName = nameof(UserRole.Administrator).ToUpperInvariant(),
            ConcurrencyStamp = "abe833f2-5608-44c4-83ce-5c08bd4219bd"
        };

        public static readonly IdentityRole<Guid> Attendant = new()
        {
            Id = Guid.Parse("c0fcee2c-29f9-43fd-86f9-82896f5c68bf"),
            Name = nameof(UserRole.Attendant),
            NormalizedName = nameof(UserRole.Attendant).ToUpperInvariant(),
            ConcurrencyStamp = "47dc1908-a448-4bf1-88f3-89b128bc8fa7"
        };
    }
}
