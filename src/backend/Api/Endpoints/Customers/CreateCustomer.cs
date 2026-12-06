using System.Security.Claims;
using Api.Authentication;
using Application.Customers.Commands;
using Application.Customers.Responses;
using Domain.Customers;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class CreateCustomer
    {
        public sealed record Request(string Name, string? Phone, string? Email, ContactChannel? PreferredChannel, bool AcceptsCommercialContact);

        public static async Task<Results<Created<CustomerResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new CreateCustomerCommand(
                session.StoreId, session.UserId, request.Name, request.Phone, request.Email, request.PreferredChannel, request.AcceptsCommercialContact);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Created($"/api/customers/{result.Value.Id}", result.Value);
        }
    }
}
