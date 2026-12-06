using Microsoft.Extensions.Logging;

namespace Application.Imports
{
    public static partial class ImportEventLog
    {
        [LoggerMessage(EventId = 1701, Level = LogLevel.Information, Message = "Import {ImportId} created {ProductCount} products with {VariantCount} variants, by user {ActingUserId}")]
        public static partial void ProductsImported(this ILogger logger, Guid importId, int productCount, int variantCount, Guid actingUserId);
    }
}
