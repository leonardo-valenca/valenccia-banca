using Microsoft.Extensions.Logging;

namespace Application.Products
{
    public static partial class ProductEventLog
    {
        [LoggerMessage(EventId = 1401, Level = LogLevel.Information, Message = "Product {ProductId} and its variants deleted by user {ActingUserId}")]
        public static partial void ProductDeleted(this ILogger logger, Guid productId, Guid actingUserId);

        [LoggerMessage(EventId = 1402, Level = LogLevel.Information, Message = "Variant {VariantId} of product {ProductId} deleted by user {ActingUserId}")]
        public static partial void VariantDeleted(this ILogger logger, Guid variantId, Guid productId, Guid actingUserId);
    }
}
