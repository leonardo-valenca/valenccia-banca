using FluentValidation;

namespace Application.Customers.Queries
{
    public sealed class SearchInactiveCustomersQueryValidator : AbstractValidator<SearchInactiveCustomersQuery>
    {
        // Ten years, far more than any store would ask for.
        private const int MaxDays = 3650;
        private const int MaxPageSize = 100;

        public SearchInactiveCustomersQueryValidator()
        {
            RuleFor(x => x.Days)
                .InclusiveBetween(1, MaxDays)
                .WithMessage("Informe um período de 1 a 3.650 dias.");
            RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Itens por página");
        }
    }
}
