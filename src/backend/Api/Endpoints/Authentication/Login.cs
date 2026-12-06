using Api.Authentication;
using Application.Authentication.Commands;
using Application.Authentication.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class Login
    {
        public static async Task<Results<Ok<AuthenticationResponse>, ValidationProblem>> Handle(
            LoginCommand request, IMediator mediator, HttpContext httpContext, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(request, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            AuthCookies.SetLoginCookies(httpContext.Response, result.Value);
            CsrfCookie.Issue(httpContext.Request, httpContext.Response);

            return TypedResults.Ok(result.Value.User);
        }
    }
}
