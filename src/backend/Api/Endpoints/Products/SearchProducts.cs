using Application.Common;
using Application.Products.Queries;
using Application.Products.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class SearchProducts
    {
        public static async Task<Results<Ok<PagedResponse<ProductListItemResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            string? search = null,
            Guid? categoryId = null,
            bool? isActive = null,
            int page = 1,
            int pageSize = 20)
        {
            var result = await mediator.Send(new SearchProductsQuery(search, categoryId, isActive, page, pageSize), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
