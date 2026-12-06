using Application.Imports;

namespace Application.Tests.Imports;

public class ImportValuesTests
{
    [Theory]
    [InlineData("89,90", "89.90")]
    [InlineData("89.90", "89.90")]
    [InlineData("89", "89")]
    [InlineData("1.234,56", "1234.56")]
    [InlineData("1,234.56", "1234.56")]
    [InlineData("1.234", "1234")]
    [InlineData("1.234.567,8", "1234567.8")]
    [InlineData("R$ 89,90", "89.90")]
    [InlineData("R$ 89,90", "89.90")]
    public void TryParsePrice_ReadsTheWaysSpreadsheetsWritePrices(string text, string expected)
    {
        Assert.True(ImportValues.TryParsePrice(text, out var price));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), price);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("89,90,10")]
    [InlineData("-10")]
    [InlineData("1.234,56,7")]
    [InlineData("US$ 10")]
    public void TryParsePrice_RefusesWhatIsNotAPrice(string text)
    {
        Assert.False(ImportValues.TryParsePrice(text, out _));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("0", 0)]
    [InlineData("12", 12)]
    public void TryParseQuantity_ReadsWholeNumbers_AndAnEmptyCellAsZero(string text, int expected)
    {
        Assert.True(ImportValues.TryParseQuantity(text, out var quantity));
        Assert.Equal(expected, quantity);
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("-1")]
    [InlineData("1.000")]
    [InlineData("dez")]
    [InlineData("99999999999")]
    public void TryParseQuantity_RefusesAnythingButDigits(string text)
    {
        Assert.False(ImportValues.TryParseQuantity(text, out _));
    }
}
