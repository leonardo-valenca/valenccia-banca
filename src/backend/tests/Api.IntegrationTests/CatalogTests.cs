using System.Net;
using System.Net.Http.Json;
using Application.Categories.Responses;
using Application.Common;
using Application.Products.Responses;
using Domain.Catalog;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class CatalogTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Only administrators change the catalog. Each test gets a store of its own.
    private async Task<ApiSession> AdministratorSessionAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        return await ApiSession.LoginAsync(_client, store.AdministratorEmail);
    }

    [Fact]
    public async Task Categories_CanBeCreatedRenamedAndInactivated_WithUniqueNamesIgnoringCase()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session, "Camisetas");

        var duplicate = await session.PostAsync("/api/categories", new { name = " CAMISETAS " });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains(nameof(CategoryErrors.NameAlreadyInUse), await CatalogApi.ReadErrorCodesAsync(duplicate));

        Assert.Equal(HttpStatusCode.NoContent, (await session.PutAsync($"/api/categories/{category.Id}", new { name = "Camisetas e regatas" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync($"/api/categories/{category.Id}/deactivate")).StatusCode);

        var categories = await session.GetJsonAsync<List<CategoryResponse>>("/api/categories");
        var saved = Assert.Single(categories);
        Assert.Equal("Camisetas e regatas", saved.Name);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public async Task CreateProduct_WithTwoColorsByThreeSizes_SavesSixVariantsInGridOrder()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);

        var product = await CatalogApi.CreateProductAsync(session, category.Id, "Camiseta Básica",
            ("Preto", "G", "CAMBAS-PRE-G"), ("Preto", "P", "CAMBAS-PRE-P"), ("Preto", "M", "CAMBAS-PRE-M"),
            ("branco", "g", "cambas-bra-g"), ("branco", "p", "cambas-bra-p"), ("branco", "m", "cambas-bra-m"));

        var saved = await session.GetJsonAsync<ProductResponse>($"/api/products/{product.Id}");
        Assert.Equal(
            ["Branco P", "Branco M", "Branco G", "Preto P", "Preto M", "Preto G"],
            saved.Variants.Select(v => $"{v.Color} {v.Size}"));
        Assert.Contains(saved.Variants, v => v.Sku == "CAMBAS-BRA-M");
        Assert.Equal(79.90m, saved.Price);

        var values = await session.GetJsonAsync<VariantValuesResponse>("/api/products/variant-values");
        Assert.Equal(["Branco", "Preto"], values.Colors);
        Assert.Equal(["P", "M", "G"], values.Sizes);
    }

    [Fact]
    public async Task CreateProduct_ModelCode_IsNormalizedAndUniqueInTheStore_ButAnotherStoreMayUseIt()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);

        var product = await CatalogApi.CreateProductWithCodeAsync(session, category.Id, " bl001 ", "Blusa");
        Assert.Equal("BL001", product.ModelCode);

        var clash = await CatalogApi.PostProductWithCodeAsync(session, category.Id, "BL001", "Outra blusa");
        Assert.Equal(HttpStatusCode.BadRequest, clash.StatusCode);
        Assert.Equal("Product.ModelCodeAlreadyInUse", await CatalogApi.ReadErrorCodesAsync(clash));

        var invalid = await CatalogApi.PostProductWithCodeAsync(session, category.Id, "BL 002", "Blusa de linho");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(ProductErrors.ModelCodeInvalidFormat.Code, await CatalogApi.ReadErrorCodesAsync(invalid));

        var otherStore = await AdministratorSessionAsync();
        var otherCategory = await CatalogApi.CreateCategoryAsync(otherStore);
        await CatalogApi.CreateProductWithCodeAsync(otherStore, otherCategory.Id, "BL001", "Blusa");
    }

    [Fact]
    public async Task CreateProduct_VariantsWithoutSku_GetOneFromTheModelCode_WithACounterWhenTaken()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);
        await CatalogApi.CreateProductAsync(session, category.Id, "Regata", ("Azul", "M", "BL001-AZU-M"));

        var product = await CatalogApi.CreateProductWithCodeAsync(session, category.Id, "BL001", "Blusa",
            ("Verde", "M", null), ("Vermelho", "M", ""), ("Azul", "M", null), ("Preto", "M", "blusa-preta-m"));

        Assert.Equal(
            ["Azul BL001-AZU-M-2", "Preto BLUSA-PRETA-M", "Verde BL001-VER-M", "Vermelho BL001-VER-M-2"],
            product.Variants.Select(v => $"{v.Color} {v.Sku}"));

        var addResponse = await session.PostAsync($"/api/products/{product.Id}/variants", new
        {
            variants = new[] { new { color = "Verde", size = "G" }, new { color = "Vinho", size = "M" } }
        });
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var withMoreVariants = (await addResponse.Content.ReadFromJsonAsync<ProductResponse>(ApiSession.JsonOptions))!;
        Assert.Equal("BL001-VER-G", withMoreVariants.Variants.Single(v => v.Color == "Verde" && v.Size == "G").Sku);
        Assert.Equal("BL001-VIN-M", withMoreVariants.Variants.Single(v => v.Color == "Vinho").Sku);
    }

    [Fact]
    public async Task CreateProduct_SkuAlreadyUsedInTheStore_IsRejectedButAnotherStoreMayUseIt()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);
        await CatalogApi.CreateProductAsync(session, category.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M"));

        var clash = await CatalogApi.PostProductAsync(session, category.Id, "Regata", ("Branco", "P", "cam-pre-m"));

        Assert.Equal(HttpStatusCode.BadRequest, clash.StatusCode);
        Assert.Contains("Product.SkuAlreadyInUse", await CatalogApi.ReadErrorCodesAsync(clash));

        var otherStore = await AdministratorSessionAsync();
        var otherCategory = await CatalogApi.CreateCategoryAsync(otherStore);
        await CatalogApi.CreateProductAsync(otherStore, otherCategory.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M"));
    }

    [Fact]
    public async Task CreateProduct_InAnInactiveCategory_IsRejected()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);
        await session.PostAsync($"/api/categories/{category.Id}/deactivate");

        var response = await CatalogApi.PostProductAsync(session, category.Id, "Camiseta");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(nameof(CategoryErrors.Inactive), await CatalogApi.ReadErrorCodesAsync(response));
    }

    [Fact]
    public async Task SearchProducts_FiltersByNameModelCodeSkuCategoryAndStatus_AndPages()
    {
        var session = await AdministratorSessionAsync();
        var shirts = await CatalogApi.CreateCategoryAsync(session, "Camisetas");
        var dresses = await CatalogApi.CreateCategoryAsync(session, "Vestidos");
        var basic = await CatalogApi.CreateProductWithCodeAsync(session, shirts.Id, "CT100", "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M"));
        var striped = await CatalogApi.CreateProductWithCodeAsync(session, shirts.Id, "CT200", "Camiseta Listrada", ("Azul", "M", "CAMLIS-AZU-M"));
        var dress = await CatalogApi.CreateProductWithCodeAsync(session, dresses.Id, "VT300", "Vestido Midi", ("Verde", "P", "VESMID-VER-P"));
        await session.PostAsync($"/api/products/{dress.Id}/deactivate");

        async Task<PagedResponse<ProductListItemResponse>> Search(string query) =>
            await session.GetJsonAsync<PagedResponse<ProductListItemResponse>>($"/api/products?{query}");

        Assert.Equal(2, (await Search("search=camiseta")).TotalCount);
        Assert.Equal(basic.Id, Assert.Single((await Search("search=bas-pre")).Items).Id);
        Assert.Equal(striped.Id, Assert.Single((await Search("search=ct200")).Items).Id);
        Assert.Equal(dress.Id, Assert.Single((await Search($"categoryId={dresses.Id}")).Items).Id);
        Assert.Equal(dress.Id, Assert.Single((await Search("isActive=false")).Items).Id);

        var firstPage = await Search("isActive=true&page=1&pageSize=1");
        Assert.Equal(2, firstPage.TotalCount);
        var first = Assert.Single(firstPage.Items);
        Assert.Equal(("CT100", "Camiseta Básica", "Camisetas"), (first.ModelCode, first.Name, first.CategoryName));
        Assert.Equal("Camiseta Listrada", Assert.Single((await Search("isActive=true&page=2&pageSize=1")).Items).Name);
    }

    [Fact]
    public async Task Variants_CanBeAddedInactivatedAndDeleted_AndADeletedSkuCanBeReused()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);
        var product = await CatalogApi.CreateProductAsync(session, category.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M"));

        var addResponse = await session.PostAsync($"/api/products/{product.Id}/variants", new
        {
            variants = new[] { new { color = "Preto", size = "G", sku = "CAM-PRE-G" } }
        });
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var withNewVariant = (await addResponse.Content.ReadFromJsonAsync<ProductResponse>(ApiSession.JsonOptions))!;
        var large = Assert.Single(withNewVariant.Variants, v => v.Size == "G");

        var duplicate = await session.PostAsync($"/api/products/{product.Id}/variants", new
        {
            variants = new[] { new { color = "preto", size = "g", sku = "OUTRO-SKU" } }
        });
        Assert.Contains("Product.VariantDuplicated", await CatalogApi.ReadErrorCodesAsync(duplicate));

        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync($"/api/products/{product.Id}/variants/{large.Id}/deactivate")).StatusCode);
        var afterDeactivation = await session.GetJsonAsync<ProductResponse>($"/api/products/{product.Id}");
        Assert.False(Assert.Single(afterDeactivation.Variants, v => v.Id == large.Id).IsActive);

        Assert.Equal(HttpStatusCode.NoContent, (await session.DeleteAsync($"/api/products/{product.Id}/variants/{large.Id}")).StatusCode);
        await CatalogApi.CreateProductAsync(session, category.Id, "Regata", ("Preto", "G", "CAM-PRE-G"));
    }

    [Fact]
    public async Task UpdateProduct_ChangesItsFieldsButNotTheModelCode_AndDeleteProduct_RemovesItWithItsVariants()
    {
        var session = await AdministratorSessionAsync();
        var category = await CatalogApi.CreateCategoryAsync(session);
        var product = await CatalogApi.CreateProductWithCodeAsync(session, category.Id, "CAM001", "Camiseta", ("Preto", "M", "CAM-PRE-M"));

        var update = await session.PutAsync($"/api/products/{product.Id}", new
        {
            categoryId = category.Id,
            modelCode = "OUTRO",
            name = "Camiseta Gola V",
            description = "Algodão",
            price = 89.90m
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var updated = await session.GetJsonAsync<ProductResponse>($"/api/products/{product.Id}");
        Assert.Equal(("CAM001", "Camiseta Gola V", "Algodão", 89.90m), (updated.ModelCode, updated.Name, updated.Description, updated.Price));

        Assert.Equal(HttpStatusCode.NoContent, (await session.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await session.GetAsync($"/api/products/{product.Id}")).StatusCode);
        await CatalogApi.CreateProductWithCodeAsync(session, category.Id, "CAM001", "Outra", ("Preto", "M", "CAM-PRE-M"));
    }

    [Fact]
    public async Task Attendant_ConsultsTheCatalogButCannotChangeIt()
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var category = await CatalogApi.CreateCategoryAsync(administrator);
        var product = await CatalogApi.CreateProductAsync(administrator, category.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M"));
        var variant = product.Variants[0];

        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);

        Assert.Single(await attendant.GetJsonAsync<List<CategoryResponse>>("/api/categories"));
        Assert.Single((await attendant.GetJsonAsync<PagedResponse<ProductListItemResponse>>("/api/products")).Items);
        Assert.Equal("Camiseta", (await attendant.GetJsonAsync<ProductResponse>($"/api/products/{product.Id}")).Name);
        Assert.Equal(["Preto"], (await attendant.GetJsonAsync<VariantValuesResponse>("/api/products/variant-values")).Colors);

        var productUrl = $"/api/products/{product.Id}";
        HttpResponseMessage[] refused =
        [
            await attendant.PostAsync("/api/categories", new { name = "Vestidos" }),
            await attendant.PutAsync($"/api/categories/{category.Id}", new { name = "Outro nome" }),
            await attendant.PostAsync($"/api/categories/{category.Id}/deactivate"),
            await CatalogApi.PostProductAsync(attendant, category.Id, "Regata", ("Branco", "P", "REG-BRA-P")),
            await attendant.PutAsync(productUrl, new { categoryId = category.Id, name = "Outro nome", price = 1m }),
            await attendant.PostAsync($"{productUrl}/deactivate"),
            await attendant.PostAsync($"{productUrl}/variants", new { variants = new[] { new { color = "Azul", size = "M" } } }),
            await attendant.PostAsync($"{productUrl}/variants/{variant.Id}/deactivate"),
            await attendant.DeleteAsync($"{productUrl}/variants/{variant.Id}"),
            await attendant.DeleteAsync(productUrl)
        ];
        Assert.All(refused, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));

        var unchanged = await administrator.GetJsonAsync<ProductResponse>(productUrl);
        Assert.Equal(("Camiseta", true), (unchanged.Name, unchanged.IsActive));
        Assert.True(Assert.Single(unchanged.Variants).IsActive);
        var categoryAfter = Assert.Single(await administrator.GetJsonAsync<List<CategoryResponse>>("/api/categories"));
        Assert.Equal(("Camisetas", true), (categoryAfter.Name, categoryAfter.IsActive));
    }

    [Fact]
    public async Task Catalog_WithoutSession_ReturnsUnauthorized_AndChangesNeedTheCsrfHeader()
    {
        var anonymous = await ApiSession.StartAsync(_client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/api/categories", new { name = "Camisetas" })).StatusCode);

        var session = await AdministratorSessionAsync();
        var response = await session.PostAsync("/api/categories", new { name = "Camisetas" }, withCsrfHeader: false);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(await session.GetJsonAsync<List<CategoryResponse>>("/api/categories"));
    }
}
