using Application.Common;
using Application.Customers.Queries;
using Application.Customers.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class SearchCustomers
    {
        public static async Task<Results<Ok<PagedResponse<CustomerListItemResponse>>, ValidationProblem>> Handle(
            IMediator mediator,
            CancellationToken cancellationToken,
            string? search = null,
            bool? isActive = null,
            int page = 1,
            int pageSize = 20)
        {
            var result = await mediator.Send(new SearchCustomersQuery(search, isActive, page, pageSize), cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Ok(result.Value);
        }
    }
}
