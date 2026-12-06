using System.Security.Claims;
using Api.Authentication;
using Application.Overview.Queries;
using Application.Overview.Responses;
using Domain.Stores;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Overview
{
    public static class GetOverview
    {
        public static async Task<Results<Ok<OverviewResponse>, UnauthorizedHttpResult, NotFound, ValidationProblem>> Handle(
            DateTimeOffset todayStart, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new GetOverviewQuery(session.StoreId, todayStart), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok(result.Value);

            if (result.Error == StoreErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
