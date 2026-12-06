using Application.Customers.Queries;
using Application.Customers.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class GetCustomer
    {
        public static async Task<Results<Ok<CustomerResponse>, NotFound>> Handle(Guid id, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetCustomerQuery(id), cancellationToken);

            // Also the answer for a customer of another store, which must look the same as one that doesn't exist.
            if (result.IsFailure)
                return TypedResults.NotFound();

            return TypedResults.Ok(result.Value);
        }
    }
}
