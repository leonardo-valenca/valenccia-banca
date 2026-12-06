using Api.Authentication;

namespace Api.Endpoints.Products
{
    public static class ProductEndpoints
    {
        public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles consult the catalog and only administrators change it. Only products of the
            // session's store are ever reached.
            var group = endpoints
                .MapGroup("/api/products")
                .WithTags("Products")
                .RequireAuthorization();

            group.MapGet("", SearchProducts.Handle).WithName("SearchProducts");
            group.MapGet("/variant-values", GetVariantValues.Handle).WithName("GetVariantValues");
            group.MapGet("/{id:guid}", GetProduct.Handle).WithName("GetProduct");

            var mutating = group
                .MapGroup("")
                .RequireAuthorization(AuthorizationPolicies.Administrator)
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("", CreateProduct.Handle).WithName("CreateProduct");
            mutating.MapPut("/{id:guid}", UpdateProduct.Handle).WithName("UpdateProduct");
            mutating.MapDelete("/{id:guid}", DeleteProduct.Handle).WithName("DeleteProduct");
            mutating.MapPost("/{id:guid}/activate", SetProductActive.Activate).WithName("ActivateProduct");
            mutating.MapPost("/{id:guid}/deactivate", SetProductActive.Deactivate).WithName("DeactivateProduct");

            mutating.MapPost("/{id:guid}/variants", AddVariants.Handle).WithName("AddVariants");
            mutating.MapDelete("/{id:guid}/variants/{variantId:guid}", DeleteVariant.Handle).WithName("DeleteVariant");
            mutating.MapPost("/{id:guid}/variants/{variantId:guid}/activate", SetVariantActive.Activate).WithName("ActivateVariant");
            mutating.MapPost("/{id:guid}/variants/{variantId:guid}/deactivate", SetVariantActive.Deactivate).WithName("DeactivateVariant");

            return endpoints;
        }
    }
}
