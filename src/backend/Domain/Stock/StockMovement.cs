using Domain.Catalog;
using Domain.Common;

namespace Domain.Stock
{
    // Movements are never changed or deleted. A mistake is corrected with another adjustment, and a
    // cancelled sale with a movement that returns its pieces, so the history always explains the
    // balance of the variant.
    public sealed class StockMovement : IStoreOwned
    {
        public const int MaxQuantity = 9_999;
        public const int ReasonMaxLength = 200;

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public Guid VariantId { get; private set; }

        public StockMovementType Type { get; private set; }

        // Positive when it adds to the balance, negative when it takes from it.
        public int Quantity { get; private set; }

        public int BalanceAfter { get; private set; }

        // The justification of an adjustment.
        public string? Reason { get; private set; }

        // The sale a sale or a sale cancellation movement belongs to.
        public Guid? SaleId { get; private set; }

        // The spreadsheet import an import movement belongs to.
        public Guid? ImportId { get; private set; }

        public Guid CreatedByUserId { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        private StockMovement() { }

        // The caller loads the variant locked for update, so no other movement changes its balance
        // between this check and the save.
        public static Result<StockMovement> RecordEntry(ProductVariant variant, int quantity, Guid userId, DateTime nowUtc)
        {
            if (quantity is < 1 or > MaxQuantity)
                return Result.Failure<StockMovement>(StockErrors.EntryQuantityInvalid);

            return Apply(variant, StockMovementType.Entry, quantity, reason: null, saleId: null, userId, nowUtc);
        }

        // The initial quantity a spreadsheet import gave a new variant.
        public static Result<StockMovement> RecordImport(ProductVariant variant, int quantity, Guid importId, Guid userId, DateTime nowUtc)
        {
            if (quantity is < 1 or > MaxQuantity)
                return Result.Failure<StockMovement>(StockErrors.EntryQuantityInvalid);

            var movementResult = Apply(variant, StockMovementType.Import, quantity, reason: null, saleId: null, userId, nowUtc);
            if (movementResult.IsSuccess)
                movementResult.Value.ImportId = importId;

            return movementResult;
        }

        // Only a sale records these, after checking the quantity, so the stock and the sale always agree.
        internal static Result<StockMovement> RecordSale(ProductVariant variant, int quantity, Guid saleId, Guid userId, DateTime nowUtc) =>
            Apply(variant, StockMovementType.Sale, -quantity, reason: null, saleId, userId, nowUtc);

        internal static Result<StockMovement> RecordSaleCancellation(ProductVariant variant, int quantity, Guid saleId, Guid userId, DateTime nowUtc) =>
            Apply(variant, StockMovementType.SaleCancellation, quantity, reason: null, saleId, userId, nowUtc);

        public static Result<StockMovement> RecordAdjustment(ProductVariant variant, int quantity, string? reason, Guid userId, DateTime nowUtc)
        {
            if (quantity == 0 || Math.Abs(quantity) > MaxQuantity)
                return Result.Failure<StockMovement>(StockErrors.AdjustmentQuantityInvalid);

            var collapsedReason = CatalogText.Collapse(reason);
            if (collapsedReason.Length == 0)
                return Result.Failure<StockMovement>(StockErrors.ReasonEmpty);

            if (collapsedReason.Length > ReasonMaxLength)
                return Result.Failure<StockMovement>(StockErrors.ReasonTooLong);

            return Apply(variant, StockMovementType.Adjustment, quantity, collapsedReason, saleId: null, userId, nowUtc);
        }

        private static Result<StockMovement> Apply(
            ProductVariant variant, StockMovementType type, int quantity, string? reason, Guid? saleId, Guid userId, DateTime nowUtc)
        {
            var changeResult = variant.ChangeStock(quantity);
            if (changeResult.IsFailure)
                return Result.Failure<StockMovement>(changeResult.Error);

            return new StockMovement
            {
                Id = Guid.NewGuid(),
                StoreId = variant.StoreId,
                VariantId = variant.Id,
                Type = type,
                Quantity = quantity,
                BalanceAfter = variant.StockQuantity,
                Reason = reason,
                SaleId = saleId,
                CreatedByUserId = userId,
                CreatedAtUtc = nowUtc
            };
        }
    }
}
