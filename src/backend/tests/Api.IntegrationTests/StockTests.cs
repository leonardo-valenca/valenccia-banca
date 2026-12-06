using System.Net;
using Application.Common;
using Application.Stock.Responses;
using Domain.Catalog;
using Domain.Stock;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class StockTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string AdministratorName = "Administradora";

    private readonly HttpClient _client = factory.CreateClient();

    // Only administrators record movements. Each test gets a store of its own.
    private async Task<(ApiSession Session, Guid CategoryId)> AdministratorSessionAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var category = await CatalogApi.CreateCategoryAsync(session);
        return (session, category.Id);
    }

    [Fact]
    public async Task ProductCreatedWithInitialStock_ShowsTheBalancesAndOneEntryPerVariantWithStock()
    {
        var (session, categoryId) = await AdministratorSessionAsync();

        await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica",
            ("Preto", "M", "CAMBAS-PRE-M", 3), ("Preto", "P", "CAMBAS-PRE-P", 5), ("Branco", "P", "CAMBAS-BRA-P", 0));

        var stock = await session.GetJsonAsync<PagedResponse<StockProductResponse>>("/api/stock");
        var product = Assert.Single(stock.Items);
        Assert.Equal(
            ["Branco P 0", "Preto P 5", "Preto M 3"],
            product.Variants.Select(v => $"{v.Color} {v.Size} {v.StockQuantity}"));

        var history = await StockApi.MovementsAsync(session);
        Assert.Equal(2, history.TotalCount);
        Assert.All(history.Items, movement =>
        {
            Assert.Equal(StockMovementType.Entry, movement.Type);
            Assert.Equal(movement.Quantity, movement.BalanceAfter);
            Assert.Equal(AdministratorName, movement.CreatedByName);
        });
    }

    [Fact]
    public async Task EntryAndAdjustment_ChangeOnlyThatVariant_AndTheHistoryKeepsAuthorAndReason()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica",
            ("Preto", "P", "CAMBAS-PRE-P", 2), ("Preto", "M", "CAMBAS-PRE-M", 2));
        var small = product.Variants.Single(v => v.Size == "P");

        var entry = await StockApi.ReadChangeAsync(await StockApi.PostEntryAsync(session, small.Id, 4));
        Assert.Equal(6, entry.StockQuantity);

        var adjustment = await StockApi.ReadChangeAsync(await StockApi.PostAdjustmentAsync(session, small.Id, -1, " Peça com defeito "));
        Assert.Equal(5, adjustment.StockQuantity);

        Assert.Equal(5, await StockApi.BalanceAsync(session, product.Id, "CAMBAS-PRE-P"));
        Assert.Equal(2, await StockApi.BalanceAsync(session, product.Id, "CAMBAS-PRE-M"));

        var history = await StockApi.MovementsAsync(session, $"?variantId={small.Id}");
        Assert.Equal(
            ["Adjustment -1 5 Peça com defeito", "Entry 4 6 ", "Entry 2 2 "],
            history.Items.Select(m => $"{m.Type} {m.Quantity} {m.BalanceAfter} {m.Reason}"));
        Assert.All(history.Items, movement => Assert.Equal(AdministratorName, movement.CreatedByName));
    }

    [Fact]
    public async Task InvalidMovements_AreRefusedAndChangeNothing()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 2));
        var variant = product.Variants[0];

        var withoutReason = await StockApi.PostAdjustmentAsync(session, variant.Id, -1, "  ");
        Assert.Equal(HttpStatusCode.BadRequest, withoutReason.StatusCode);
        Assert.Equal("Stock.ReasonEmpty", await CatalogApi.ReadErrorCodesAsync(withoutReason));

        var belowZero = await StockApi.PostAdjustmentAsync(session, variant.Id, -3, "Contagem");
        Assert.Equal(HttpStatusCode.BadRequest, belowZero.StatusCode);
        Assert.Equal("Stock.NotEnoughStock", await CatalogApi.ReadErrorCodesAsync(belowZero));

        var emptyEntry = await StockApi.PostEntryAsync(session, variant.Id, 0);
        Assert.Equal(HttpStatusCode.BadRequest, emptyEntry.StatusCode);
        Assert.Equal("Stock.EntryQuantityInvalid", await CatalogApi.ReadErrorCodesAsync(emptyEntry));

        Assert.Equal(HttpStatusCode.NotFound, (await StockApi.PostEntryAsync(session, Guid.NewGuid(), 1)).StatusCode);

        Assert.Equal(2, await StockApi.BalanceAsync(session, product.Id, "CAMBAS-PRE-M"));
        Assert.Equal(1, (await StockApi.MovementsAsync(session)).TotalCount);
    }

    // Each request locks the variant before reading its balance, so they run one after the other
    // and only as many succeed as there are pieces.
    [Fact]
    public async Task SimultaneousAdjustments_NeverTakeTheBalanceBelowZero()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 3));
        var variant = product.Variants[0];

        var attempts = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => StockApi.PostAdjustmentAsync(session, variant.Id, -1, "Venda sem sistema")));

        Assert.Equal(3, attempts.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(5, attempts.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(0, await StockApi.BalanceAsync(session, product.Id, "CAMBAS-PRE-M"));

        var history = await StockApi.MovementsAsync(session, $"?variantId={variant.Id}&type=Adjustment");
        Assert.Equal([0, 1, 2], history.Items.Select(m => m.BalanceAfter).Order());
    }

    [Fact]
    public async Task InactiveVariantOrProduct_RefusesEntriesButAcceptsAdjustments()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica",
            ("Preto", "P", "CAMBAS-PRE-P", 2), ("Preto", "M", "CAMBAS-PRE-M", 2));
        var small = product.Variants.Single(v => v.Size == "P");
        var medium = product.Variants.Single(v => v.Size == "M");

        await session.PostAsync($"/api/products/{product.Id}/variants/{small.Id}/deactivate");

        var entry = await StockApi.PostEntryAsync(session, small.Id, 1);
        Assert.Equal(HttpStatusCode.BadRequest, entry.StatusCode);
        Assert.Equal("Stock.EntryForInactiveItem", await CatalogApi.ReadErrorCodesAsync(entry));
        Assert.Equal(0, (await StockApi.ReadChangeAsync(await StockApi.PostAdjustmentAsync(session, small.Id, -2, "Peças descartadas"))).StockQuantity);

        await session.PostAsync($"/api/products/{product.Id}/deactivate");

        Assert.Equal(HttpStatusCode.BadRequest, (await StockApi.PostEntryAsync(session, medium.Id, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await StockApi.PostAdjustmentAsync(session, medium.Id, -1, "Peça descartada")).StatusCode);
    }

    [Fact]
    public async Task ProductOrVariantWithHistory_CanOnlyBeInactivated()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica",
            ("Preto", "P", "CAMBAS-PRE-P", 1), ("Preto", "M", "CAMBAS-PRE-M", 0));
        var withHistory = product.Variants.Single(v => v.Size == "P");
        var withoutHistory = product.Variants.Single(v => v.Size == "M");

        var deleteVariant = await session.DeleteAsync($"/api/products/{product.Id}/variants/{withHistory.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, deleteVariant.StatusCode);
        Assert.Equal(ProductErrors.VariantHasHistory.Code, await CatalogApi.ReadErrorCodesAsync(deleteVariant));

        var deleteProduct = await session.DeleteAsync($"/api/products/{product.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, deleteProduct.StatusCode);
        Assert.Equal(ProductErrors.HasHistory.Code, await CatalogApi.ReadErrorCodesAsync(deleteProduct));

        // Taking the balance back to zero doesn't erase the history.
        await StockApi.PostAdjustmentAsync(session, withHistory.Id, -1, "Cadastro feito por engano");
        Assert.Equal(HttpStatusCode.BadRequest, (await session.DeleteAsync($"/api/products/{product.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await session.DeleteAsync($"/api/products/{product.Id}/variants/{withoutHistory.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync($"/api/products/{product.Id}/deactivate")).StatusCode);
    }

    [Fact]
    public async Task StockList_MatchesNameOrSku_AndFiltersByStatus()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var jeans = await StockApi.CreateProductAsync(session, categoryId, "Calça Jeans",
            ("Azul", "38", "CALJEA-AZU-38", 1), ("Azul", "40", "CALJEA-AZU-40", 1));
        await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 1));
        var size40 = jeans.Variants.Single(v => v.Size == "40");
        await session.PostAsync($"/api/products/{jeans.Id}/variants/{size40.Id}/deactivate");

        async Task<string[]> ListAsync(string query)
        {
            var page = await session.GetJsonAsync<PagedResponse<StockProductResponse>>($"/api/stock{query}");
            return page.Items.SelectMany(p => p.Variants.Select(v => $"{p.Name} {v.Size}")).ToArray();
        }

        Assert.Equal(["Calça Jeans 38"], await ListAsync("?search=CALJEA-AZU-38"));
        Assert.Equal(["Calça Jeans 38", "Calça Jeans 40"], await ListAsync("?search=Cal%C3%A7a"));
        Assert.Equal(["Calça Jeans 38"], await ListAsync("?search=Cal%C3%A7a&isActive=true"));
        Assert.Equal(["Calça Jeans 40"], await ListAsync("?isActive=false"));
        Assert.Equal(["Calça Jeans 38", "Camiseta Básica M"], await ListAsync("?isActive=true"));
    }

    [Fact]
    public async Task Movements_FilterByTypeAndPeriod()
    {
        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 2));
        await StockApi.PostAdjustmentAsync(session, product.Variants[0].Id, 1, "Peça encontrada na contagem");

        static string At(DateTimeOffset instant) => Uri.EscapeDataString(instant.ToString("O"));
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(1, (await StockApi.MovementsAsync(session, "?type=Adjustment")).TotalCount);
        Assert.Equal(1, (await StockApi.MovementsAsync(session, "?type=Entry")).TotalCount);
        Assert.Equal(2, (await StockApi.MovementsAsync(session, $"?from={At(now.AddDays(-1))}&to={At(now.AddDays(1))}")).TotalCount);
        Assert.Equal(0, (await StockApi.MovementsAsync(session, $"?from={At(now.AddDays(1))}")).TotalCount);
        Assert.Equal(0, (await StockApi.MovementsAsync(session, $"?to={At(now.AddDays(-1))}")).TotalCount);
        Assert.Equal(1, (await StockApi.MovementsAsync(session, "?search=CAMBAS&type=Adjustment")).TotalCount);

        var reversed = await session.GetAsync($"/api/stock/movements?from={At(now)}&to={At(now.AddDays(-1))}");
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
    }

    [Fact]
    public async Task Attendant_ConsultsBalancesAndMovementsButCannotRecordEntriesOrAdjustments()
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var category = await CatalogApi.CreateCategoryAsync(administrator);
        var product = await StockApi.CreateProductAsync(administrator, category.Id, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 3));
        var variant = product.Variants[0];

        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);

        var stock = await attendant.GetJsonAsync<PagedResponse<StockProductResponse>>("/api/stock");
        Assert.Equal(3, Assert.Single(Assert.Single(stock.Items).Variants).StockQuantity);
        Assert.Equal(1, (await StockApi.MovementsAsync(attendant)).TotalCount);

        Assert.Equal(HttpStatusCode.Forbidden, (await StockApi.PostEntryAsync(attendant, variant.Id, 5)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await StockApi.PostAdjustmentAsync(attendant, variant.Id, -1, "Peça com defeito")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await StockApi.PostAdjustmentAsync(attendant, variant.Id, 2, "Contagem")).StatusCode);

        Assert.Equal(3, await StockApi.BalanceAsync(administrator, product.Id, "CAMBAS-PRE-M"));
        Assert.Equal(1, (await StockApi.MovementsAsync(administrator)).TotalCount);
    }

    [Fact]
    public async Task StockRoutes_RequireASessionAndTheCsrfHeader()
    {
        var anonymous = await ApiSession.StartAsync(_client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/stock")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/stock/movements")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await StockApi.PostAdjustmentAsync(anonymous, Guid.NewGuid(), -1, "Contagem")).StatusCode);

        var (session, categoryId) = await AdministratorSessionAsync();
        var product = await StockApi.CreateProductAsync(session, categoryId, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 0));
        var variantId = product.Variants[0].Id;

        var withoutHeader = await session.PostAsync($"/api/stock/variants/{variantId}/entries", new { quantity = 1 }, withCsrfHeader: false);
        Assert.Equal(HttpStatusCode.Forbidden, withoutHeader.StatusCode);
        Assert.Equal(0, await StockApi.BalanceAsync(session, product.Id, "CAMBAS-PRE-M"));
    }
}
