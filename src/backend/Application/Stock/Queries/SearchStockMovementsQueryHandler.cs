using Application.Abstractions.Persistence;
using Application.Common;
using Application.Stock.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stock.Queries
{
    public sealed class SearchStockMovementsQueryHandler(IStockRepository stockRepository)
        : IRequestHandler<SearchStockMovementsQuery, Result<PagedResponse<StockMovementResponse>>>
    {
        public async ValueTask<Result<PagedResponse<StockMovementResponse>>> Handle(SearchStockMovementsQuery request, CancellationToken cancellationToken)
        {
            var search = new StockMovementSearch(
                request.VariantId,
                request.Search?.Trim(),
                request.Type,
                request.From?.UtcDateTime,
                request.To?.UtcDateTime,
                request.Page,
                request.PageSize);

            return await stockRepository.SearchMovementsAsync(search, cancellationToken);
        }
    }
}
