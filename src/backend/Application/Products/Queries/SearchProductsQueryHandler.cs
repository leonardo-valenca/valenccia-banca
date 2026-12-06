using Application.Abstractions.Persistence;
using Application.Common;
using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    public sealed class SearchProductsQueryHandler(IProductRepository productRepository)
        : IRequestHandler<SearchProductsQuery, Result<PagedResponse<ProductListItemResponse>>>
    {
        public async ValueTask<Result<PagedResponse<ProductListItemResponse>>> Handle(SearchProductsQuery request, CancellationToken cancellationToken)
        {
            var search = new ProductSearch(request.Search?.Trim(), request.CategoryId, request.IsActive, request.Page, request.PageSize);
            return await productRepository.SearchAsync(search, cancellationToken);
        }
    }
}
