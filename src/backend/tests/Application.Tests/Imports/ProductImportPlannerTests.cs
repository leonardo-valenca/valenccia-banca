using System.Text;
using Application.Imports;
using Application.Imports.Csv;
using Domain.Catalog;

namespace Application.Tests.Imports;

public class ProductImportPlannerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();

    private const string Header = "Código do modelo;Nome;Categoria;Cor;Tamanho;SKU;Preço;Quantidade inicial";

    private static ImportPlan Plan(string csv, ImportCatalog? catalog = null) => Plan(Encoding.UTF8.GetBytes(csv), catalog);

    private static ImportPlan Plan(byte[] content, ImportCatalog? catalog = null)
    {
        var table = CsvReader.Read(content, 100).Value;
        var pairs = VariationColumns.Find(table.Headers);
        var mapping = ImportMapping.Suggest(table.Headers, pairs);
        return ProductImportPlanner.Build(table, mapping, pairs, catalog ?? Catalog());
    }

    private static ImportCatalog Catalog(IEnumerable<Category>? categories = null, IEnumerable<string>? modelCodes = null, IEnumerable<string>? skus = null) =>
        new(categories?.ToList() ?? [], (modelCodes ?? []).ToHashSet(), (skus ?? []).ToHashSet());

    private static ImportLine Line(ImportPlan plan, int lineNumber) => plan.Lines.Single(line => line.LineNumber == lineNumber);

    [Fact]
    public void TheTemplate_ImportsWithoutErrors()
    {
        var plan = Plan(ProductImportTemplate.Content());

        Assert.False(plan.HasErrors, string.Join(" | ", plan.Lines.SelectMany(line => line.Errors)));
        Assert.Equal((2, 5, 14, 4), (plan.ProductCount, plan.VariantCount, plan.PieceCount, plan.GeneratedSkuCount));
        Assert.Equal(["Blusas", "Calças"], plan.NewCategories);
        Assert.Equal(["BL001-PRE-P", "BL001-PRE-M", "BL001-AZUL-P"], plan.Lines.Take(3).Select(line => line.Sku));
    }

    [Fact]
    public void LinesOfAModel_TakeNameCategoryAndPriceFromTheFirstLine_AndCannotContradictIt()
    {
        var plan = Plan($"""
            {Header}
            BL001;Blusa;Blusas;Preta;P;;89,90;1
            bl001;;;Preta;M;;;2
            BL001;Blusa Nova;;Azul;P;;;3
            BL001;;;Azul;M;;99,90;4
            BL001;BLUSA;blusas;Verde;P;;89.90;5
            """);

        Assert.Equal(("Blusa", "Blusas", 89.90m), (Line(plan, 3).ProductName, Line(plan, 3).CategoryName, Line(plan, 3).Price!.Value));
        Assert.True(Line(plan, 3).IsValid);
        Assert.Equal("O nome é diferente do informado na linha 2 para o modelo BL001.", Assert.Single(Line(plan, 4).Errors));
        Assert.StartsWith("O preço é diferente do informado na linha 2", Assert.Single(Line(plan, 5).Errors));
        Assert.True(Line(plan, 6).IsValid);
    }

    [Fact]
    public void AModelWithoutNameCategoryOrPrice_MarksAllItsLines()
    {
        var plan = Plan($"""
            {Header}
            BL001;;Blusas;Preta;P;;89,90;1
            BL001;;;Preta;M;;;1
            """);

        Assert.All(plan.Lines, line => Assert.Contains("Falta o nome do produto do modelo BL001.", line.Errors));
    }

    [Fact]
    public void AModelCodeTheStoreAlreadyHas_RejectsAllItsLines_WithoutTouchingTheOthers()
    {
        var plan = Plan($"""
            {Header}
            BL001;Blusa;Blusas;Preta;P;;89,90;1
            BL001;;;Preta;M;;;1
            CL010;Calça;Calças;Azul;38;;189,90;1
            """, Catalog(modelCodes: ["BL001"]));

        Assert.All(plan.Lines.Take(2), line => Assert.StartsWith("O código BL001 já está cadastrado na loja.", Assert.Single(line.Errors)));
        Assert.True(Line(plan, 4).IsValid);
        Assert.True(plan.HasErrors);
    }

    [Fact]
    public void RepeatedCombinationsAndSkus_InTheFileOrInTheStore_AreErrors()
    {
        var plan = Plan($"""
            {Header}
            BL001;Blusa;Blusas;Preta;P;BL-1;89,90;1
            BL001;;;PRETA;p;BL-2;;1
            BL001;;;Azul;P;bl-1;;1
            BL001;;;Azul;M;USADO-1;;1
            """, Catalog(skus: ["USADO-1"]));

        Assert.Equal("Preta P repete a linha 2 do modelo BL001.", Assert.Single(Line(plan, 3).Errors));
        Assert.Equal("O SKU BL-1 aparece mais de uma vez na planilha (linhas 2, 4).", Assert.Single(Line(plan, 2).Errors));
        Assert.Equal("O SKU BL-1 aparece mais de uma vez na planilha (linhas 2, 4).", Assert.Single(Line(plan, 4).Errors));
        Assert.Equal(ProductErrors.SkuAlreadyInUse("USADO-1").Message, Assert.Single(Line(plan, 5).Errors));
    }

    [Fact]
    public void GeneratedSkus_AvoidThoseOfTheStoreAndOfTheFile()
    {
        var plan = Plan($"""
            {Header}
            BL001;Blusa;Blusas;Verde;M;;89,90;1
            BL001;;;Vermelho;M;;;1
            BL001;;;Vinho;M;BL001-VER-M-2;;1
            BL001;;;Azul;M;;;1
            """, Catalog(skus: ["BL001-AZU-M"]));

        Assert.Equal(["BL001-VER-M", "BL001-VER-M-3", "BL001-VER-M-2", "BL001-AZU-M-2"], plan.Lines.Select(line => line.Sku));
        Assert.Equal([true, true, false, true], plan.Lines.Select(line => line.IsSkuGenerated));
        Assert.False(plan.HasErrors);
    }

    [Fact]
    public void Categories_MatchTheStoreIgnoringCase_AnInactiveOneIsAnError_AndANewOneIsListedOnce()
    {
        var shirts = Category.Create(StoreId, "Camisetas").Value;
        var oldCollection = Category.Create(StoreId, "Coleção antiga").Value;
        oldCollection.SetActive(false);

        var plan = Plan($"""
            {Header}
            CA1;Camiseta;CAMISETAS;Preta;P;;50;0
            CO1;Vestido;coleção antiga;Preta;P;;50;0
            SA1;Saia;Saias;Preta;P;;50;0
            SA2;Saia Longa;SAIAS;Preta;P;;50;0
            """, Catalog(categories: [shirts, oldCollection]));

        Assert.Equal(("Camisetas", false), (Line(plan, 2).CategoryName, Line(plan, 2).IsNewCategory));
        Assert.Equal("A categoria Coleção antiga está inativa. Ative a categoria ou use outra.", Assert.Single(Line(plan, 3).Errors));
        Assert.Equal(["Saias"], plan.NewCategories);
        Assert.Equal(("Saias", true), (Line(plan, 5).CategoryName, Line(plan, 5).IsNewCategory));
    }

    [Fact]
    public void InvalidValues_AreReportedOnTheirLine()
    {
        var plan = Plan($"""
            {Header}
            BL 001;Blusa;Blusas;Preta;P;;89,90;1
            BL002;Blusa;Blusas;;P;;89,90;1
            BL003;Blusa;Blusas;Preta;P;;oitenta;1
            BL004;Blusa;Blusas;Preta;P;;0;1
            BL005;Blusa;Blusas;Preta;P;;89,90;-1
            BL006;Blusa;Blusas;Preta;P;SKU COM ESPAÇO;89,90;10000
            """);

        Assert.Equal(ProductErrors.ModelCodeInvalidFormat.Message, Assert.Single(Line(plan, 2).Errors));
        Assert.Equal(ProductErrors.ColorEmpty.Message, Assert.Single(Line(plan, 3).Errors));
        Assert.Equal("Preço inválido. Use números como 89,90.", Assert.Single(Line(plan, 4).Errors));
        Assert.Equal(ProductErrors.PriceInvalid.Message, Assert.Single(Line(plan, 5).Errors));
        Assert.Equal("A quantidade inicial deve ser um número inteiro de 0 a 9.999.", Assert.Single(Line(plan, 6).Errors));
        Assert.Equal(2, Line(plan, 7).Errors.Count);
    }

    [Fact]
    public void NuvemshopRows_ReadColorAndSizeFromTheVariationPairs()
    {
        var plan = Plan("""
            Identificador URL;Nome;Categorias;Nome da variação 1;Valor da variação 1;Nome da variação 2;Valor da variação 2;Preço;Estoque;SKU
            blusa-basica;Blusa Básica;Blusas;Cor;Preta;Tamanho;P;89,90;3;
            blusa-basica;;;Cor;Preta;Tamanho;M;89,90;;
            """);

        Assert.False(plan.HasErrors, string.Join(" | ", plan.Lines.SelectMany(line => line.Errors)));
        Assert.Equal(["BLUSA-BASICA Preta P 3", "BLUSA-BASICA Preta M 0"], plan.Lines.Select(line => $"{line.ModelCode} {line.Color} {line.Size} {line.Quantity}"));
    }
}
