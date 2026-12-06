using Domain.Sales;
using Domain.Stock;
using FluentValidation;

namespace Application.Sales.Commands
{
    public sealed class RegisterSaleCommandValidator : AbstractValidator<RegisterSaleCommand>
    {
        public RegisterSaleCommandValidator()
        {
            RuleFor(x => x.PaymentMethod).NotNull().IsInEnum().WithMessage("Escolha a forma de pagamento.");

            RuleFor(x => x.Items)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Inclua ao menos um item na venda.")
                .Must(items => items.Count <= Sale.MaxItems).WithMessage($"Uma venda pode ter no máximo {Sale.MaxItems} itens.")
                .Must(items => items.All(item => item is not null)).WithMessage("Inclua ao menos um item na venda.")
                .Must(items => items.Select(item => item.VariantId).Distinct().Count() == items.Count)
                .WithMessage("Cada variante deve aparecer uma vez na venda. Junte as quantidades em um só item.");

            RuleForEach(x => x.Items).ChildRules(item =>
                item.RuleFor(line => line.Quantity)
                    .InclusiveBetween(1, StockMovement.MaxQuantity)
                    .WithMessage("Informe uma quantidade inteira de 1 a 9.999 para cada item."))
                .When(x => x.Items is not null && x.Items.All(item => item is not null));
        }
    }
}
