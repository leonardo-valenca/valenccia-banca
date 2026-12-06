using Microsoft.Extensions.Logging;

namespace Application.Users
{
    public static partial class UserEventLog
    {
        [LoggerMessage(EventId = 1201, Level = LogLevel.Information, Message = "User {UserId} created in store {StoreId} by user {ActingUserId}")]
        public static partial void UserCreated(this ILogger logger, Guid userId, Guid storeId, Guid actingUserId);

        [LoggerMessage(EventId = 1202, Level = LogLevel.Information, Message = "User {UserId} of store {StoreId} deactivated by user {ActingUserId}; sessions revoked")]
        public static partial void UserDeactivated(this ILogger logger, Guid userId, Guid storeId, Guid actingUserId);

        [LoggerMessage(EventId = 1203, Level = LogLevel.Information, Message = "User {UserId} of store {StoreId} activated by user {ActingUserId}")]
        public static partial void UserActivated(this ILogger logger, Guid userId, Guid storeId, Guid actingUserId);
    }
}
