using System.Collections.Concurrent;

namespace Application.Authentication
{
    // At most one reset email per account in each period, so nobody can flood an inbox or use up the
    // mailbox's daily sending limit by asking again and again, even from many addresses. A link sent
    // earlier keeps working in the meantime. In memory, like the rate limiter, which is correct for the
    // single instance deployment; keyed by user id, so only real accounts ever take up an entry.
    public sealed class PasswordResetCooldown(TimeProvider timeProvider)
    {
        public static readonly TimeSpan Period = TimeSpan.FromMinutes(5);

        private readonly ConcurrentDictionary<Guid, DateTimeOffset> _lastEmailAt = new();

        // True when no email went to the user within the period, and starts a new period.
        public bool TryStart(Guid userId)
        {
            var now = timeProvider.GetUtcNow();

            while (true)
            {
                if (!_lastEmailAt.TryGetValue(userId, out var lastEmailAt))
                {
                    if (_lastEmailAt.TryAdd(userId, now))
                        return true;
                }
                else if (now - lastEmailAt < Period)
                {
                    return false;
                }
                else if (_lastEmailAt.TryUpdate(userId, now, lastEmailAt))
                {
                    return true;
                }
            }
        }
    }
}
