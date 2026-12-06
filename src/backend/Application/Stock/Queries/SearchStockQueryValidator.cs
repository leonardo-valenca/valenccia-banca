using FluentValidation;

namespace Application.Stock.Queries
{
    public sealed class SearchStockQueryValidator : AbstractValidator<SearchStockQuery>
    {
        private const int MaxPageSize = 50;

        public SearchStockQueryValidator()
        {
            RuleFor(x => x.Search).MaximumLength(100).WithName("Busca");
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Produtos por página");
        }
    }
}
