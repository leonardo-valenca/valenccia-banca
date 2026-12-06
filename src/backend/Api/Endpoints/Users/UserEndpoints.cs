using Api.Authentication;

namespace Api.Endpoints.Users
{
    public static class UserEndpoints
    {
        public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints
                .MapGroup("/api/users")
                .WithTags("Users")
                .RequireAuthorization(AuthorizationPolicies.Administrator);

            group.MapGet("", ListUsers.Handle).WithName("ListUsers");

            var mutating = group
                .MapGroup("")
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("", CreateUser.Handle).WithName("CreateUser");
            mutating.MapPost("/{id:guid}/activate", SetUserActive.Activate).WithName("ActivateUser");
            mutating.MapPost("/{id:guid}/deactivate", SetUserActive.Deactivate).WithName("DeactivateUser");

            return endpoints;
        }
    }
}
