using FluentValidation;

namespace Application.Sales.Queries
{
    public sealed class SearchSalesQueryValidator : AbstractValidator<SearchSalesQuery>
    {
        private const int MaxPageSize = 100;

        public SearchSalesQueryValidator()
        {
            RuleFor(x => x.Search).MaximumLength(100).WithName("Busca");
            RuleFor(x => x.To)
                .GreaterThan(x => x.From)
                .When(x => x.From is not null && x.To is not null)
                .WithMessage("A data final deve ser igual ou posterior à inicial.");
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Itens por página");
        }
    }
}
