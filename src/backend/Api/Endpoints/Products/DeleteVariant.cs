using System.Security.Claims;
using Api.Authentication;
using Application.Products.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class DeleteVariant
    {
        public static async Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, Guid variantId, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new DeleteVariantCommand(id, variantId, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == ProductErrors.NotFound || result.Error == ProductErrors.VariantNotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
