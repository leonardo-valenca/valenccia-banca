using Domain.Catalog;

namespace Domain.Tests.Catalog;

public class CategoryTests
{
    private static readonly Guid StoreId = Guid.NewGuid();

    [Fact]
    public void Create_CollapsesWhitespaceAndStartsActive()
    {
        var result = Category.Create(StoreId, "  Camisetas   básicas ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Camisetas básicas", result.Value.Name);
        Assert.Equal(StoreId, result.Value.StoreId);
        Assert.True(result.Value.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_WithoutName_Fails(string? name)
    {
        Assert.Equal(CategoryErrors.NameEmpty, Category.Create(StoreId, name).Error);
    }

    [Fact]
    public void Create_NameLongerThanLimit_Fails()
    {
        Assert.Equal(CategoryErrors.NameTooLong, Category.Create(StoreId, new string('a', Category.NameMaxLength + 1)).Error);
    }

    [Fact]
    public void Rename_InvalidName_KeepsTheCurrentName()
    {
        var category = Category.Create(StoreId, "Vestidos").Value;

        var result = category.Rename(" ");

        Assert.True(result.IsFailure);
        Assert.Equal("Vestidos", category.Name);
    }
}
