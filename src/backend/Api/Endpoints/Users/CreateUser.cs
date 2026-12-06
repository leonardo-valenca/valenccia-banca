using System.Security.Claims;
using Api.Authentication;
using Application.Users.Commands;
using Application.Users.Responses;
using Domain.Users;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Users
{
    public static class CreateUser
    {
        // No store field: the new user always joins the store of the administrator creating it.
        public sealed record Request(string Name, string Email, UserRole Role, string Password);

        public static async Task<Results<Created<UserResponse>, UnauthorizedHttpResult, ValidationProblem>> Handle(
            Request request, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken)
        {
            if (user.GetSessionUser() is not { } session)
                return TypedResults.Unauthorized();

            var command = new CreateUserCommand(session.StoreId, session.UserId, request.Name, request.Email, request.Role, request.Password);
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.Created((string?)null, result.Value);
        }
    }
}
