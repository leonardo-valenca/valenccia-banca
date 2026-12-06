using System.Security.Claims;
using Api.Authentication;
using Application.Authentication.Commands;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class ChangePassword
    {
        public sealed record Request(string CurrentPassword, string NewPassword);

        public static async Task<Results<NoContent, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, HttpContext httpContext, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new ChangePasswordCommand(session.UserId, request.CurrentPassword, request.NewPassword);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            // The handler revoked every session, this one included.
            AuthCookies.Clear(httpContext.Response);

            return TypedResults.NoContent();
        }
    }
}
