using Domain.Catalog;

namespace Domain.Tests.Catalog;

// The frontend suggests the same SKUs in its variant grid. Its tests use these examples too.
public class SkuSuggestionTests
{
    [Theory]
    [InlineData("BL001", "Preto", "M", "BL001-PRE-M")]
    [InlineData("BL001", "Azul marinho", "GG", "BL001-AZM-GG")]
    [InlineData("CAL-LINHO", "Off-white", "38", "CAL-LINHO-OFW-38")]
    [InlineData("BOLSA", "Caramelo", "Único", "BOLSA-CAR-UNICO")]
    [InlineData("BL001", "Verde água claro", "P", "BL001-VEAC-P")]
    public void For_JoinsTheModelCodeAShortColorAndTheSize(string modelCode, string color, string size, string expected)
    {
        Assert.Equal(expected, SkuSuggestion.For(modelCode, color, size));
    }

    [Fact]
    public void For_LongModelCode_IsShortenedSoTheSkuFits()
    {
        var sku = SkuSuggestion.For("VESTIDO-LONGO-ESTAMPADO-FLORAL-VERAO", "Verde água", "XGG");

        Assert.Equal("VESTIDO-LONGO-ESTAMPAD-VEA-XGG", sku);
        Assert.Equal(ProductVariant.SkuMaxLength, sku.Length);
    }

    [Fact]
    public void For_ModelCodeCutAtAHyphen_DoesNotLeaveTwoHyphensTogether()
    {
        Assert.Equal("VESTIDO-LONGO-ESTAMPADO-PRE-M", SkuSuggestion.For("VESTIDO-LONGO-ESTAMPADO-FLORAL", "Preto", "M"));
    }

    [Fact]
    public void For_ColorWithoutLettersOrDigits_LeavesItOut()
    {
        Assert.Equal("BL001-M", SkuSuggestion.For("BL001", "***", "M"));
    }

    [Fact]
    public void For_AlwaysGivesASkuTheVariantAccepts()
    {
        var sku = SkuSuggestion.For(new string('A', Product.ModelCodeMaxLength), "Verde água claro", "EXTRAGRAND");

        Assert.Equal(sku, ProductVariant.NormalizeSku(sku).Value);
    }

    [Fact]
    public void Numbered_AddsACounterFromTwoOn()
    {
        Assert.Equal("BL001-VER-M", SkuSuggestion.Numbered("BL001-VER-M", 1));
        Assert.Equal("BL001-VER-M-2", SkuSuggestion.Numbered("BL001-VER-M", 2));
        Assert.Equal("BL001-VER-M-13", SkuSuggestion.Numbered("BL001-VER-M", 13));
    }

    [Fact]
    public void Numbered_SkuAtTheLimit_GivesRoomToTheCounter()
    {
        var numbered = SkuSuggestion.Numbered("VESTIDO-LONGO-ESTAMPAD-VEA-XGG", 2);

        Assert.Equal("VESTIDO-LONGO-ESTAMPAD-VEA-X-2", numbered);
        Assert.Equal(ProductVariant.SkuMaxLength, numbered.Length);
    }
}
