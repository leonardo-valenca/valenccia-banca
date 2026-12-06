using Api.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints
{
    public sealed record CsrfTokenResponse(string Token);

    public static class CsrfEndpoints
    {
        public static IEndpointRouteBuilder MapCsrfEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // The SPA calls this before its first state changing request and sends the token back in
            // the header. Only the SPA's origin may read the answer (see the CORS policy), and the
            // value is tied to this browser's cookie, so it must never be stored by a cache.
            endpoints.MapGet("/api/csrf-token", Ok<CsrfTokenResponse> (HttpContext httpContext) =>
            {
                var token = CsrfCookie.Issue(httpContext.Request, httpContext.Response);
                httpContext.Response.Headers.CacheControl = "no-store";
                return TypedResults.Ok(new CsrfTokenResponse(token));
            })
            .AllowAnonymous()
            .WithName("GetCsrfToken")
            .WithTags("Csrf");

            return endpoints;
        }
    }
}
