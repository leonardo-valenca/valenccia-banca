using Api.Authentication;
using Application.Authentication.Commands;
using Application.Authentication.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class Refresh
    {
        public static async Task<Results<Ok<AuthenticationResponse>, UnauthorizedHttpResult>> Handle(
            IMediator mediator, HttpContext httpContext, CancellationToken cancellationToken)
        {
            if (!httpContext.Request.Cookies.TryGetValue(AuthCookies.RefreshToken, out var refreshToken) || string.IsNullOrEmpty(refreshToken))
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new RefreshCommand(refreshToken), cancellationToken);

            if (result.IsFailure)
            {
                AuthCookies.Clear(httpContext.Response);
                return TypedResults.Unauthorized();
            }

            AuthCookies.SetLoginCookies(httpContext.Response, result.Value);
            CsrfCookie.Issue(httpContext.Request, httpContext.Response);

            return TypedResults.Ok(result.Value.User);
        }
    }
}
