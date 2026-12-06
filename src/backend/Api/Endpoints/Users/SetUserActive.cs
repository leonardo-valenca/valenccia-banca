using System.Security.Claims;
using Api.Authentication;
using Application.Users.Commands;
using Domain.Users;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Users
{
    public static class SetUserActive
    {
        public static Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Activate(
            Guid id, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: true, user, mediator, cancellationToken);

        public static Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> Deactivate(
            Guid id, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: false, user, mediator, cancellationToken);

        private static async Task<Results<NoContent, UnauthorizedHttpResult, NotFound, ValidationProblem>> HandleAsync(
            Guid id, bool isActive, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var result = await mediator.Send(new SetUserActiveCommand(session.StoreId, session.UserId, id, isActive), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            // Also the answer for a user of another store, which must look the same as one that doesn't exist.
            if (result.Error == UserErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
