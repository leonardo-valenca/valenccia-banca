using Application.Common;
using Application.Sales.Queries;
using Application.Sales.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Sales
{
    public static class SearchSales
    {
        public static async Task<Results<Ok<PagedResponse<SaleListItemResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            string? search = null,
            Guid? customerId = null,
            DateTimeOffset? from = null,
            DateTimeOffset? to = null,
            int page = 1,
            int pageSize = 20)
        {
            var result = await mediator.Send(new SearchSalesQuery(search, customerId, from, to, page, pageSize), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
