using Application.Products.Queries;
using Application.Products.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class GetProduct
    {
        public static async Task<Results<Ok<ProductResponse>, NotFound>> Handle(Guid id, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetProductQuery(id), cancellationToken);

            // Also the answer for a product of another store, which must look the same as one that doesn't exist.
            if (result.IsFailure)
                return TypedResults.NotFound();

            return TypedResults.Ok(result.Value);
        }
    }
}
