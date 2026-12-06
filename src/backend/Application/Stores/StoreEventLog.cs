using Microsoft.Extensions.Logging;

namespace Application.Stores
{
    public static partial class StoreEventLog
    {
        [LoggerMessage(EventId = 1101, Level = LogLevel.Information, Message = "Store {StoreId} provisioned with administrator {AdministratorId}")]
        public static partial void StoreProvisioned(this ILogger logger, Guid storeId, Guid administratorId);

        [LoggerMessage(EventId = 1102, Level = LogLevel.Information, Message = "Store {StoreId} renamed by user {UserId}")]
        public static partial void StoreRenamed(this ILogger logger, Guid storeId, Guid userId);

        [LoggerMessage(EventId = 1103, Level = LogLevel.Information, Message = "Store {StoreId} low stock threshold set to {Threshold} by user {UserId}")]
        public static partial void LowStockThresholdChanged(this ILogger logger, Guid storeId, int threshold, Guid userId);
    }
}
