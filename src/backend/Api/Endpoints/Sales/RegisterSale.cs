using System.Security.Claims;
using Api.Authentication;
using Application.Sales.Commands;
using Application.Sales.Responses;
using Domain.Sales;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Sales
{
    public static class RegisterSale
    {
        // There is no price field: the server prices every item from the catalog.
        public sealed record Request(Guid? CustomerId, PaymentMethod? PaymentMethod, IReadOnlyList<SaleLine> Items);

        public static async Task<Results<Created<SaleResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new RegisterSaleCommand(session.StoreId, session.UserId, request.CustomerId, request.PaymentMethod, request.Items);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Created($"/api/sales/{result.Value.Id}", result.Value);
        }
    }
}
