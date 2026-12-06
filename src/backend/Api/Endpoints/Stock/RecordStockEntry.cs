using System.Security.Claims;
using Api.Authentication;
using Application.Stock.Commands;
using Application.Stock.Responses;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stock
{
    public static class RecordStockEntry
    {
        public sealed record Request(int Quantity);

        // The author and the date come from the session and the server clock, never from the request.
        public static async Task<Results<Ok<StockChangeResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Guid variantId, Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new RecordStockEntryCommand(variantId, request.Quantity, session.UserId), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == ProductErrors.VariantNotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
