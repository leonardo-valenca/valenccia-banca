using Application.Users.Commands;
using Domain.Users;

namespace Application.Tests.Users.Commands;

public class CreateUserCommandValidatorTests
{
    private readonly CreateUserCommandValidator _validator = new();

    private static CreateUserCommand Valid() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "João Souza", "joao@example.com", UserRole.Attendant, "StrongPass1!");

    [Fact]
    public void Validate_ValidCommand_IsValid()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Fact]
    public void Validate_RoleLeftOut_HasError()
    {
        var result = _validator.Validate(Valid() with { Role = default });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Role));
    }

    [Fact]
    public void Validate_InvalidEmailOrEmptyName_HasErrors()
    {
        Assert.False(_validator.Validate(Valid() with { Email = "not-an-email" }).IsValid);
        Assert.False(_validator.Validate(Valid() with { Name = "" }).IsValid);
    }

    [Fact]
    public void Validate_PasswordLongerThan128_HasError()
    {
        Assert.False(_validator.Validate(Valid() with { Password = new string('a', 129) }).IsValid);
    }
}
