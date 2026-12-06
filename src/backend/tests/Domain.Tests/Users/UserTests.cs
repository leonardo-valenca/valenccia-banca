using Domain.Users;

namespace Domain.Tests.Users;

public class UserTests
{
    private static readonly Email ValidEmail = Email.Create("user@example.com").Value;

    [Fact]
    public void Create_ValidValues_ReturnsActiveUserOfTheStore()
    {
        var storeId = Guid.NewGuid();

        var result = User.Create(storeId, "  Maria Silva ", ValidEmail, UserRole.Attendant);

        Assert.True(result.IsSuccess);
        Assert.Equal(storeId, result.Value.StoreId);
        Assert.Equal("Maria Silva", result.Value.Name);
        Assert.Equal(UserRole.Attendant, result.Value.Role);
        Assert.True(result.Value.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithoutName_Fails(string? name)
    {
        var result = User.Create(Guid.NewGuid(), name, ValidEmail, UserRole.Attendant);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NameEmpty, result.Error);
    }

    [Fact]
    public void Create_NameLongerThanLimit_Fails()
    {
        var result = User.Create(Guid.NewGuid(), new string('a', User.NameMaxLength + 1), ValidEmail, UserRole.Attendant);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NameTooLong, result.Error);
    }

    [Fact]
    public void Create_UndefinedRole_Fails()
    {
        // The value a request gets when it leaves the role out.
        var result = User.Create(Guid.NewGuid(), "Maria", ValidEmail, default);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.RoleInvalid, result.Error);
    }

    [Fact]
    public void FromPersistence_RoundTripsGivenValues()
    {
        var id = Guid.NewGuid();
        var storeId = Guid.NewGuid();
        var createdAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var user = User.FromPersistence(id, storeId, ValidEmail, "Maria", UserRole.Administrator, isActive: false, createdAtUtc);

        Assert.Equal(id, user.Id);
        Assert.Equal(storeId, user.StoreId);
        Assert.Equal(ValidEmail, user.Email);
        Assert.Equal("Maria", user.Name);
        Assert.Equal(UserRole.Administrator, user.Role);
        Assert.False(user.IsActive);
        Assert.Equal(createdAtUtc, user.CreatedAtUtc);
    }
}
