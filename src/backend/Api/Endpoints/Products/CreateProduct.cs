using System.Security.Claims;
using Api.Authentication;
using Application.Products.Commands;
using Application.Products.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class CreateProduct
    {
        public sealed record Request(Guid CategoryId, string ModelCode, string Name, string? Description, decimal Price, IReadOnlyList<NewVariant> Variants);

        public static async Task<Results<Created<ProductResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new CreateProductCommand(
                session.StoreId, session.UserId, request.CategoryId, request.ModelCode, request.Name, request.Description, request.Price, request.Variants);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Created($"/api/products/{result.Value.Id}", result.Value);
        }
    }
}
