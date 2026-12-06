using Application.Common;
using Application.Stock.Responses;
using Domain.Common;
using Domain.Stock;
using Mediator;

namespace Application.Stock.Queries
{
    // From is inclusive and To exclusive, so the client sends the start of the day after the last
    // day it wants, in its own time zone.
    public sealed record SearchStockMovementsQuery(
        Guid? VariantId,
        string? Search,
        StockMovementType? Type,
        DateTimeOffset? From,
        DateTimeOffset? To,
        int Page,
        int PageSize) : IRequest<Result<PagedResponse<StockMovementResponse>>>;
}
