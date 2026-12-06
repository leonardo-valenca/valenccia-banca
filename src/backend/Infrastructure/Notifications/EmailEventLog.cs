using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications
{
    internal static partial class EmailEventLog
    {
        [LoggerMessage(EventId = 1301, Level = LogLevel.Information, Message = "Password reset email sent to {Email}")]
        public static partial void PasswordResetEmailSent(this ILogger logger, string email);

        [LoggerMessage(EventId = 1302, Level = LogLevel.Error, Message = "Could not send the password reset email to {Email}")]
        public static partial void PasswordResetEmailFailed(this ILogger logger, Exception exception, string email);

        [LoggerMessage(EventId = 1303, Level = LogLevel.Error, Message = "Email queue is full; password reset email to {Email} dropped")]
        public static partial void EmailQueueFull(this ILogger logger, string email);

        [LoggerMessage(EventId = 1304, Level = LogLevel.Warning, Message = "Password reset email to {Email} not sent: Smtp:Host is not configured")]
        public static partial void EmailNotConfigured(this ILogger logger, string email);
    }
}
