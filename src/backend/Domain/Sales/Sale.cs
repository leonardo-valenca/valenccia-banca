using Domain.Catalog;
using Domain.Common;
using Domain.Customers;
using Domain.Stock;

namespace Domain.Sales
{
    // An in store sale. Each item takes its quantity from the variant's balance through a stock
    // movement saved with the sale, and is priced from the catalog, never from the request. A sale is
    // never deleted: a mistake is cancelled, which returns the pieces and keeps the sale in the history.
    public sealed class Sale : IStoreOwned
    {
        public const int MaxItems = 100;
        public const int CancellationReasonMaxLength = 200;

        private readonly List<SaleItem> _items = [];

        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        // Sequential within the store, so a sale can be found by the number on the screen.
        public int Number { get; private set; }

        public Guid? CustomerId { get; private set; }

        public PaymentMethod PaymentMethod { get; private set; }

        public decimal Total { get; private set; }

        public Guid CreatedByUserId { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public DateTime? CancelledAtUtc { get; private set; }

        public Guid? CancelledByUserId { get; private set; }

        public string? CancellationReason { get; private set; }

        public bool IsCancelled => CancelledAtUtc is not null;

        public IReadOnlyCollection<SaleItem> Items => _items;

        private Sale() { }

        // The caller reserves the number, so two sales of the store never get the same one.
        public static Result<Sale> Start(Guid storeId, int number, Customer? customer, PaymentMethod? paymentMethod, Guid userId, DateTime nowUtc)
        {
            if (paymentMethod is not { } method || !Enum.IsDefined(method))
                return Result.Failure<Sale>(SaleErrors.PaymentMethodInvalid);

            if (customer is { IsActive: false })
                return Result.Failure<Sale>(SaleErrors.CustomerInactive);

            return new Sale
            {
                Id = Guid.NewGuid(),
                StoreId = storeId,
                Number = number,
                CustomerId = customer?.Id,
                PaymentMethod = method,
                CreatedByUserId = userId,
                CreatedAtUtc = nowUtc
            };
        }

        // The caller loads the variant locked for update, so no other movement changes its balance
        // between this check and the save. Returns the movement to save with the sale.
        public Result<StockMovement> AddItem(Product product, ProductVariant variant, int quantity)
        {
            if (variant.ProductId != product.Id)
                throw new ArgumentException("The variant must belong to the product.", nameof(variant));

            if (quantity is < 1 or > StockMovement.MaxQuantity)
                return Result.Failure<StockMovement>(SaleErrors.QuantityInvalid);

            if (!product.IsActive || !variant.IsActive)
                return Result.Failure<StockMovement>(SaleErrors.ItemUnavailable(variant.Sku));

            if (_items.Any(item => item.VariantId == variant.Id))
                return Result.Failure<StockMovement>(SaleErrors.ItemRepeated(variant.Sku));

            if (_items.Count == MaxItems)
                return Result.Failure<StockMovement>(SaleErrors.TooManyItems);

            var balance = variant.StockQuantity;
            var movementResult = StockMovement.RecordSale(variant, quantity, Id, CreatedByUserId, CreatedAtUtc);
            if (movementResult.IsFailure)
            {
                return movementResult.Error.Code == StockErrors.NotEnoughStockCode
                    ? Result.Failure<StockMovement>(SaleErrors.NotEnoughStock(variant.Sku, balance))
                    : movementResult;
            }

            _items.Add(new SaleItem(StoreId, Id, variant.Id, quantity, product.Price));
            Total += product.Price * quantity;
            return movementResult;
        }

        // Returns every piece to its variant, each with a movement that refers to this sale. The caller
        // locks the sale and the variants, so a sale is cancelled only once.
        public Result<IReadOnlyList<StockMovement>> Cancel(IReadOnlyCollection<ProductVariant> variants, string? reason, Guid userId, DateTime nowUtc)
        {
            if (IsCancelled)
                return Result.Failure<IReadOnlyList<StockMovement>>(SaleErrors.AlreadyCancelled);

            var collapsedReason = CatalogText.Collapse(reason);
            if (collapsedReason.Length == 0)
                return Result.Failure<IReadOnlyList<StockMovement>>(SaleErrors.CancellationReasonEmpty);

            if (collapsedReason.Length > CancellationReasonMaxLength)
                return Result.Failure<IReadOnlyList<StockMovement>>(SaleErrors.CancellationReasonTooLong);

            var movements = new List<StockMovement>(_items.Count);
            foreach (var item in _items)
            {
                var variant = variants.SingleOrDefault(candidate => candidate.Id == item.VariantId)
                    ?? throw new ArgumentException("Every variant of the sale must be given.", nameof(variants));

                var movementResult = StockMovement.RecordSaleCancellation(variant, item.Quantity, Id, userId, nowUtc);
                if (movementResult.IsFailure)
                    return Result.Failure<IReadOnlyList<StockMovement>>(movementResult.Error);

                movements.Add(movementResult.Value);
            }

            CancelledAtUtc = nowUtc;
            CancelledByUserId = userId;
            CancellationReason = collapsedReason;
            return movements;
        }
    }
}
