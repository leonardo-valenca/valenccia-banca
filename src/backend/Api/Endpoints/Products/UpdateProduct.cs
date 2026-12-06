using Application.Products.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class UpdateProduct
    {
        public sealed record Request(Guid CategoryId, string Name, string? Description, decimal Price);

        public static async Task<Results<NoContent, NotFound, ValidationProblem>> Handle(
            Guid id, Request request, IMediator mediator, CancellationToken cancellationToken)
        {
            var command = new UpdateProductCommand(id, request.CategoryId, request.Name, request.Description, request.Price);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == ProductErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
