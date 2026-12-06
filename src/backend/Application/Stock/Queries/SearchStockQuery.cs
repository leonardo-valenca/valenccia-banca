using Application.Common;
using Application.Stock.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stock.Queries
{
    // IsActive true lists variants that can be sold: the variant and its product are active. LowStock
    // lists those of them with a balance below the store's low stock threshold.
    public sealed record SearchStockQuery(string? Search, Guid? CategoryId, bool? IsActive, bool LowStock, int Page, int PageSize)
        : IRequest<Result<PagedResponse<StockProductResponse>>>;
}
