using Domain.Catalog;
using Domain.Stock;

namespace Domain.Tests.Stock;

public class StockMovementTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 11, 9, 15, 30, 0, DateTimeKind.Utc);

    private static ProductVariant NewVariant(int stock = 0)
    {
        var product = Product.Create(Guid.NewGuid(), Guid.NewGuid(), "CAM001", "Camiseta Básica", null, 79.90m).Value;
        var variant = product.AddVariant("Preto", "M", "CAMBAS-PRE-M").Value;

        if (stock > 0)
            StockMovement.RecordEntry(variant, stock, UserId, Now);

        return variant;
    }

    [Fact]
    public void RecordEntry_AddsToTheBalanceAndRecordsWhoAndWhen()
    {
        var variant = NewVariant(stock: 2);

        var movement = StockMovement.RecordEntry(variant, 5, UserId, Now).Value;

        Assert.Equal(7, variant.StockQuantity);
        Assert.Equal(StockMovementType.Entry, movement.Type);
        Assert.Equal((5, 7), (movement.Quantity, movement.BalanceAfter));
        Assert.Equal((variant.StoreId, variant.Id), (movement.StoreId, movement.VariantId));
        Assert.Equal((UserId, Now), (movement.CreatedByUserId, movement.CreatedAtUtc));
        Assert.Null(movement.Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(StockMovement.MaxQuantity + 1)]
    public void RecordEntry_QuantityOutOfRange_FailsAndKeepsTheBalance(int quantity)
    {
        var variant = NewVariant(stock: 2);

        var result = StockMovement.RecordEntry(variant, quantity, UserId, Now);

        Assert.Equal(StockErrors.EntryQuantityInvalid, result.Error);
        Assert.Equal(2, variant.StockQuantity);
    }

    [Theory]
    [InlineData(-3, 2)]
    [InlineData(4, 9)]
    public void RecordAdjustment_ChangesTheBalanceEitherWay(int quantity, int expectedBalance)
    {
        var variant = NewVariant(stock: 5);

        var movement = StockMovement.RecordAdjustment(variant, quantity, "  Contagem   de inventário ", UserId, Now).Value;

        Assert.Equal(expectedBalance, variant.StockQuantity);
        Assert.Equal(StockMovementType.Adjustment, movement.Type);
        Assert.Equal((quantity, expectedBalance), (movement.Quantity, movement.BalanceAfter));
        Assert.Equal("Contagem de inventário", movement.Reason);
    }

    [Fact]
    public void RecordAdjustment_DownToZero_IsAllowed()
    {
        var variant = NewVariant(stock: 3);

        var result = StockMovement.RecordAdjustment(variant, -3, "Peças com defeito", UserId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, variant.StockQuantity);
    }

    [Fact]
    public void RecordAdjustment_BelowZero_FailsAndKeepsTheBalance()
    {
        var variant = NewVariant(stock: 3);

        var result = StockMovement.RecordAdjustment(variant, -4, "Peças com defeito", UserId, Now);

        Assert.Equal(StockErrors.NotEnoughStock("CAMBAS-PRE-M", 3), result.Error);
        Assert.Equal(3, variant.StockQuantity);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RecordAdjustment_WithoutReason_Fails(string? reason)
    {
        var variant = NewVariant(stock: 3);

        var result = StockMovement.RecordAdjustment(variant, -1, reason, UserId, Now);

        Assert.Equal(StockErrors.ReasonEmpty, result.Error);
        Assert.Equal(3, variant.StockQuantity);
    }

    [Fact]
    public void RecordAdjustment_ReasonTooLong_Fails()
    {
        var variant = NewVariant(stock: 3);

        var result = StockMovement.RecordAdjustment(variant, -1, new string('a', StockMovement.ReasonMaxLength + 1), UserId, Now);

        Assert.Equal(StockErrors.ReasonTooLong, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-(StockMovement.MaxQuantity + 1))]
    public void RecordAdjustment_QuantityOutOfRange_Fails(int quantity)
    {
        var variant = NewVariant(stock: 3);

        var result = StockMovement.RecordAdjustment(variant, quantity, "Contagem", UserId, Now);

        Assert.Equal(StockErrors.AdjustmentQuantityInvalid, result.Error);
        Assert.Equal(3, variant.StockQuantity);
    }

    [Fact]
    public void Movement_AboveTheMaximumBalance_Fails()
    {
        var variant = NewVariant();
        for (var balance = 0; balance + StockMovement.MaxQuantity <= ProductVariant.MaxStock; balance += StockMovement.MaxQuantity)
            StockMovement.RecordEntry(variant, StockMovement.MaxQuantity, UserId, Now);

        var result = StockMovement.RecordEntry(variant, StockMovement.MaxQuantity, UserId, Now);

        Assert.Equal(StockErrors.StockTooHigh, result.Error);
        Assert.True(variant.StockQuantity <= ProductVariant.MaxStock);
    }
}
