using Api.Authentication;

namespace Api.Endpoints.Categories
{
    public static class CategoryEndpoints
    {
        public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles consult the catalog and only administrators change it. Only categories of the
            // session's store are ever reached.
            var group = endpoints
                .MapGroup("/api/categories")
                .WithTags("Categories")
                .RequireAuthorization();

            group.MapGet("", ListCategories.Handle).WithName("ListCategories");

            var mutating = group
                .MapGroup("")
                .RequireAuthorization(AuthorizationPolicies.Administrator)
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("", CreateCategory.Handle).WithName("CreateCategory");
            mutating.MapPut("/{id:guid}", RenameCategory.Handle).WithName("RenameCategory");
            mutating.MapPost("/{id:guid}/activate", SetCategoryActive.Activate).WithName("ActivateCategory");
            mutating.MapPost("/{id:guid}/deactivate", SetCategoryActive.Deactivate).WithName("DeactivateCategory");

            return endpoints;
        }
    }
}
