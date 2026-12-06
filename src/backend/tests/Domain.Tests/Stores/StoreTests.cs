using Domain.Stores;

namespace Domain.Tests.Stores;

public class StoreTests
{
    [Fact]
    public void Create_TrimsTheName()
    {
        var result = Store.Create("  Loja Centro  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Loja Centro", result.Value.Name);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutName_Fails(string? name)
    {
        var result = Store.Create(name);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NameEmpty, result.Error);
    }

    [Fact]
    public void Create_NameLongerThanLimit_Fails()
    {
        var result = Store.Create(new string('a', Store.NameMaxLength + 1));

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.NameTooLong, result.Error);
    }

    [Fact]
    public void Rename_ValidName_ReplacesTheName()
    {
        var store = Store.Create("Loja Centro").Value;

        var result = store.Rename(" Loja Bairro ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Loja Bairro", store.Name);
    }

    [Fact]
    public void Rename_InvalidName_KeepsTheCurrentName()
    {
        var store = Store.Create("Loja Centro").Value;

        var result = store.Rename(" ");

        Assert.True(result.IsFailure);
        Assert.Equal("Loja Centro", store.Name);
    }

    [Fact]
    public void Create_StartsWithTheDefaultLowStockThreshold()
    {
        var store = Store.Create("Loja Centro").Value;

        Assert.Equal(Store.DefaultLowStockThreshold, store.LowStockThreshold);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(Store.MaxLowStockThreshold)]
    public void ChangeLowStockThreshold_WithinRange_ReplacesTheThreshold(int threshold)
    {
        var store = Store.Create("Loja Centro").Value;

        var result = store.ChangeLowStockThreshold(threshold);

        Assert.True(result.IsSuccess);
        Assert.Equal(threshold, store.LowStockThreshold);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Store.MaxLowStockThreshold + 1)]
    public void ChangeLowStockThreshold_OutOfRange_KeepsTheCurrentThreshold(int threshold)
    {
        var store = Store.Create("Loja Centro").Value;

        var result = store.ChangeLowStockThreshold(threshold);

        Assert.True(result.IsFailure);
        Assert.Equal(StoreErrors.LowStockThresholdOutOfRange, result.Error);
        Assert.Equal(Store.DefaultLowStockThreshold, store.LowStockThreshold);
    }
}
