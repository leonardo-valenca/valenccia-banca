using Domain.Common;
using Domain.Stock;

namespace Domain.Catalog
{
    // Color, size and SKU never change after creation, so the history of a variant always refers to
    // the same item. A wrong variant is removed while it has no history, or inactivated after that.
    public sealed class ProductVariant : IStoreOwned
    {
        public const int ColorMaxLength = 30;
        public const int SizeMaxLength = 10;
        public const int SkuMaxLength = 30;
        public const int MaxStock = 999_999;

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public Guid ProductId { get; private set; }

        public string Color { get; private set; } = null!;

        public string Size { get; private set; } = null!;

        public string Sku { get; private set; } = null!;

        public bool IsActive { get; private set; }

        public int StockQuantity { get; private set; }

        private ProductVariant() { }

        internal static Result<ProductVariant> Create(Guid storeId, Guid productId, string? color, string? size, string? sku)
        {
            var colorResult = NormalizeColor(color);
            if (colorResult.IsFailure)
                return Result.Failure<ProductVariant>(colorResult.Error);

            var sizeResult = NormalizeSize(size);
            if (sizeResult.IsFailure)
                return Result.Failure<ProductVariant>(sizeResult.Error);

            var skuResult = NormalizeSku(sku);
            if (skuResult.IsFailure)
                return Result.Failure<ProductVariant>(skuResult.Error);

            return new ProductVariant
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                ProductId = productId,
                Color = colorResult.Value,
                Size = sizeResult.Value,
                Sku = skuResult.Value,
                IsActive = true
            };
        }

        internal void SetActive(bool isActive) => IsActive = isActive;

        // Only a stock movement changes the balance, so every change has a record in the history.
        internal Result ChangeStock(int quantity)
        {
            var balance = StockQuantity + quantity;

            if (balance < 0)
                return Result.Failure(StockErrors.NotEnoughStock(Sku, StockQuantity));

            if (balance > MaxStock)
                return Result.Failure(StockErrors.StockTooHigh);

            StockQuantity = balance;
            return Result.Success();
        }

        // "AZUL marinho" becomes "Azul marinho", so the same color typed twice is one value.
        public static Result<string> NormalizeColor(string? color)
        {
            var collapsed = CatalogText.Collapse(color);

            if (collapsed.Length == 0)
                return Result.Failure<string>(ProductErrors.ColorEmpty);

            if (collapsed.Length > ColorMaxLength)
                return Result.Failure<string>(ProductErrors.ColorTooLong);

            var lower = collapsed.ToLowerInvariant();
            return char.ToUpperInvariant(lower[0]) + lower[1..];
        }

        // Sizes are codes such as "P", "GG" or "38", so they are kept in upper case.
        public static Result<string> NormalizeSize(string? size)
        {
            var collapsed = CatalogText.Collapse(size);

            if (collapsed.Length == 0)
                return Result.Failure<string>(ProductErrors.SizeEmpty);

            if (collapsed.Length > SizeMaxLength)
                return Result.Failure<string>(ProductErrors.SizeTooLong);

            return collapsed.ToUpperInvariant();
        }

        public static Result<string> NormalizeSku(string? sku)
        {
            var normalized = sku?.Trim().ToUpperInvariant() ?? string.Empty;

            if (normalized.Length == 0)
                return Result.Failure<string>(ProductErrors.SkuEmpty);

            if (normalized.Length > SkuMaxLength)
                return Result.Failure<string>(ProductErrors.SkuTooLong);

            if (!CatalogText.IsCode(normalized))
                return Result.Failure<string>(ProductErrors.SkuInvalidFormat);

            return normalized;
        }
    }
}
