using System.Data.Common;
using System.Net;
using Application.Common;
using Application.Stock.Responses;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

// Two stores in the same database, with a user of store A trying to reach the stock of store B.
public sealed class StockIsolationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(ApiSession Session, TestStore Store)> StoreSessionAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        return (await ApiSession.LoginAsync(_client, store.AdministratorEmail), store);
    }

    [Fact]
    public async Task StockOfAnotherStore_IsNotListedAndCannotBeChanged()
    {
        var (sessionA, _) = await StoreSessionAsync();
        var (sessionB, _) = await StoreSessionAsync();
        var categoryB = await CatalogApi.CreateCategoryAsync(sessionB);
        var productB = await StockApi.CreateProductAsync(sessionB, categoryB.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M", 5));
        var variantB = productB.Variants[0];

        var stockA = await sessionA.GetJsonAsync<PagedResponse<StockProductResponse>>("/api/stock?search=CAM");
        Assert.Empty(stockA.Items);
        Assert.Equal(0, (await StockApi.MovementsAsync(sessionA)).TotalCount);
        Assert.Equal(0, (await StockApi.MovementsAsync(sessionA, $"?variantId={variantB.Id}")).TotalCount);

        Assert.Equal(HttpStatusCode.NotFound, (await StockApi.PostEntryAsync(sessionA, variantB.Id, 10)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await StockApi.PostAdjustmentAsync(sessionA, variantB.Id, -5, "Invasão")).StatusCode);

        Assert.Equal(5, await StockApi.BalanceAsync(sessionB, productB.Id, "CAM-PRE-M"));
        Assert.Equal(1, (await StockApi.MovementsAsync(sessionB)).TotalCount);
    }

    // Goes around the application with plain SQL: the composite foreign keys alone refuse a
    // movement that links a store to another store's variant or user.
    [Fact]
    public async Task MovementLinkingTwoStores_IsRefusedByTheDatabase()
    {
        var (_, storeA) = await StoreSessionAsync();
        var (sessionB, storeB) = await StoreSessionAsync();
        var categoryB = await CatalogApi.CreateCategoryAsync(sessionB);
        var variantB = (await StockApi.CreateProductAsync(sessionB, categoryB.Id, "Camiseta", ("Preto", "M", "CAM-PRE-M", 0))).Variants[0];

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Task<int> InsertMovementAsync(Guid storeId, Guid variantId, Guid userId) =>
            dbContext.Database.ExecuteSqlAsync($"""
                INSERT INTO StockMovements (Id, StoreId, VariantId, Type, Quantity, BalanceAfter, Reason, CreatedByUserId, CreatedAtUtc)
                VALUES ({Guid.NewGuid()}, {storeId}, {variantId}, 'Entry', 1, 1, NULL, {userId}, {DateTime.UtcNow})
                """);

        await Assert.ThrowsAnyAsync<DbException>(() => InsertMovementAsync(storeA.StoreId, variantB.Id, storeA.AdministratorId));
        await Assert.ThrowsAnyAsync<DbException>(() => InsertMovementAsync(storeB.StoreId, variantB.Id, storeA.AdministratorId));

        Assert.Equal(1, await InsertMovementAsync(storeB.StoreId, variantB.Id, storeB.AdministratorId));
    }
}
