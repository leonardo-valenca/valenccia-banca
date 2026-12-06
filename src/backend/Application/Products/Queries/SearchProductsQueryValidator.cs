using FluentValidation;

namespace Application.Products.Queries
{
    public sealed class SearchProductsQueryValidator : AbstractValidator<SearchProductsQuery>
    {
        private const int MaxPageSize = 100;

        public SearchProductsQueryValidator()
        {
            RuleFor(x => x.Search).MaximumLength(100).WithName("Busca");
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Itens por página");
        }
    }
}
