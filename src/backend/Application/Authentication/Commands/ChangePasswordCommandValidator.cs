using FluentValidation;

namespace Application.Authentication.Commands
{
    public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
    {
        public ChangePasswordCommandValidator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty().WithName("Senha atual");

            // Length and character rules come from Identity's PasswordOptions in
            // Infrastructure.DependencyInjection. The cap here bounds the cost of hashing.
            RuleFor(x => x.NewPassword)
                .NotEmpty().WithName("Nova senha")
                .MaximumLength(128)
                .NotEqual(x => x.CurrentPassword).WithMessage("A nova senha deve ser diferente da senha atual.");
        }
    }
}
