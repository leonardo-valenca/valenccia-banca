using FluentValidation;

namespace Application.Authentication.Commands
{
    public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(x => x.Email).NotEmpty().WithName("E-mail");
            RuleFor(x => x.Password).NotEmpty().WithName("Senha");
        }
    }
}
