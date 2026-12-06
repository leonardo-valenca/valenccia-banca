using Application.Common;
using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    // Search matches the product name, its model code or any of its SKUs.
    public sealed record SearchProductsQuery(string? Search, Guid? CategoryId, bool? IsActive, int Page, int PageSize)
        : IRequest<Result<PagedResponse<ProductListItemResponse>>>;
}
