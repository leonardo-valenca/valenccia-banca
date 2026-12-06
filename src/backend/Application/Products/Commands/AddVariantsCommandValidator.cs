using Domain.Stock;
using FluentValidation;

namespace Application.Products.Commands
{
    public sealed class AddVariantsCommandValidator : AbstractValidator<AddVariantsCommand>
    {
        public AddVariantsCommandValidator()
        {
            RuleFor(x => x.Variants).NotEmpty().WithMessage("Inclua ao menos uma variante.")
                .Must(variants => variants.Count <= ProductLimits.MaxVariantsPerRequest)
                .WithMessage($"Envie no máximo {ProductLimits.MaxVariantsPerRequest} variantes de cada vez.");
            RuleForEach(x => x.Variants).NotNull().ChildRules(variant =>
                variant.RuleFor(v => v.InitialStock)
                    .InclusiveBetween(0, StockMovement.MaxQuantity)
                    .WithMessage("O estoque inicial deve ser um número inteiro de 0 a 9.999."));
        }
    }
}
