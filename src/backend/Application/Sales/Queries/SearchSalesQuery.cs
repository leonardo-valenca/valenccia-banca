using Application.Common;
using Application.Sales.Responses;
using Domain.Common;
using Mediator;

namespace Application.Sales.Queries
{
    // Search matches the sale number or the customer's name. To is exclusive.
    public sealed record SearchSalesQuery(
        string? Search, Guid? CustomerId, DateTimeOffset? From, DateTimeOffset? To, int Page, int PageSize)
        : IRequest<Result<PagedResponse<SaleListItemResponse>>>;
}
