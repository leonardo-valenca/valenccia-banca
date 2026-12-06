using System.Security.Claims;
using Api.Authentication;
using Application.Stock.Commands;
using Application.Stock.Responses;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stock
{
    public static class RecordStockAdjustment
    {
        // A positive quantity adds to the balance and a negative one takes from it.
        public sealed record Request(int Quantity, string? Reason);

        public static async Task<Results<Ok<StockChangeResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid variantId, Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new RecordStockAdjustmentCommand(variantId, request.Quantity, request.Reason, session.UserId);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == ProductErrors.VariantNotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
