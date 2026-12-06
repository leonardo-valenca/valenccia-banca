using System.Security.Claims;
using Api.Authentication;
using Application.Users.Queries;
using Application.Users.Responses;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Users
{
    public static class ListUsers
    {
        public static async Task<Results<Ok<IReadOnlyList<UserResponse>>, UnauthorizedHttpResult>> Handle(
            ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new GetUsersQuery(session.StoreId), cancellationToken);

            return TypedResults.Ok(result.Value);
        }
    }
}
