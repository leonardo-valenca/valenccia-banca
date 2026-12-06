using Application.Authentication.Responses;
using Domain.Common;
using Mediator;

namespace Application.Authentication.Commands
{
    public sealed record LoginCommand(string Email, string Password) : IRequest<Result<LoginResult>>;

    public sealed record LoginResult(
        AuthenticationResponse User,
        string AccessToken,
        DateTime AccessTokenExpiresAtUtc,
        string RefreshToken,
        DateTime RefreshTokenExpiresAtUtc);
}
