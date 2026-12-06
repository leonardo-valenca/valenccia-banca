using Domain.Catalog;
using Domain.Customers;
using Domain.Sales;
using Domain.Stock;

namespace Domain.Tests.Sales;

public class SaleTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid Attendant = Guid.NewGuid();
    private static readonly Guid Administrator = Guid.NewGuid();
    private static readonly DateTime SoldAt = new(2026, 11, 15, 14, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime CancelledAt = SoldAt.AddHours(2);

    private readonly Product _product = Product.Create(StoreId, Guid.NewGuid(), "CAM001", "Camiseta Básica", null, 79.90m).Value;
    private readonly ProductVariant _medium;
    private readonly ProductVariant _small;

    public SaleTests()
    {
        _medium = WithStock(_product.AddVariant("Preto", "M", "CAM001-PRE-M").Value, 3);
        _small = WithStock(_product.AddVariant("Preto", "P", "CAM001-PRE-P").Value, 5);
    }

    private static ProductVariant WithStock(ProductVariant variant, int quantity)
    {
        StockMovement.RecordEntry(variant, quantity, Attendant, SoldAt.AddDays(-1));
        return variant;
    }

    private static Sale NewSale(Customer? customer = null) =>
        Sale.Start(StoreId, 7, customer, PaymentMethod.Pix, Attendant, SoldAt).Value;

    [Fact]
    public void Start_WithoutPaymentMethod_Fails()
    {
        Assert.Equal(SaleErrors.PaymentMethodInvalid, Sale.Start(StoreId, 1, null, null, Attendant, SoldAt).Error);
        Assert.Equal(SaleErrors.PaymentMethodInvalid, Sale.Start(StoreId, 1, null, (PaymentMethod)42, Attendant, SoldAt).Error);
    }

    [Fact]
    public void Start_WithAnInactiveCustomer_Fails()
    {
        var customer = Customer.Create(StoreId, "Ana", null, null, null, false, Attendant, SoldAt).Value;
        customer.SetActive(false);

        Assert.Equal(SaleErrors.CustomerInactive, Sale.Start(StoreId, 1, customer, PaymentMethod.Cash, Attendant, SoldAt).Error);
    }

    [Fact]
    public void Start_KeepsTheNumberCustomerAndAuthor()
    {
        var customer = Customer.Create(StoreId, "Ana", null, null, null, false, Attendant, SoldAt).Value;

        var sale = NewSale(customer);

        Assert.Equal((7, customer.Id, PaymentMethod.Pix), (sale.Number, sale.CustomerId, sale.PaymentMethod));
        Assert.Equal((Attendant, SoldAt), (sale.CreatedByUserId, sale.CreatedAtUtc));
        Assert.False(sale.IsCancelled);
    }

    [Fact]
    public void AddItem_TakesTheQuantityFromThatVariantOnly_AtTheCatalogPrice()
    {
        var sale = NewSale();

        var movement = sale.AddItem(_product, _medium, 2).Value;

        Assert.Equal((3 - 2, 5), (_medium.StockQuantity, _small.StockQuantity));
        Assert.Equal((StockMovementType.Sale, -2, 1, sale.Id), (movement.Type, movement.Quantity, movement.BalanceAfter, movement.SaleId));
        Assert.Equal((Attendant, SoldAt), (movement.CreatedByUserId, movement.CreatedAtUtc));

        var item = Assert.Single(sale.Items);
        Assert.Equal((_medium.Id, 2, 79.90m), (item.VariantId, item.Quantity, item.UnitPrice));
        Assert.Equal(159.80m, sale.Total);
    }

    [Fact]
    public void AddItem_KeepsThePriceOfTheMomentOfTheSale()
    {
        var sale = NewSale();
        sale.AddItem(_product, _medium, 1);

        _product.Update(_product.CategoryId, _product.Name, null, 99.90m);
        sale.AddItem(_product, _small, 1);

        Assert.Equal([79.90m, 99.90m], sale.Items.Select(item => item.UnitPrice));
        Assert.Equal(179.80m, sale.Total);
    }

    [Fact]
    public void AddItem_MoreThanTheBalance_FailsAndChangesNothing()
    {
        var sale = NewSale();

        var result = sale.AddItem(_product, _medium, 4);

        Assert.Equal(SaleErrors.NotEnoughStock("CAM001-PRE-M", 3), result.Error);
        Assert.Equal(3, _medium.StockQuantity);
        Assert.Empty(sale.Items);
        Assert.Equal(0m, sale.Total);
    }

    [Fact]
    public void AddItem_InactiveVariantOrProduct_IsRefused()
    {
        _product.SetVariantActive(_small.Id, false);
        Assert.Equal(SaleErrors.ItemUnavailable("CAM001-PRE-P"), NewSale().AddItem(_product, _small, 1).Error);

        _product.SetActive(false);
        Assert.Equal(SaleErrors.ItemUnavailable("CAM001-PRE-M"), NewSale().AddItem(_product, _medium, 1).Error);
        Assert.Equal(3, _medium.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(StockMovement.MaxQuantity + 1)]
    public void AddItem_QuantityOutOfRange_IsRefused(int quantity)
    {
        Assert.Equal(SaleErrors.QuantityInvalid, NewSale().AddItem(_product, _medium, quantity).Error);
    }

    [Fact]
    public void AddItem_SameVariantTwice_IsRefused()
    {
        var sale = NewSale();
        sale.AddItem(_product, _medium, 1);

        Assert.Equal(SaleErrors.ItemRepeated("CAM001-PRE-M"), sale.AddItem(_product, _medium, 1).Error);
        Assert.Equal(2, _medium.StockQuantity);
    }

    [Fact]
    public void Cancel_ReturnsEveryPiece_AndKeepsWhoCancelledAndWhy()
    {
        var sale = NewSale();
        sale.AddItem(_product, _medium, 2);
        sale.AddItem(_product, _small, 1);

        var movements = sale.Cancel([_small, _medium], "  Venda   lançada em dobro ", Administrator, CancelledAt).Value;

        Assert.Equal((3, 5), (_medium.StockQuantity, _small.StockQuantity));
        Assert.All(movements, movement =>
        {
            Assert.Equal(StockMovementType.SaleCancellation, movement.Type);
            Assert.Equal((sale.Id, Administrator, CancelledAt), (movement.SaleId, movement.CreatedByUserId, movement.CreatedAtUtc));
        });
        Assert.Equal([2, 1], movements.Select(movement => movement.Quantity));
        Assert.True(sale.IsCancelled);
        Assert.Equal((CancelledAt, Administrator, "Venda lançada em dobro"), (sale.CancelledAtUtc!.Value, sale.CancelledByUserId!.Value, sale.CancellationReason));
        Assert.Equal(239.70m, sale.Total);
    }

    [Fact]
    public void Cancel_WithoutReason_FailsAndReturnsNothing()
    {
        var sale = NewSale();
        sale.AddItem(_product, _medium, 2);

        Assert.Equal(SaleErrors.CancellationReasonEmpty, sale.Cancel([_medium], "   ", Administrator, CancelledAt).Error);
        Assert.Equal(1, _medium.StockQuantity);
        Assert.False(sale.IsCancelled);
    }

    [Fact]
    public void Cancel_ASecondTime_IsRefused()
    {
        var sale = NewSale();
        sale.AddItem(_product, _medium, 2);
        sale.Cancel([_medium], "Engano", Administrator, CancelledAt);

        Assert.Equal(SaleErrors.AlreadyCancelled, sale.Cancel([_medium], "Engano", Administrator, CancelledAt).Error);
        Assert.Equal(3, _medium.StockQuantity);
    }
}
