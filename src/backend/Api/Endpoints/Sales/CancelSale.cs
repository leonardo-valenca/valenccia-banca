using System.Security.Claims;
using Api.Authentication;
using Application.Sales.Commands;
using Application.Sales.Responses;
using Domain.Sales;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Sales
{
    public static class CancelSale
    {
        public sealed record Request(string? Reason);

        public static async Task<Results<Ok<SaleResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid id, Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new CancelSaleCommand(id, request.Reason, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == SaleErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
