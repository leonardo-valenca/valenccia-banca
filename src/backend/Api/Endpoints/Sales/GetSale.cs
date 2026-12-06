using Application.Sales.Queries;
using Application.Sales.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Sales
{
    public static class GetSale
    {
        public static async Task<Results<Ok<SaleResponse>, NotFound>> Handle(Guid id, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetSaleQuery(id), cancellationToken);

            // Also the answer for a sale of another store, which must look the same as one that doesn't exist.
            if (result.IsFailure)
                return TypedResults.NotFound();

            return TypedResults.Ok(result.Value);
        }
    }
}
