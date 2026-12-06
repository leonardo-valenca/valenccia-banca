using Application.Abstractions.Persistence;
using Application.Common;
using Application.Sales.Responses;
using Domain.Common;
using Mediator;

namespace Application.Sales.Queries
{
    public sealed class SearchSalesQueryHandler(ISaleRepository saleRepository)
        : IRequestHandler<SearchSalesQuery, Result<PagedResponse<SaleListItemResponse>>>
    {
        public async ValueTask<Result<PagedResponse<SaleListItemResponse>>> Handle(SearchSalesQuery request, CancellationToken cancellationToken)
        {
            var search = new SaleSearch(
                request.Search?.Trim(),
                request.CustomerId,
                request.From?.UtcDateTime,
                request.To?.UtcDateTime,
                request.Page,
                request.PageSize);

            return await saleRepository.SearchAsync(search, cancellationToken);
        }
    }
}
