using Domain.Common;

namespace Domain.Catalog
{
    // A confirmed spreadsheet import: who loaded which file, when, and what it created. The stock its
    // lines brought in is recorded as movements that refer to it.
    public sealed class ProductImport : IStoreOwned
    {
        public const int FileNameMaxLength = 255;

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public string FileName { get; private set; } = null!;

        public int ProductCount { get; private set; }

        public int VariantCount { get; private set; }

        public int PieceCount { get; private set; }

        public Guid CreatedByUserId { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        private ProductImport() { }

        // The file name was checked when the file was read, so it only needs to fit.
        public static ProductImport Record(
            Guid storeId, string fileName, int productCount, int variantCount, int pieceCount, Guid userId, DateTime nowUtc) =>
            new()
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                FileName = fileName.Length <= FileNameMaxLength ? fileName : fileName[..FileNameMaxLength],
                ProductCount = productCount,
                VariantCount = variantCount,
                PieceCount = pieceCount,
                CreatedByUserId = userId,
                CreatedAtUtc = nowUtc
            };
    }
}
