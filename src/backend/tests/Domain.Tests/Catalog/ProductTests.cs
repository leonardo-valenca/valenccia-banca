using Domain.Catalog;

namespace Domain.Tests.Catalog;

public class ProductTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid CategoryId = Guid.NewGuid();

    private static Product NewProduct() => Product.Create(StoreId, CategoryId, "CAM001", "Camiseta Básica", null, 79.90m).Value;

    [Fact]
    public void Create_KeepsTheValuesAndStartsActiveWithoutVariants()
    {
        var result = Product.Create(StoreId, CategoryId, " cam001 ", " Camiseta   Básica ", "  Algodão  ", 79.90m);

        Assert.True(result.IsSuccess);
        Assert.Equal("CAM001", result.Value.ModelCode);
        Assert.Equal("Camiseta Básica", result.Value.Name);
        Assert.Equal("Algodão", result.Value.Description);
        Assert.Equal(79.90m, result.Value.Price);
        Assert.True(result.Value.IsActive);
        Assert.Empty(result.Value.Variants);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_WithoutModelCode_Fails(string? modelCode)
    {
        Assert.Equal(ProductErrors.ModelCodeEmpty, Product.Create(StoreId, CategoryId, modelCode, "Camiseta", null, 10m).Error);
    }

    [Theory]
    [InlineData("CAM 001")]
    [InlineData("CALÇA01")]
    [InlineData("CAM_001")]
    [InlineData("CAM--001")]
    [InlineData("CAM001-")]
    public void Create_ModelCodeOutsideTheFormat_Fails(string modelCode)
    {
        Assert.Equal(ProductErrors.ModelCodeInvalidFormat, Product.Create(StoreId, CategoryId, modelCode, "Camiseta", null, 10m).Error);
    }

    [Fact]
    public void Create_ModelCodeUpToTheLimit_IsAccepted_AndOneCharacterMoreFails()
    {
        var longest = new string('A', Product.ModelCodeMaxLength);

        Assert.Equal(longest, Product.Create(StoreId, CategoryId, longest, "Camiseta", null, 10m).Value.ModelCode);
        Assert.Equal(ProductErrors.ModelCodeTooLong, Product.Create(StoreId, CategoryId, longest + "A", "Camiseta", null, 10m).Error);
    }

    [Fact]
    public void Update_KeepsTheModelCode()
    {
        var product = NewProduct();

        product.Update(CategoryId, "Outro nome", null, 10m);

        Assert.Equal("CAM001", product.ModelCode);
    }

    [Fact]
    public void Create_BlankDescription_IsStoredAsNoDescription()
    {
        Assert.Null(Product.Create(StoreId, CategoryId, "CAM001", "Camiseta", "   ", 10m).Value.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.555)]
    public void Create_PriceNotPositiveOrWithMoreThanTwoDecimals_Fails(decimal price)
    {
        Assert.Equal(ProductErrors.PriceInvalid, Product.Create(StoreId, CategoryId, "CAM001", "Camiseta", null, price).Error);
    }

    [Fact]
    public void Create_PriceAboveLimit_Fails()
    {
        Assert.Equal(ProductErrors.PriceTooHigh, Product.Create(StoreId, CategoryId, "CAM001", "Camiseta", null, Product.MaxPrice + 0.01m).Error);
    }

    [Fact]
    public void Update_InvalidValue_ChangesNothing()
    {
        var product = NewProduct();

        var result = product.Update(Guid.NewGuid(), "Outro nome", null, 0);

        Assert.True(result.IsFailure);
        Assert.Equal("Camiseta Básica", product.Name);
        Assert.Equal(CategoryId, product.CategoryId);
    }

    [Fact]
    public void AddVariant_NormalizesColorSizeAndSku()
    {
        var product = NewProduct();

        var result = product.AddVariant("  AZUL   marinho ", " gg ", " cambas-azm-gg ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Azul marinho", result.Value.Color);
        Assert.Equal("GG", result.Value.Size);
        Assert.Equal("CAMBAS-AZM-GG", result.Value.Sku);
        Assert.Equal(product.Id, result.Value.ProductId);
        Assert.Equal(StoreId, result.Value.StoreId);
    }

    [Fact]
    public void AddVariant_SameColorAndSizeTypedDifferently_IsRefused()
    {
        var product = NewProduct();
        product.AddVariant("Preto", "M", "SKU-1");

        var result = product.AddVariant("PRETO", "m", "SKU-2");

        Assert.Equal("Product.VariantDuplicated", result.Error.Code);
        Assert.Single(product.Variants);
    }

    [Fact]
    public void AddVariant_SkuAlreadyInTheProduct_IsRefused()
    {
        var product = NewProduct();
        product.AddVariant("Preto", "M", "SKU-1");

        var result = product.AddVariant("Branco", "M", "sku-1");

        Assert.Equal("Product.SkuRepeated", result.Error.Code);
    }

    [Theory]
    [InlineData("CAM BAS")]
    [InlineData("CAMISÃO")]
    [InlineData("-CAM")]
    [InlineData("CAM--BAS")]
    public void AddVariant_SkuWithCharactersOutsideTheFormat_IsRefused(string sku)
    {
        Assert.Equal(ProductErrors.SkuInvalidFormat, NewProduct().AddVariant("Preto", "M", sku).Error);
    }

    [Fact]
    public void AddVariant_MissingColor_IsRefused()
    {
        Assert.Equal(ProductErrors.ColorEmpty, NewProduct().AddVariant(" ", "M", "SKU-1").Error);
    }

    [Fact]
    public void SetVariantActive_And_RemoveVariant_UnknownVariant_Fail()
    {
        var product = NewProduct();

        Assert.Equal(ProductErrors.VariantNotFound, product.SetVariantActive(Guid.NewGuid(), false).Error);
        Assert.Equal(ProductErrors.VariantNotFound, product.RemoveVariant(Guid.NewGuid()).Error);
    }

    [Fact]
    public void RemoveVariant_TakesItOutOfTheProduct()
    {
        var product = NewProduct();
        var variant = product.AddVariant("Preto", "M", "SKU-1").Value;

        Assert.True(product.RemoveVariant(variant.Id).IsSuccess);
        Assert.Empty(product.Variants);
    }
}
