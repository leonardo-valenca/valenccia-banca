using Microsoft.Extensions.Logging;

namespace Application.Sales
{
    public static partial class SaleEventLog
    {
        [LoggerMessage(EventId = 1601, Level = LogLevel.Information, Message = "Sale {SaleId} cancelled by user {ActingUserId}; its pieces returned to stock")]
        public static partial void SaleCancelled(this ILogger logger, Guid saleId, Guid actingUserId);
    }
}
