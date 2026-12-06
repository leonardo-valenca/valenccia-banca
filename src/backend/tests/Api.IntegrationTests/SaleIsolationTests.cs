using System.Data.Common;
using System.Net;
using Domain.Sales;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

// Two stores in the same database, with a user of store A trying to reach the sales of store B.
public sealed class SaleIsolationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string Sku = "CAM-PRE-M";

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(ApiSession Session, TestStore Store, Guid ProductId, Guid VariantId)> StoreWithStockAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var category = await CatalogApi.CreateCategoryAsync(session);
        var product = await StockApi.CreateProductAsync(session, category.Id, "Camiseta", ("Preto", "M", Sku, 5));
        return (session, store, product.Id, product.Variants[0].Id);
    }

    [Fact]
    public async Task SaleOfAnotherStore_IsNotListedAndCannotBeReadOrCancelled()
    {
        var (sessionA, _, _, _) = await StoreWithStockAsync();
        var (sessionB, _, productB, variantB) = await StoreWithStockAsync();
        var saleB = await SaleApi.RegisterAsync(sessionB, (variantB, 2));

        Assert.Equal(0, (await SaleApi.SearchAsync(sessionA)).TotalCount);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.GetAsync($"/api/sales/{saleB.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaleApi.CancelAsync(sessionA, saleB.Id, "Invasão")).StatusCode);

        Assert.False(Assert.Single((await SaleApi.SearchAsync(sessionB)).Items).IsCancelled);
        Assert.Equal(3, await StockApi.BalanceAsync(sessionB, productB, Sku));
    }

    [Fact]
    public async Task VariantOrCustomerOfAnotherStore_CannotBeSold()
    {
        var (sessionA, _, productA, variantA) = await StoreWithStockAsync();
        var (sessionB, _, productB, variantB) = await StoreWithStockAsync();
        var customerB = await SaleApi.CreateCustomerAsync(sessionB);

        var withVariantB = await SaleApi.PostSaleAsync(sessionA, null, PaymentMethod.Cash, (variantB, 1));
        Assert.Equal(SaleErrors.ItemNotFound.Code, await CatalogApi.ReadErrorCodesAsync(withVariantB));

        var withCustomerB = await SaleApi.PostSaleAsync(sessionA, customerB.Id, PaymentMethod.Cash, (variantA, 1));
        Assert.Equal(SaleErrors.CustomerNotFound.Code, await CatalogApi.ReadErrorCodesAsync(withCustomerB));

        Assert.Equal(5, await StockApi.BalanceAsync(sessionA, productA, Sku));
        Assert.Equal(5, await StockApi.BalanceAsync(sessionB, productB, Sku));
        Assert.Equal(0, (await SaleApi.SearchAsync(sessionA)).TotalCount);
        Assert.Equal(0, (await SaleApi.SearchAsync(sessionB)).TotalCount);
    }

    // Goes around the application with plain SQL: the composite foreign keys alone refuse an item
    // that links a sale of one store to a variant of another.
    [Fact]
    public async Task SaleItemLinkingTwoStores_IsRefusedByTheDatabase()
    {
        var (sessionA, storeA, _, variantA) = await StoreWithStockAsync();
        var (_, storeB, _, variantB) = await StoreWithStockAsync();
        var saleA = await SaleApi.RegisterAsync(sessionA, (variantA, 1));

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Task<int> InsertItemAsync(Guid storeId, Guid saleId, Guid variantId) =>
            dbContext.Database.ExecuteSqlAsync($"""
                INSERT INTO SaleItems (Id, StoreId, SaleId, VariantId, Quantity, UnitPrice)
                VALUES ({Guid.NewGuid()}, {storeId}, {saleId}, {variantId}, 1, 10)
                """);

        await Assert.ThrowsAnyAsync<DbException>(() => InsertItemAsync(storeA.StoreId, saleA.Id, variantB));
        await Assert.ThrowsAnyAsync<DbException>(() => InsertItemAsync(storeB.StoreId, saleA.Id, variantB));
    }
}
