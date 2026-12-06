using Application.Common;
using Application.Customers.Queries;
using Application.Customers.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class SearchInactiveCustomers
    {
        public static async Task<Results<Ok<PagedResponse<InactiveCustomerResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            int days = 90,
            bool onlyAcceptingContact = false,
            int page = 1,
            int pageSize = 20)
        {
            var result = await mediator.Send(new SearchInactiveCustomersQuery(days, onlyAcceptingContact, page, pageSize), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
