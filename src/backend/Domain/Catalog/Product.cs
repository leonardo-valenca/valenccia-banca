using Domain.Common;

namespace Domain.Catalog
{
    public sealed class Product : IStoreOwned
    {
        public const int ModelCodeMaxLength = 50;
        public const int NameMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        public const decimal MaxPrice = 999_999.99m;

        private readonly List<ProductVariant> _variants = [];

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public Guid CategoryId { get; private set; }

        // Identifies the model in spreadsheets and imports, where names are not keys. It never
        // changes after creation, so it keeps pointing to the same product.
        public string ModelCode { get; private set; } = null!;

        public string Name { get; private set; } = null!;

        public string? Description { get; private set; }

        // Every variant sells at the product's price.
        public decimal Price { get; private set; }

        public bool IsActive { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public IReadOnlyCollection<ProductVariant> Variants => _variants;

        private Product() { }

        // Whether the category exists in the store and is active, and whether the model code is free
        // in the store, are checked by the caller, which can query them.
        public static Result<Product> Create(Guid storeId, Guid categoryId, string? modelCode, string? name, string? description, decimal price)
        {
            var modelCodeResult = NormalizeModelCode(modelCode);
            if (modelCodeResult.IsFailure)
                return Result.Failure<Product>(modelCodeResult.Error);

            var product = new Product
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                ModelCode = modelCodeResult.Value,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var updateResult = product.Update(categoryId, name, description, price);
            if (updateResult.IsFailure)
                return Result.Failure<Product>(updateResult.Error);

            return product;
        }

        public static Result<string> NormalizeModelCode(string? modelCode)
        {
            var normalized = modelCode?.Trim().ToUpperInvariant() ?? string.Empty;

            if (normalized.Length == 0)
                return Result.Failure<string>(ProductErrors.ModelCodeEmpty);

            if (normalized.Length > ModelCodeMaxLength)
                return Result.Failure<string>(ProductErrors.ModelCodeTooLong);

            if (!CatalogText.IsCode(normalized))
                return Result.Failure<string>(ProductErrors.ModelCodeInvalidFormat);

            return normalized;
        }

        public Result Update(Guid categoryId, string? name, string? description, decimal price)
        {
            var collapsedName = CatalogText.Collapse(name);
            if (collapsedName.Length == 0)
                return Result.Failure(ProductErrors.NameEmpty);

            if (collapsedName.Length > NameMaxLength)
                return Result.Failure(ProductErrors.NameTooLong);

            var trimmedDescription = description?.Trim();
            if (trimmedDescription?.Length > DescriptionMaxLength)
                return Result.Failure(ProductErrors.DescriptionTooLong);

            if (price <= 0 || decimal.Round(price, 2) != price)
                return Result.Failure(ProductErrors.PriceInvalid);

            if (price > MaxPrice)
                return Result.Failure(ProductErrors.PriceTooHigh);

            CategoryId = categoryId;
            Name = collapsedName;
            Description = string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription;
            Price = price;
            return Result.Success();
        }

        // Inactive products and variants stay in the history but can no longer be sold.
        public void SetActive(bool isActive) => IsActive = isActive;

        // SKUs must also be unique across the store, which only the caller can check.
        public Result<ProductVariant> AddVariant(string? color, string? size, string? sku)
        {
            var variantResult = ProductVariant.Create(StoreId, Id, color, size, sku);
            if (variantResult.IsFailure)
                return variantResult;

            var variant = variantResult.Value;

            if (_variants.Any(existing => existing.Color == variant.Color && existing.Size == variant.Size))
                return Result.Failure<ProductVariant>(ProductErrors.VariantDuplicated(variant.Color, variant.Size));

            if (_variants.Any(existing => existing.Sku == variant.Sku))
                return Result.Failure<ProductVariant>(ProductErrors.SkuRepeated(variant.Sku));

            _variants.Add(variant);
            return variant;
        }

        public Result SetVariantActive(Guid variantId, bool isActive)
        {
            var variant = _variants.FirstOrDefault(v => v.Id == variantId);
            if (variant is null)
                return Result.Failure(ProductErrors.VariantNotFound);

            variant.SetActive(isActive);
            return Result.Success();
        }

        public Result RemoveVariant(Guid variantId)
        {
            var variant = _variants.FirstOrDefault(v => v.Id == variantId);
            if (variant is null)
                return Result.Failure(ProductErrors.VariantNotFound);

            _variants.Remove(variant);
            return Result.Success();
        }
    }
}
