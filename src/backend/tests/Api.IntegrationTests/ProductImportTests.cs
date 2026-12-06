using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Categories.Responses;
using Application.Common;
using Application.Imports;
using Application.Products.Responses;
using Domain.Stock;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class ProductImportTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string Preview = "/api/imports/products/preview";
    private const string Confirm = "/api/imports/products";

    private readonly HttpClient _client = factory.CreateClient();

    static ProductImportTests() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    private async Task<ApiSession> AdministratorAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        return await ApiSession.LoginAsync(_client, store.AdministratorEmail);
    }

    private static MultipartFormDataContent Form(byte[] content, string fileName = "planilha.csv", ImportMapping? mapping = null, string? rawMapping = null)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(file, "file", fileName);

        var mappingJson = rawMapping ?? (mapping is null ? null : JsonSerializer.Serialize(mapping, ApiSession.JsonOptions));
        if (mappingJson is not null)
            form.Add(new StringContent(mappingJson), "mapping");

        return form;
    }

    private static byte[] Csv(string text) => Encoding.UTF8.GetBytes(text);

    private static async Task<ProductImportPreviewResponse> PreviewAsync(ApiSession session, MultipartFormDataContent form)
    {
        var response = await session.PostAsync(Preview, form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductImportPreviewResponse>(ApiSession.JsonOptions))!;
    }

    private static Task<PagedResponse<ProductListItemResponse>> ProductsAsync(ApiSession session) =>
        session.GetJsonAsync<PagedResponse<ProductListItemResponse>>("/api/products?isActive=true");

    [Fact]
    public async Task Template_PreviewSavesNothing_AndConfirmingCreatesProductsBalancesAndMovements()
    {
        var session = await AdministratorAsync();

        var templateResponse = await session.GetAsync("/api/imports/products/template");
        Assert.Equal(HttpStatusCode.OK, templateResponse.StatusCode);
        Assert.Equal("text/csv", templateResponse.Content.Headers.ContentType!.MediaType);
        var template = await templateResponse.Content.ReadAsByteArrayAsync();

        var preview = await PreviewAsync(session, Form(template));
        Assert.Empty(preview.MissingFields);
        Assert.Equal(("UTF-8", ";"), (preview.Encoding, preview.Delimiter));
        Assert.Equal((5, 5, 0, 2, 14), (preview.Summary!.LineCount, preview.Summary.ValidLineCount, preview.Summary.ErrorLineCount, preview.Summary.ProductCount, preview.Summary.PieceCount));
        Assert.Equal(["Blusas", "Calças"], preview.Summary.NewCategories);
        Assert.Empty((await ProductsAsync(session)).Items);
        Assert.Empty(await session.GetJsonAsync<List<CategoryResponse>>("/api/categories"));

        var confirm = await session.PostAsync(Confirm, Form(template, mapping: preview.Mapping));
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var result = (await confirm.Content.ReadFromJsonAsync<ProductImportResultResponse>(ApiSession.JsonOptions))!;
        Assert.Equal((2, 5, 14), (result.ProductCount, result.VariantCount, result.PieceCount));

        var products = await ProductsAsync(session);
        Assert.Equal(["BL001", "CL010"], products.Items.Select(p => p.ModelCode).Order());
        var blouse = await session.GetJsonAsync<ProductResponse>($"/api/products/{products.Items.Single(p => p.ModelCode == "BL001").Id}");
        Assert.Equal(("Blusa Manga Curta", 89.90m), (blouse.Name, blouse.Price));
        Assert.Equal(["Azul P BL001-AZUL-P 2", "Preta P BL001-PRE-P 3", "Preta M BL001-PRE-M 4"],
            blouse.Variants.Select(v => $"{v.Color} {v.Size} {v.Sku} {v.StockQuantity}"));
        Assert.Equal(["Blusas", "Calças"], (await session.GetJsonAsync<List<CategoryResponse>>("/api/categories")).Select(c => c.Name));

        var movements = await StockApi.MovementsAsync(session, $"?type={StockMovementType.Import}");
        Assert.Equal(4, movements.TotalCount);
        Assert.All(movements.Items, m => Assert.Equal(("planilha.csv", "Administradora"), (m.ImportFileName, m.CreatedByName)));
    }

    [Fact]
    public async Task FileWithErrors_ShowsThemPerLine_AndCannotBeConfirmed()
    {
        var session = await AdministratorAsync();
        var file = Csv("""
            Código do modelo;Nome;Categoria;Cor;Tamanho;SKU;Preço;Quantidade inicial
            BL001;Blusa;Blusas;Preta;P;BL-1;89,90;3
            BL002;Blusa Lisa;Blusas;Azul;P;BL-1;79,90;2
            """);

        var preview = await PreviewAsync(session, Form(file));
        Assert.Equal((2, 0), (preview.Summary!.ErrorLineCount, preview.Summary.ValidLineCount));
        Assert.All(preview.Lines, line => Assert.Equal("O SKU BL-1 aparece mais de uma vez na planilha (linhas 2, 3).", Assert.Single(line.Errors)));

        var confirm = await session.PostAsync(Confirm, Form(file, mapping: preview.Mapping));
        Assert.Equal(ImportErrors.HasErrors.Code, await CatalogApi.ReadErrorCodesAsync(confirm));
        Assert.Empty((await ProductsAsync(session)).Items);
        Assert.Empty(await session.GetJsonAsync<List<CategoryResponse>>("/api/categories"));
    }

    // The preview keeps nothing, so a product registered after it is still caught, and the whole file
    // is refused rather than imported in part.
    [Fact]
    public async Task AModelRegisteredAfterThePreview_IsCaughtWhenConfirming()
    {
        var session = await AdministratorAsync();
        var template = ProductImportTemplate.Content();
        var preview = await PreviewAsync(session, Form(template));

        var category = await CatalogApi.CreateCategoryAsync(session, "Outras");
        await CatalogApi.CreateProductWithCodeAsync(session, category.Id, "BL001", "Blusa", ("Preta", "G", null));

        var confirm = await session.PostAsync(Confirm, Form(template, mapping: preview.Mapping));

        Assert.Equal(ImportErrors.HasErrors.Code, await CatalogApi.ReadErrorCodesAsync(confirm));
        Assert.Equal(["BL001"], (await ProductsAsync(session)).Items.Select(p => p.ModelCode));
        Assert.Equal(["Outras"], (await session.GetJsonAsync<List<CategoryResponse>>("/api/categories")).Select(c => c.Name));
    }

    [Fact]
    public async Task HeadersThatDontMatch_AreAssociatedByTheUser()
    {
        var session = await AdministratorAsync();
        var file = Csv("Ref;Descrição curta;Grupo;Cor;Tam.;Valor\nVE01;Vestido Midi;Vestidos;Verde;M;199,90\n");

        var suggested = await PreviewAsync(session, Form(file));
        Assert.Equal(["Name", "Category"], suggested.MissingFields.Select(field => field.ToString()));
        Assert.Empty(suggested.Lines);

        var mapping = suggested.Mapping with { Name = 1, Category = 2 };
        var mapped = await PreviewAsync(session, Form(file, mapping: mapping));
        var line = Assert.Single(mapped.Lines);
        Assert.Equal(("VE01", "Vestido Midi", "Vestidos", 199.90m, 0, "VE01-VER-M"), (line.ModelCode, line.ProductName, line.CategoryName, line.Price!.Value, line.Quantity!.Value, line.Sku));

        Assert.Equal(HttpStatusCode.OK, (await session.PostAsync(Confirm, Form(file, mapping: mapping))).StatusCode);
        Assert.Equal(["VE01"], (await ProductsAsync(session)).Items.Select(p => p.ModelCode));
    }

    [Fact]
    public async Task Windows1252CommaFile_IsReadWithItsAccents()
    {
        var session = await AdministratorAsync();
        var file = Encoding.GetEncoding(1252).GetBytes("Modelo,Produto,Categoria,Cor,Tamanho,Preço,Estoque\r\nCA01,Calça Linho,Calças,Açafrão,40,\"189,90\",2\r\n");

        var preview = await PreviewAsync(session, Form(file));

        Assert.Equal(("Windows-1252", ","), (preview.Encoding, preview.Delimiter));
        var line = Assert.Single(preview.Lines);
        Assert.Empty(line.Errors);
        Assert.Equal(("Calça Linho", "Calças", "Açafrão", 189.90m), (line.ProductName, line.CategoryName, line.Color, line.Price!.Value));
    }

    [Fact]
    public async Task ProblemFiles_AreRefusedWithAReason()
    {
        var session = await AdministratorAsync();
        var valid = ProductImportTemplate.Content();

        async Task<string> RefusedAsync(string url, HttpContent form)
        {
            var response = await session.PostAsync(url, form);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            return await CatalogApi.ReadErrorCodesAsync(response);
        }

        Assert.Equal(ImportErrors.FileNameInvalid.Code, await RefusedAsync(Preview, Form(valid, "planilha.xlsx")));
        Assert.Equal(ImportErrors.Empty.Code, await RefusedAsync(Preview, Form([])));
        Assert.Equal(ImportErrors.FileMissing.Code, await RefusedAsync(Preview, new MultipartFormDataContent { { new StringContent("x"), "other" } }));
        Assert.Equal("Import.FileTooLarge", await RefusedAsync(Preview, Form(new byte[1024 * 1024 + 1])));
        Assert.Equal(ImportErrors.MappingInvalid.Code, await RefusedAsync(Preview, Form(valid, rawMapping: "{not json")));
        Assert.Equal(ImportErrors.MappingInvalid.Code, await RefusedAsync(Preview, Form(valid, mapping: new ImportMapping(0, 1, 2, 3, 4, 5, 6, 99))));
        Assert.Equal(ImportErrors.MappingIncomplete.Code, await RefusedAsync(Confirm, Form(valid)));
        Assert.Equal(ImportErrors.MappingIncomplete.Code, await RefusedAsync(Confirm, Form(valid, mapping: new ImportMapping(0, null, 2, 3, 4, 5, 6, 7))));

        Assert.Empty((await ProductsAsync(session)).Items);
    }

    [Fact]
    public async Task OnlyAdministratorsImport_WithASessionAndTheCsrfHeader()
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);
        var anonymous = await ApiSession.StartAsync(_client);
        var template = ProductImportTemplate.Content();
        var mapping = new ImportMapping(0, 1, 2, 3, 4, 5, 6, 7);

        Assert.Equal(HttpStatusCode.Forbidden, (await attendant.GetAsync("/api/imports/products/template")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await attendant.PostAsync(Preview, Form(template))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await attendant.PostAsync(Confirm, Form(template, mapping: mapping))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(Confirm, Form(template, mapping: mapping))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await administrator.PostAsync(Confirm, Form(template, mapping: mapping), withCsrfHeader: false)).StatusCode);

        Assert.Empty((await ProductsAsync(administrator)).Items);
    }

    // The same model codes, SKUs and category names in another store don't get in the way.
    [Fact]
    public async Task AnotherStoresCatalog_IsNotConsidered()
    {
        var storeB = await AdministratorAsync();
        var categoryB = await CatalogApi.CreateCategoryAsync(storeB, "Blusas");
        await CatalogApi.CreateProductWithCodeAsync(storeB, categoryB.Id, "BL001", "Blusa", ("Preta", "P", "BL001-PRE-P"));

        var storeA = await AdministratorAsync();
        var template = ProductImportTemplate.Content();
        var preview = await PreviewAsync(storeA, Form(template));

        Assert.Equal(0, preview.Summary!.ErrorLineCount);
        Assert.Equal(["Blusas", "Calças"], preview.Summary.NewCategories);
        Assert.Equal(HttpStatusCode.OK, (await storeA.PostAsync(Confirm, Form(template, mapping: preview.Mapping))).StatusCode);

        Assert.Equal(["BL001"], (await ProductsAsync(storeB)).Items.Select(p => p.ModelCode));
        Assert.Equal(["Blusas"], (await storeB.GetJsonAsync<List<CategoryResponse>>("/api/categories")).Select(c => c.Name));
    }
}
