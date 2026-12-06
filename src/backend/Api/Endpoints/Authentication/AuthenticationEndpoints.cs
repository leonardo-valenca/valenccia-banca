using Api.Authentication;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Endpoints.Authentication
{
    public static class AuthenticationEndpoints
    {
        public const string AuthRateLimiterPolicy = "auth";

        public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints
                .MapGroup("/api/authentication")
                .WithTags("Authentication");

            var anonymousMutating = group
                .MapGroup("")
                .AllowAnonymous()
                .RequireRateLimiting(AuthRateLimiterPolicy)
                .AddEndpointFilter<CsrfEndpointFilter>();

            anonymousMutating.MapPost("/login", Login.Handle).WithName("Login");
            anonymousMutating.MapPost("/refresh", Refresh.Handle).WithName("Refresh");
            anonymousMutating.MapPost("/forgot-password", ForgotPassword.Handle).WithName("ForgotPassword");
            anonymousMutating.MapPost("/reset-password", ResetPassword.Handle).WithName("ResetPassword");

            // Works without a valid access token, so a session whose access token already expired
            // can still revoke its refresh token. Not rate limited, since it only ever ends a session.
            group.MapPost("/logout", Logout.Handle)
                .AllowAnonymous()
                .AddEndpointFilter<CsrfEndpointFilter>()
                .WithName("Logout");

            var authenticatedMutating = group
                .MapGroup("")
                .RequireAuthorization()
                .RequireRateLimiting(AuthRateLimiterPolicy)
                .AddEndpointFilter<CsrfEndpointFilter>();

            authenticatedMutating.MapPost("/change-password", ChangePassword.Handle).WithName("ChangePassword");

            group.MapGet("/me", Me.Handle)
                .RequireAuthorization()
                .WithName("Me");

            return endpoints;
        }
    }
}
