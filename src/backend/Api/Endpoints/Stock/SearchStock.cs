using Application.Common;
using Application.Stock.Queries;
using Application.Stock.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stock
{
    public static class SearchStock
    {
        // Paged by product, each with its matching variants and their balances.
        public static async Task<Results<Ok<PagedResponse<StockProductResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            string? search = null,
            Guid? categoryId = null,
            bool? isActive = null,
            bool lowStock = false,
            int page = 1,
            int pageSize = 10)
        {
            var result = await mediator.Send(new SearchStockQuery(search, categoryId, isActive, lowStock, page, pageSize), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
