using Domain.Catalog;
using FluentValidation;

namespace Application.Categories.Commands
{
    public sealed class RenameCategoryCommandValidator : AbstractValidator<RenameCategoryCommand>
    {
        public RenameCategoryCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Category.NameMaxLength).WithName("Nome da categoria");
        }
    }
}
