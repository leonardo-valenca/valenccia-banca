using System.Security.Claims;
using Api.Authentication;
using Application.Stores.Queries;
using Application.Stores.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Stores
{
    public static class GetStoreSettings
    {
        public static async Task<Results<Ok<StoreSettingsResponse>, UnauthorizedHttpResult, NotFound>> Handle(
            ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new GetStoreSettingsQuery(session.StoreId), cancellationToken);

            if (result.IsFailure)
                return TypedResults.NotFound();

            return TypedResults.Ok(result.Value);
        }
    }
}
