using Api.Authentication;
using Application.Authentication.Commands;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class ResetPassword
    {
        public static async Task<Results<NoContent, ValidationProblem>> Handle(
            ResetPasswordCommand request, IMediator mediator, HttpContext httpContext, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(request, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            // The reset revoked every session of the user, so a session cookie this browser holds
            // would only fail at its next refresh.
            AuthCookies.Clear(httpContext.Response);

            return TypedResults.NoContent();
        }
    }
}
