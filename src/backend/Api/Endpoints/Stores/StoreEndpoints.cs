using Api.Authentication;

namespace Api.Endpoints.Stores
{
    public static class StoreEndpoints
    {
        public static IEndpointRouteBuilder MapStoreEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Always the store of the current session, so the route carries no store id to tamper with.
            var group = endpoints
                .MapGroup("/api/store")
                .WithTags("Store")
                .RequireAuthorization(AuthorizationPolicies.Administrator);

            group.MapGet("", GetStoreSettings.Handle).WithName("GetStoreSettings");

            var mutating = group
                .MapGroup("")
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPut("", RenameStore.Handle).WithName("RenameStore");
            mutating.MapPut("/low-stock-threshold", ChangeLowStockThreshold.Handle).WithName("ChangeLowStockThreshold");

            return endpoints;
        }
    }
}
