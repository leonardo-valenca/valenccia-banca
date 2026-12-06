using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Authentication.Commands
{
    public sealed class ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ILogger<ResetPasswordCommandHandler> logger) : IRequestHandler<ResetPasswordCommand, Result>
    {
        public async ValueTask<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var resetResult = await userRepository.ResetPasswordAsync(request.UserId, request.Token, request.NewPassword, ct);
                if (resetResult.IsFailure)
                    return resetResult;

                // A reset is often the answer to a stolen password, so no session opened before it survives.
                await RefreshTokenSessionRevoker.RevokeAllActiveAsync(refreshTokenRepository, unitOfWork, request.UserId, ct);

                return Result.Success();
            }, cancellationToken);

            if (result.IsSuccess)
                logger.PasswordResetCompleted(request.UserId);
            else if (result.Error == UserErrors.InvalidResetToken)
                logger.PasswordResetTokenInvalid(request.UserId);

            return result;
        }
    }
}
