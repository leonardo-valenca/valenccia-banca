using Domain.Stores;
using Domain.Users;
using FluentValidation;

namespace Application.Stores.Commands
{
    public sealed class ProvisionStoreCommandValidator : AbstractValidator<ProvisionStoreCommand>
    {
        public ProvisionStoreCommandValidator()
        {
            RuleFor(x => x.StoreName).NotEmpty().MaximumLength(Store.NameMaxLength).WithName("Nome da loja");
            RuleFor(x => x.AdministratorName).NotEmpty().MaximumLength(User.NameMaxLength).WithName("Nome do administrador");
            RuleFor(x => x.AdministratorEmail).NotEmpty().EmailAddress().WithName("E-mail do administrador");

            // Length and character rules come from Identity's PasswordOptions. The cap bounds the cost of hashing.
            RuleFor(x => x.AdministratorPassword).NotEmpty().MaximumLength(128).WithName("Senha do administrador");
        }
    }
}
