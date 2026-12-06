using Domain.Stores;
using FluentValidation;

namespace Application.Stores.Commands
{
    public sealed class RenameStoreCommandValidator : AbstractValidator<RenameStoreCommand>
    {
        public RenameStoreCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Store.NameMaxLength).WithName("Nome da loja");
        }
    }
}
