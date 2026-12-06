using Application.Common;
using Application.Stock.Queries;
using Application.Stock.Responses;
using Domain.Stock;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stock
{
    public static class SearchStockMovements
    {
        public static async Task<Results<Ok<PagedResponse<StockMovementResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            Guid? variantId = null,
            string? search = null,
            StockMovementType? type = null,
            DateTimeOffset? from = null,
            DateTimeOffset? to = null,
            int page = 1,
            int pageSize = 20)
        {
            var query = new SearchStockMovementsQuery(variantId, search, type, from, to, page, pageSize);
            var result = await mediator.Send(query, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
