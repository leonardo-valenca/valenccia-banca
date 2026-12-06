using Application.Abstractions.Persistence;
using Application.Common;
using Application.Products;
using Application.Stock.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stock.Queries
{
    public sealed class SearchStockQueryHandler(IStockRepository stockRepository)
        : IRequestHandler<SearchStockQuery, Result<PagedResponse<StockProductResponse>>>
    {
        public async ValueTask<Result<PagedResponse<StockProductResponse>>> Handle(SearchStockQuery request, CancellationToken cancellationToken)
        {
            var search = new StockSearch(
                request.Search?.Trim(), request.CategoryId, request.IsActive, request.LowStock, request.Page, request.PageSize);
            var page = await stockRepository.SearchBalancesAsync(search, cancellationToken);

            var items = page.Items
                .Select(product => product with
                {
                    Variants = VariantOrder.Sort(product.Variants, variant => variant.Color, variant => variant.Size)
                })
                .ToList();

            return page with { Items = items };
        }
    }
}
