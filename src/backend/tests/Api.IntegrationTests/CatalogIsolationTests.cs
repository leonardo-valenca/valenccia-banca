using System.Net;
using Application.Categories.Responses;
using Application.Common;
using Application.Products.Responses;
using Domain.Catalog;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

// Two stores in the same database, with a user of store A trying to reach the catalog of store B.
public sealed class CatalogIsolationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(ApiSession Session, TestStore Store)> StoreSessionAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        return (await ApiSession.LoginAsync(_client, store.AdministratorEmail), store);
    }

    [Fact]
    public async Task ProductOfAnotherStore_IsNotListedAndEveryRouteAnswersNotFound()
    {
        var (sessionA, _) = await StoreSessionAsync();
        var (sessionB, _) = await StoreSessionAsync();
        var categoryB = await CatalogApi.CreateCategoryAsync(sessionB);
        var productB = await CatalogApi.CreateProductAsync(sessionB, categoryB.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M"));
        var variantB = productB.Variants[0];

        var listA = await sessionA.GetJsonAsync<PagedResponse<ProductListItemResponse>>("/api/products?search=Camiseta");
        Assert.Empty(listA.Items);

        var product = $"/api/products/{productB.Id}";
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.GetAsync(product)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PutAsync(product, new { categoryId = categoryB.Id, name = "Invadido", price = 1m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"{product}/deactivate")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"{product}/variants", new { variants = new[] { new { color = "Azul", size = "M", sku = "X-1" } } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"{product}/variants/{variantB.Id}/deactivate")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.DeleteAsync($"{product}/variants/{variantB.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.DeleteAsync(product)).StatusCode);

        var unchanged = await sessionB.GetJsonAsync<ProductResponse>(product);
        Assert.Equal("Camiseta", unchanged.Name);
        Assert.True(unchanged.IsActive);
        Assert.True(Assert.Single(unchanged.Variants).IsActive);
    }

    [Fact]
    public async Task CategoryOfAnotherStore_IsNotListedChangedOrUsable()
    {
        var (sessionA, _) = await StoreSessionAsync();
        var (sessionB, _) = await StoreSessionAsync();
        await CatalogApi.CreateCategoryAsync(sessionA, "Blusas");
        var categoryB = await CatalogApi.CreateCategoryAsync(sessionB, "Vestidos");

        var categoriesA = await sessionA.GetJsonAsync<List<CategoryResponse>>("/api/categories");
        Assert.Equal(["Blusas"], categoriesA.Select(c => c.Name));

        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PutAsync($"/api/categories/{categoryB.Id}", new { name = "Invadida" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"/api/categories/{categoryB.Id}/deactivate")).StatusCode);

        var productInCategoryB = await CatalogApi.PostProductAsync(sessionA, categoryB.Id, "Vestido");
        Assert.Equal(HttpStatusCode.BadRequest, productInCategoryB.StatusCode);
        Assert.Contains(nameof(CategoryErrors.NotFound), await CatalogApi.ReadErrorCodesAsync(productInCategoryB));

        var categoriesB = await sessionB.GetJsonAsync<List<CategoryResponse>>("/api/categories");
        Assert.Equal(("Vestidos", true), (categoriesB[0].Name, categoriesB[0].IsActive));
    }

    [Fact]
    public async Task VariantValues_ComeOnlyFromTheSessionStore()
    {
        var (sessionA, _) = await StoreSessionAsync();
        var (sessionB, _) = await StoreSessionAsync();
        var categoryB = await CatalogApi.CreateCategoryAsync(sessionB);
        await CatalogApi.CreateProductAsync(sessionB, categoryB.Id, "Camiseta", ("Vinho", "XG", "CAM-VIN-XG"));

        var values = await sessionA.GetJsonAsync<VariantValuesResponse>("/api/products/variant-values");

        Assert.Empty(values.Colors);
        Assert.Empty(values.Sizes);
    }

    // The routes above can't reach this check, since the query filter already hides other stores'
    // data. It is what stops a future bug from writing that data anyway.
    [Fact]
    public async Task SavingDataOfAnotherStore_IsRefusedByTheDatabaseContext()
    {
        var storeA = await factory.ProvisionStoreAsync();
        var storeB = await factory.ProvisionStoreAsync();

        using var scope = factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<AppDbContext>>();
        await using var contextOfStoreA = new AppDbContext(options, new FixedStore(storeA.StoreId));

        contextOfStoreA.Categories.Add(Category.Create(storeB.StoreId, "Intrusa").Value);

        await Assert.ThrowsAsync<InvalidOperationException>(() => contextOfStoreA.SaveChangesAsync());
    }

    private sealed class FixedStore(Guid storeId) : ICurrentStore
    {
        public Guid? StoreId => storeId;
    }
}
