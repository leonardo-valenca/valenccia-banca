using Application.Imports;

namespace Application.Tests.Imports;

public class ImportMappingTests
{
    private static ImportMapping Suggest(params string[] headers) =>
        ImportMapping.Suggest(headers, VariationColumns.Find(headers));

    [Fact]
    public void Suggest_TheTemplateHeaders_MatchEveryField()
    {
        var mapping = Suggest("Código do modelo", "Nome", "Categoria", "Cor", "Tamanho", "SKU", "Preço", "Quantidade inicial");

        Assert.Equal(new ImportMapping(0, 1, 2, 3, 4, 5, 6, 7), mapping);
        Assert.Empty(mapping.MissingFields());
    }

    [Fact]
    public void Suggest_UsualVariationsOfTheHeaders_IgnoringCaseAccentsAndPunctuation()
    {
        var mapping = Suggest("REFERÊNCIA", "Produto", "categorias", "COR", "Tam.", "Valor", "Qtd.");

        Assert.Equal(new ImportMapping(0, 1, 2, 3, 4, null, 5, 6), mapping);
    }

    [Fact]
    public void Suggest_NuvemshopHeaders_TakeColorAndSizeFromTheVariationPairs()
    {
        var mapping = Suggest(
            "Identificador URL", "Nome", "Categorias", "Nome da variação 1", "Valor da variação 1",
            "Nome da variação 2", "Valor da variação 2", "Preço", "Preço promocional", "Estoque", "SKU");

        Assert.True(mapping.VariationPairs);
        Assert.Equal((0, 1, 2, 7, 9, 10), (mapping.ModelCode!.Value, mapping.Name!.Value, mapping.Category!.Value, mapping.Price!.Value, mapping.Quantity!.Value, mapping.Sku!.Value));
        Assert.Empty(mapping.MissingFields());
    }

    [Fact]
    public void MissingFields_AreTheRequiredOnesWithoutAColumn_SkuAndQuantityBeingOptional()
    {
        var mapping = Suggest("Modelo", "Cor", "Tamanho", "Coluna sem nome conhecido");

        Assert.Equal([ImportField.Name, ImportField.Category, ImportField.Price], mapping.MissingFields());
    }

    [Fact]
    public void Validate_RefusesColumnsOutsideTheFileOrUsedTwice()
    {
        var headers = new[] { "A", "B", "C" };
        var pairs = VariationColumns.Find(headers);

        Assert.True(new ImportMapping(0, 1, 2, null, null, null, null, null).Validate(3, pairs).IsSuccess);
        Assert.Equal(ImportErrors.MappingInvalid, new ImportMapping(0, 1, 3, null, null, null, null, null).Validate(3, pairs).Error);
        Assert.Equal(ImportErrors.MappingRepeated, new ImportMapping(0, 1, 1, null, null, null, null, null).Validate(3, pairs).Error);
        Assert.Equal(ImportErrors.MappingInvalid, new ImportMapping(0, 1, 2, null, null, null, null, null, VariationPairs: true).Validate(3, pairs).Error);
    }
}
