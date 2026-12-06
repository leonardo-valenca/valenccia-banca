using Api.Authentication;

namespace Api.Endpoints.Stock
{
    public static class StockEndpoints
    {
        public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles consult balances and movements. Entries and adjustments are recorded only by
            // administrators. Only variants of the session's store are ever reached.
            var group = endpoints
                .MapGroup("/api/stock")
                .WithTags("Stock")
                .RequireAuthorization();

            group.MapGet("", SearchStock.Handle).WithName("SearchStock");
            group.MapGet("/movements", SearchStockMovements.Handle).WithName("SearchStockMovements");

            var mutating = group
                .MapGroup("/variants/{variantId:guid}")
                .RequireAuthorization(AuthorizationPolicies.Administrator)
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("/entries", RecordStockEntry.Handle).WithName("RecordStockEntry");
            mutating.MapPost("/adjustments", RecordStockAdjustment.Handle).WithName("RecordStockAdjustment");

            return endpoints;
        }
    }
}
