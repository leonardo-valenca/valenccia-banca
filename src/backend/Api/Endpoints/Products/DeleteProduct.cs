using System.Security.Claims;
using Api.Authentication;
using Application.Products.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class DeleteProduct
    {
        public static async Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new DeleteProductCommand(id, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == ProductErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
