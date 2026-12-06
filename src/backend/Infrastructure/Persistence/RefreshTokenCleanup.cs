using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence
{
    public static class RefreshTokenCleanup
    {
        // Revoked tokens are kept until they expire, so a reuse incident can still be investigated.
        public static Task<int> PurgeExpiredAsync(AppDbContext dbContext, CancellationToken cancellationToken)
        {
            return dbContext.RefreshTokens
                .Where(t => t.ExpiresAtUtc < DateTime.UtcNow)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
