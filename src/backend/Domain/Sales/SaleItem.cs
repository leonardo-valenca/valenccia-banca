using Domain.Common;

namespace Domain.Sales
{
    public sealed class SaleItem : IStoreOwned
    {
        public Guid Id { get; private set; }

        public Guid StoreId { get; private set; }

        public Guid SaleId { get; private set; }

        public Guid VariantId { get; private set; }

        public int Quantity { get; private set; }

        // The product's price when the sale was made, so a later price change doesn't rewrite it.
        public decimal UnitPrice { get; private set; }

        private SaleItem() { }

        internal SaleItem(Guid storeId, Guid saleId, Guid variantId, int quantity, decimal unitPrice)
        {
            Id = Guid.NewGuid();
            StoreId = storeId;
            SaleId = saleId;
            VariantId = variantId;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }
    }
}
