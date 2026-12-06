using System.Security.Claims;
using Api.Authentication;
using Application.Stores.Commands;
using Domain.Stores;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stores
{
    public static class ChangeLowStockThreshold
    {
        public sealed record Request(int LowStockThreshold);

        public static async Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(
                new ChangeLowStockThresholdCommand(session.StoreId, session.UserId, request.LowStockThreshold), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == StoreErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
