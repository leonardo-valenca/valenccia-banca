using Application.Common;
using Application.Customers.Responses;
using Domain.Common;
using Mediator;

namespace Application.Customers.Queries
{
    // Search matches the name, the email, or the phone when typed like one.
    public sealed record SearchCustomersQuery(string? Search, bool? IsActive, int Page, int PageSize)
        : IRequest<Result<PagedResponse<CustomerListItemResponse>>>;
}
