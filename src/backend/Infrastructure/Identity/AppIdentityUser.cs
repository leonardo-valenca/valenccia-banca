using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity
{
    public sealed class AppIdentityUser : IdentityUser<Guid>
    {
        public Guid StoreId { get; set; }

        public string Name { get; set; } = null!;

        public bool IsActive { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
