using Domain.Stores;
using Domain.Users;

namespace Application.Tests;

internal static class TestUsers
{
    public static Store Store(string name = "Loja Centro") => Domain.Stores.Store.Create(name).Value;

    public static User InStore(Store store, UserRole role = UserRole.Attendant, bool isActive = true, string email = "user@example.com") =>
        User.FromPersistence(Guid.NewGuid(), store.Id, Email.Create(email).Value, "Maria Silva", role, isActive, DateTime.UtcNow);
}
