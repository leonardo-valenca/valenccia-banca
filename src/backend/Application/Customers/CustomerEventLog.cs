using Microsoft.Extensions.Logging;

namespace Application.Customers
{
    // Only identifiers: the personal data these operations remove must not survive in the logs.
    public static partial class CustomerEventLog
    {
        [LoggerMessage(EventId = 1501, Level = LogLevel.Information, Message = "Customer {CustomerId} anonymized by user {ActingUserId}")]
        public static partial void CustomerAnonymized(this ILogger logger, Guid customerId, Guid actingUserId);

        [LoggerMessage(EventId = 1502, Level = LogLevel.Information, Message = "Customer {CustomerId} deleted by user {ActingUserId}")]
        public static partial void CustomerDeleted(this ILogger logger, Guid customerId, Guid actingUserId);
    }
}
