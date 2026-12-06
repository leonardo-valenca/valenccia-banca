using System.Security.Claims;
using Api.Authentication;
using Application.Products.Commands;
using Application.Products.Responses;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class AddVariants
    {
        public sealed record Request(IReadOnlyList<NewVariant> Variants);

        // Answers with the whole product, so the client shows the variants in their final order.
        public static async Task<Results<Ok<ProductResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new AddVariantsCommand(id, request.Variants, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == ProductErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
