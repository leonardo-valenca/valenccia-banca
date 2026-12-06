using System.Security.Cryptography;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Domain.Authentication;
using Domain.Common;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Authentication.Commands
{
    public sealed class LoginCommandHandler(
        IUserRepository userRepository,
        IStoreRepository storeRepository,
        IJwtTokenGenerator jwtTokenGenerator,
        ITokenHasher tokenHasher,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ILogger<LoginCommandHandler> logger) : IRequestHandler<LoginCommand, Result<LoginResult>>
    {
        public async ValueTask<Result<LoginResult>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var emailResult = Email.Create(request.Email);
            if (emailResult.IsFailure)
                return Result.Failure<LoginResult>(UserErrors.InvalidCredentials);

            var verifyResult = await userRepository.VerifyCredentialsAsync(emailResult.Value, request.Password, cancellationToken);
            if (verifyResult.IsFailure)
                return Result.Failure<LoginResult>(verifyResult.Error);

            var user = verifyResult.Value;
            var accessToken = jwtTokenGenerator.Generate(user);

            var refreshTokenPlainText = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var refreshToken = RefreshToken.Create(user.Id, tokenHasher.Hash(refreshTokenPlainText), AuthenticationConstants.RefreshTokenLifetime);

            refreshTokenRepository.Add(refreshToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.UserLoggedIn(user.Id);

            return new LoginResult(
                await SessionResponses.ForUserAsync(user, storeRepository, cancellationToken),
                accessToken.Value,
                accessToken.ExpiresAtUtc,
                refreshTokenPlainText,
                refreshToken.ExpiresAtUtc);
        }
    }
}
