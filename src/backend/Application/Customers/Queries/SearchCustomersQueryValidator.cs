using FluentValidation;

namespace Application.Customers.Queries
{
    public sealed class SearchCustomersQueryValidator : AbstractValidator<SearchCustomersQuery>
    {
        private const int MaxPageSize = 100;

        public SearchCustomersQueryValidator()
        {
            RuleFor(x => x.Search).MaximumLength(100).WithName("Busca");
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Itens por página");
        }
    }
}
