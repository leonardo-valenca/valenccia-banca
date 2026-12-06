using Domain.Catalog;
using Domain.Stock;
using FluentValidation;

namespace Application.Products.Commands
{
    public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
    {
        public CreateProductCommandValidator()
        {
            RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Escolha a categoria.");
            RuleFor(x => x.ModelCode).NotEmpty().MaximumLength(Product.ModelCodeMaxLength).WithName("Código do modelo");
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Product.NameMaxLength).WithName("Nome do produto");
            RuleFor(x => x.Description).MaximumLength(Product.DescriptionMaxLength).WithName("Descrição");
            RuleFor(x => x.Price).GreaterThan(0).WithName("Preço de venda");

            // Color, size and SKU rules live in the domain, which also normalizes the values.
            RuleFor(x => x.Variants).NotNull()
                .Must(variants => variants.Count <= ProductLimits.MaxVariantsPerRequest)
                .WithMessage($"Envie no máximo {ProductLimits.MaxVariantsPerRequest} variantes de cada vez.");
            RuleForEach(x => x.Variants).NotNull().ChildRules(variant =>
                variant.RuleFor(v => v.InitialStock)
                    .InclusiveBetween(0, StockMovement.MaxQuantity)
                    .WithMessage("O estoque inicial deve ser um número inteiro de 0 a 9.999."));
        }
    }
}
