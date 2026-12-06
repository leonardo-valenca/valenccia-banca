using Application.Abstractions.Persistence;

namespace Application.Authentication
{
    // Ends every active session for a user after an event that makes their existing sessions
    // untrustworthy, such as refresh token reuse or a password change.
    internal static class RefreshTokenSessionRevoker
    {
        public static async Task RevokeAllActiveAsync(
            IRefreshTokenRepository refreshTokenRepository,
            IUnitOfWork unitOfWork,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var activeTokens = await refreshTokenRepository.GetActiveByUserIdAsync(userId, cancellationToken);
            if (activeTokens.Count == 0)
                return;

            foreach (var token in activeTokens)
                token.Revoke();

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
