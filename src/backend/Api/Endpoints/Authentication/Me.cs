using System.Security.Claims;
using Api.Authentication;
using Application.Authentication.Queries;
using Application.Authentication.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class Me
    {
        public static async Task<Results<Ok<AuthenticationResponse>, UnauthorizedHttpResult>> Handle(
            ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new GetCurrentUserQuery(session.UserId), cancellationToken);

            // Fails for a user deactivated after this access token was issued.
            return result.IsSuccess
                ? TypedResults.Ok(result.Value)
                : TypedResults.Unauthorized();
        }
    }
}
