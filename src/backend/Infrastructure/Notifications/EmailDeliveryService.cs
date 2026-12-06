using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications
{
    internal sealed class EmailDeliveryService(
        EmailQueue queue,
        SmtpEmailSender sender,
        ILogger<EmailDeliveryService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var email in queue.Reader.ReadAllAsync(stoppingToken))
            {
                // Not retried: the user sees no error either way and can ask for another link.
                try
                {
                    await sender.SendPasswordResetAsync(email, stoppingToken);
                    logger.PasswordResetEmailSent(email.To);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.PasswordResetEmailFailed(exception, email.To);
                }
            }
        }
    }
}
