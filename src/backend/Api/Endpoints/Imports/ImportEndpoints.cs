using Api.Authentication;

namespace Api.Endpoints.Imports
{
    public static class ImportEndpoints
    {
        public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Importing creates products and stock, which only administrators change.
            var group = endpoints
                .MapGroup("/api/imports/products")
                .WithTags("Imports")
                .RequireAuthorization(AuthorizationPolicies.Administrator);

            group.MapGet("/template", DownloadProductImportTemplate.Handle).WithName("DownloadProductImportTemplate");

            // Form uploads skip the framework's antiforgery check: the CSRF filter guards them, as it
            // guards every other state changing endpoint.
            var uploads = group
                .MapGroup("")
                .AddEndpointFilter<CsrfEndpointFilter>()
                .DisableAntiforgery();

            uploads.MapPost("/preview", PreviewProductImport.Handle).WithName("PreviewProductImport");
            uploads.MapPost("", ConfirmProductImport.Handle).WithName("ConfirmProductImport");

            return endpoints;
        }
    }
}
