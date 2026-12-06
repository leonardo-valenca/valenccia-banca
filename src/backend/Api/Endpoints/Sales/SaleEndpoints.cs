using Api.Authentication;

namespace Api.Endpoints.Sales
{
    public static class SaleEndpoints
    {
        public static IEndpointRouteBuilder MapSaleEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles register and consult sales. Only administrators cancel one. Only sales of
            // the session's store are ever reached.
            var group = endpoints
                .MapGroup("/api/sales")
                .WithTags("Sales")
                .RequireAuthorization();

            group.MapGet("", SearchSales.Handle).WithName("SearchSales");
            group.MapGet("/{id:guid}", GetSale.Handle).WithName("GetSale");

            var mutating = group
                .MapGroup("")
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("", RegisterSale.Handle).WithName("RegisterSale");
            mutating.MapPost("/{id:guid}/cancel", CancelSale.Handle)
                .RequireAuthorization(AuthorizationPolicies.Administrator)
                .WithName("CancelSale");

            return endpoints;
        }
    }
}
