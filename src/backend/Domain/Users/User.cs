using Domain.Common;

namespace Domain.Users
{
    public sealed class User
    {
        public const int NameMaxLength = 100;

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public Email Email { get; private set; } = null!;

        public string Name { get; private set; } = null!;

        public UserRole Role { get; private set; }

        public bool IsActive { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        private User(Guid id, Guid storeId, Email email, string name, UserRole role, bool isActive, DateTime createdAtUtc)
        {
            Id = id;
            StoreId = storeId;
            Email = email;
            Name = name;
            Role = role;
            IsActive = isActive;
            CreatedAtUtc = createdAtUtc;
        }

        public static Result<User> Create(Guid storeId, string? name, Email email, UserRole role)
        {
            var trimmedName = name?.Trim();

            if (string.IsNullOrEmpty(trimmedName))
                return Result.Failure<User>(UserErrors.NameEmpty);

            if (trimmedName.Length > NameMaxLength)
                return Result.Failure<User>(UserErrors.NameTooLong);

            if (!Enum.IsDefined(role))
                return Result.Failure<User>(UserErrors.RoleInvalid);

            return new User(Guid.NewGuid(), storeId, email, trimmedName, role, isActive: true, DateTime.UtcNow);
        }

        public static User FromPersistence(Guid id, Guid storeId, Email email, string name, UserRole role, bool isActive, DateTime createdAtUtc)
        {
            return new User(id, storeId, email, name, role, isActive, createdAtUtc);
        }
    }
}
