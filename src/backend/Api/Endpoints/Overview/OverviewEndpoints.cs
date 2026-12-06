namespace Api.Endpoints.Overview
{
    public static class OverviewEndpoints
    {
        public static IEndpointRouteBuilder MapOverviewEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles see the summary of their own store, made of what they already reach in the
            // sales and stock screens.
            endpoints
                .MapGroup("/api/overview")
                .WithTags("Overview")
                .RequireAuthorization()
                .MapGet("", GetOverview.Handle)
                .WithName("GetOverview");

            return endpoints;
        }
    }
}
