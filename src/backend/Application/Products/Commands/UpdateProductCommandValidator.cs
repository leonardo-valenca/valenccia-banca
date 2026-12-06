using Domain.Catalog;
using FluentValidation;

namespace Application.Products.Commands
{
    public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
    {
        public UpdateProductCommandValidator()
        {
            RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Escolha a categoria.");
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Product.NameMaxLength).WithName("Nome do produto");
            RuleFor(x => x.Description).MaximumLength(Product.DescriptionMaxLength).WithName("Descrição");
            RuleFor(x => x.Price).GreaterThan(0).WithName("Preço de venda");
        }
    }
}
