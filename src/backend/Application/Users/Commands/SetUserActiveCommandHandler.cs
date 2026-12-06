using Application.Abstractions.Persistence;
using Application.Authentication;
using Domain.Common;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Users.Commands
{
    public sealed class SetUserActiveCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ILogger<SetUserActiveCommandHandler> logger) : IRequestHandler<SetUserActiveCommand, Result>
    {
        public async ValueTask<Result> Handle(SetUserActiveCommand request, CancellationToken cancellationToken)
        {
            // Since no one can deactivate themselves, the administrator acting here always remains,
            // and a store can never end up without an active administrator.
            if (!request.IsActive && request.UserId == request.ActingUserId)
                return Result.Failure(UserErrors.CannotDeactivateSelf);

            var user = await userRepository.GetInStoreAsync(request.UserId, request.StoreId, cancellationToken);
            if (user is null)
                return Result.Failure(UserErrors.NotFound);

            if (user.IsActive == request.IsActive)
                return Result.Success();

            if (request.IsActive)
            {
                await userRepository.SetActiveAsync(user.Id, isActive: true, cancellationToken);
                logger.UserActivated(user.Id, request.StoreId, request.ActingUserId);
                return Result.Success();
            }

            // Revoking the refresh tokens ends the user's sessions at the next refresh, at most one
            // access token lifetime later.
            var result = await unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
            {
                await userRepository.SetActiveAsync(user.Id, isActive: false, transactionToken);
                await RefreshTokenSessionRevoker.RevokeAllActiveAsync(refreshTokenRepository, unitOfWork, user.Id, transactionToken);
                return Result.Success();
            }, cancellationToken);

            logger.UserDeactivated(user.Id, request.StoreId, request.ActingUserId);

            return result;
        }
    }
}
