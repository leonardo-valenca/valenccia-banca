using Domain.Users;
using FluentValidation;

namespace Application.Authentication.Commands
{
    public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
    {
        public ResetPasswordCommandValidator()
        {
            // Both come from the emailed link, so a problem with either one means the link is bad.
            RuleFor(x => x.UserId).NotEmpty().WithMessage(UserErrors.InvalidResetToken.Message);
            RuleFor(x => x.Token).NotEmpty().MaximumLength(1024).WithMessage(UserErrors.InvalidResetToken.Message);

            // Length and character rules come from Identity's PasswordOptions in
            // Infrastructure.DependencyInjection. The cap here bounds the cost of hashing.
            RuleFor(x => x.NewPassword).NotEmpty().WithName("Nova senha").MaximumLength(128);
        }
    }
}
