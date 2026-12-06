using Domain.Users;
using FluentValidation;

namespace Application.Users.Commands
{
    public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(User.NameMaxLength).WithName("Nome");
            RuleFor(x => x.Email).NotEmpty().EmailAddress().WithName("E-mail");
            RuleFor(x => x.Role).IsInEnum().WithName("Perfil");

            // Length and character rules come from Identity's PasswordOptions. The cap bounds the cost of hashing.
            RuleFor(x => x.Password).NotEmpty().MaximumLength(128).WithName("Senha inicial");
        }
    }
}
