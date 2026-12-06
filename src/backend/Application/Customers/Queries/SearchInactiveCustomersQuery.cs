using Application.Common;
using Application.Customers.Responses;
using Domain.Common;
using Mediator;

namespace Application.Customers.Queries
{
    // Customers who bought before but not in the last Days days.
    public sealed record SearchInactiveCustomersQuery(int Days, bool OnlyAcceptingContact, int Page, int PageSize)
        : IRequest<Result<PagedResponse<InactiveCustomerResponse>>>;
}
