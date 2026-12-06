using System.Security.Claims;
using Api.Authentication;
using Application.Customers.Commands;
using Domain.Customers;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class AnonymizeCustomer
    {
        public static async Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new AnonymizeCustomerCommand(id, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == CustomerErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
