using Application.Abstractions.Notifications;
using Application.Authentication;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications
{
    // Development without a mail server. The link is not logged, since it grants access to the account.
    internal sealed class UnconfiguredEmailQueue(ILogger<UnconfiguredEmailQueue> logger) : IEmailQueue
    {
        public void QueuePasswordResetEmail(string email, PasswordResetToken token) =>
            logger.EmailNotConfigured(email);
    }
}
