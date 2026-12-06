using Api.Authentication;

namespace Api.Endpoints.Customers
{
    public static class CustomerEndpoints
    {
        public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
        {
            // Both roles register customers, as part of a sale. Erasing a customer's data cannot be
            // undone, so only administrators delete or anonymize. Only customers of the session's
            // store are ever reached.
            var group = endpoints
                .MapGroup("/api/customers")
                .WithTags("Customers")
                .RequireAuthorization();

            group.MapGet("", SearchCustomers.Handle).WithName("SearchCustomers");
            group.MapGet("/inactive", SearchInactiveCustomers.Handle).WithName("SearchInactiveCustomers");
            group.MapGet("/{id:guid}", GetCustomer.Handle).WithName("GetCustomer");

            var mutating = group
                .MapGroup("")
                .AddEndpointFilter<CsrfEndpointFilter>();

            mutating.MapPost("", CreateCustomer.Handle).WithName("CreateCustomer");
            mutating.MapPut("/{id:guid}", UpdateCustomer.Handle).WithName("UpdateCustomer");
            mutating.MapPost("/{id:guid}/activate", SetCustomerActive.Activate).WithName("ActivateCustomer");
            mutating.MapPost("/{id:guid}/deactivate", SetCustomerActive.Deactivate).WithName("DeactivateCustomer");

            var erasing = mutating
                .MapGroup("")
                .RequireAuthorization(AuthorizationPolicies.Administrator);

            erasing.MapPost("/{id:guid}/anonymize", AnonymizeCustomer.Handle).WithName("AnonymizeCustomer");
            erasing.MapDelete("/{id:guid}", DeleteCustomer.Handle).WithName("DeleteCustomer");

            return endpoints;
        }
    }
}
