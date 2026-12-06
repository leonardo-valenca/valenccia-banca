using Application.Products.Queries;
using Application.Products.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class GetVariantValues
    {
        public static async Task<Ok<VariantValuesResponse>> Handle(IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetVariantValuesQuery(), cancellationToken);
            return TypedResults.Ok(result.Value);
        }
    }
}
