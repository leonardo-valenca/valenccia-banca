using Microsoft.Extensions.Logging;

namespace Application.Authentication
{
    // Events an operator needs when investigating an incident. Only identifiers are logged,
    // never a password or a raw token.
    public static partial class AuthenticationEventLog
    {
        [LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Failed login attempt for {Email}: incorrect password")]
        public static partial void LoginFailedWrongPassword(this ILogger logger, string email);

        [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "Account locked out after repeated failed login attempts: {Email}")]
        public static partial void AccountLockedOut(this ILogger logger, string email);

        [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "User {UserId} logged in")]
        public static partial void UserLoggedIn(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1004, Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}; all active sessions revoked")]
        public static partial void RefreshTokenReuseDetected(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1005, Level = LogLevel.Information, Message = "User {UserId} logged out")]
        public static partial void UserLoggedOut(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1006, Level = LogLevel.Information, Message = "Password changed for user {UserId}; all sessions revoked")]
        public static partial void PasswordChanged(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1007, Level = LogLevel.Warning, Message = "Failed password change attempt for user {UserId}: current password incorrect")]
        public static partial void PasswordChangeFailed(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1008, Level = LogLevel.Warning, Message = "Rate limit exceeded for {RemoteIpAddress} on {Path}")]
        public static partial void RateLimitExceeded(this ILogger logger, string remoteIpAddress, string path);

        [LoggerMessage(EventId = 1009, Level = LogLevel.Warning, Message = "Login blocked for inactive account {Email}")]
        public static partial void LoginBlockedInactiveAccount(this ILogger logger, string email);

        // Logged whether or not the email belongs to an active account, so a sweep over many
        // addresses shows up here even though every response is the same.
        [LoggerMessage(EventId = 1010, Level = LogLevel.Information, Message = "Password reset requested for {Email}")]
        public static partial void PasswordResetRequested(this ILogger logger, string email);

        [LoggerMessage(EventId = 1011, Level = LogLevel.Information, Message = "Password reset for user {UserId}; all sessions revoked")]
        public static partial void PasswordResetCompleted(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1012, Level = LogLevel.Warning, Message = "Password reset rejected for user {UserId}: invalid or expired token")]
        public static partial void PasswordResetTokenInvalid(this ILogger logger, Guid userId);

        [LoggerMessage(EventId = 1013, Level = LogLevel.Information, Message = "Password reset email for user {UserId} not sent: one was sent less than {Minutes} minutes ago")]
        public static partial void PasswordResetEmailSuppressed(this ILogger logger, Guid userId, double minutes);
    }
}
