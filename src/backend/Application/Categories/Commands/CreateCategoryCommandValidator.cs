using Domain.Catalog;
using FluentValidation;

namespace Application.Categories.Commands
{
    public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
    {
        public CreateCategoryCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Category.NameMaxLength).WithName("Nome da categoria");
        }
    }
}
