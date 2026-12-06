using System.Security.Claims;
using Api.Authentication;
using Application.Categories.Commands;
using Application.Categories.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Categories
{
    public static class CreateCategory
    {
        public sealed record Request(string Name);

        public static async Task<Results<Created<CategoryResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new CreateCategoryCommand(session.StoreId, request.Name), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Created((string?)null, result.Value);
        }
    }
}
