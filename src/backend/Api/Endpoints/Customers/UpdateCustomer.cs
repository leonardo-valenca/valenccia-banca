using System.Security.Claims;
using Api.Authentication;
using Application.Customers.Commands;
using Application.Customers.Responses;
using Domain.Customers;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class UpdateCustomer
    {
        public sealed record Request(string Name, string? Phone, string? Email, ContactChannel? PreferredChannel, bool AcceptsCommercialContact);

        // Answers with the saved customer, since the server records when and by whom the consent changed.
        public static async Task<Results<Ok<CustomerResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new UpdateCustomerCommand(
                id, session.UserId, request.Name, request.Phone, request.Email, request.PreferredChannel, request.AcceptsCommercialContact);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == CustomerErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
