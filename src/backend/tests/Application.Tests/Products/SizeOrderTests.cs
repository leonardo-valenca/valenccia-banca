using Application.Products;

namespace Application.Tests.Products;

public class SizeOrderTests
{
    [Fact]
    public void Key_PutsLetterSizesFirstThenNumbersThenTheRest()
    {
        string[] sizes = ["ÚNICO", "38", "GG", "P", "36", "M", "G", "PP", "40"];

        var ordered = sizes.OrderBy(SizeOrder.Key);

        Assert.Equal(["PP", "P", "M", "G", "GG", "36", "38", "40", "ÚNICO"], ordered);
    }
}
