using System.Net;
using Application.Common;
using Application.Overview.Responses;
using Application.Stock.Responses;

namespace Api.IntegrationTests;

public sealed class OverviewTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Sellable: the black shirts M with 10 and G with 1, the white shirt M with 0 and the pants with 3.
    // The white shirt G is an inactive variant and the dress an inactive product, so neither counts.
    private async Task<(ApiSession Session, Dictionary<string, Guid> Variants)> StoreWithCatalogAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var category = await CatalogApi.CreateCategoryAsync(session);

        var shirt = await StockApi.CreateProductAsync(session, category.Id, "Camiseta",
            ("Preto", "M", "CAM-PRE-M", 10), ("Preto", "G", "CAM-PRE-G", 1), ("Branco", "M", "CAM-BRA-M", 0), ("Branco", "G", "CAM-BRA-G", 0));
        var pants = await StockApi.CreateProductAsync(session, category.Id, "Calça", ("Azul", "40", "CAL-AZU-40", 3));
        var dress = await StockApi.CreateProductAsync(session, category.Id, "Vestido", ("Verde", "M", "VES-VER-M", 0));

        var inactiveVariant = shirt.Variants.Single(v => v.Sku == "CAM-BRA-G");
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync($"/api/products/{shirt.Id}/variants/{inactiveVariant.Id}/deactivate")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync($"/api/products/{dress.Id}/deactivate")).StatusCode);

        var variants = new[] { shirt, pants, dress }
            .SelectMany(product => product.Variants)
            .ToDictionary(variant => variant.Sku, variant => variant.Id);

        return (session, variants);
    }

    // Two sales of 4 pieces in all, and a cancelled one that must not count.
    private static async Task<DateTimeOffset> RegisterSalesAsync(ApiSession session, Dictionary<string, Guid> variants)
    {
        var first = await SaleApi.RegisterAsync(session, (variants["CAM-PRE-M"], 2), (variants["CAL-AZU-40"], 1));
        await SaleApi.RegisterAsync(session, (variants["CAM-PRE-M"], 1));
        var cancelled = await SaleApi.RegisterAsync(session, (variants["CAL-AZU-40"], 2));
        Assert.Equal(HttpStatusCode.OK, (await SaleApi.CancelAsync(session, cancelled.Id, "Lançada por engano")).StatusCode);

        return new DateTimeOffset(DateTime.SpecifyKind(first.CreatedAtUtc.ToUniversalTime().Date, DateTimeKind.Unspecified), TimeSpan.Zero);
    }

    private static Task<HttpResponseMessage> GetOverviewAsync(ApiSession session, DateTimeOffset todayStart) =>
        session.GetAsync($"/api/overview?todayStart={Uri.EscapeDataString(todayStart.ToString("O"))}");

    private static Task<OverviewResponse> OverviewAsync(ApiSession session, DateTimeOffset todayStart) =>
        session.GetJsonAsync<OverviewResponse>($"/api/overview?todayStart={Uri.EscapeDataString(todayStart.ToString("O"))}");

    private static Task<HttpResponseMessage> ChangeThresholdAsync(ApiSession session, int threshold) =>
        session.PutAsync("/api/store/low-stock-threshold", new { lowStockThreshold = threshold });

    private static readonly SalesPeriodResponse NoSales = new(0, 0, 0m);

    [Fact]
    public async Task Sales_AreSummedForEachPeriod_LeavingOutCancelledSales()
    {
        var (session, variants) = await StoreWithCatalogAsync();
        var saleDay = await RegisterSalesAsync(session, variants);
        var sold = new SalesPeriodResponse(2, 4, 4 * 79.90m);

        var sameDay = await OverviewAsync(session, saleDay);
        Assert.Equal((sold, sold, sold), (sameDay.Today, sameDay.Last7Days, sameDay.Last30Days));

        var threeDaysLater = await OverviewAsync(session, saleDay.AddDays(3));
        Assert.Equal((NoSales, sold, sold), (threeDaysLater.Today, threeDaysLater.Last7Days, threeDaysLater.Last30Days));

        var tenDaysLater = await OverviewAsync(session, saleDay.AddDays(10));
        Assert.Equal((NoSales, NoSales, sold), (tenDaysLater.Today, tenDaysLater.Last7Days, tenDaysLater.Last30Days));

        var fortyDaysLater = await OverviewAsync(session, saleDay.AddDays(40));
        Assert.Equal((NoSales, NoSales, NoSales), (fortyDaysLater.Today, fortyDaysLater.Last7Days, fortyDaysLater.Last30Days));
        Assert.Empty(fortyDaysLater.BestSellingVariants);
    }

    [Fact]
    public async Task BestSellingVariants_ComeWithMostPiecesFirst_LeavingOutCancelledSales()
    {
        var (session, variants) = await StoreWithCatalogAsync();
        var saleDay = await RegisterSalesAsync(session, variants);

        var overview = await OverviewAsync(session, saleDay);

        Assert.Equal(
            [("CAM-PRE-M", 3), ("CAL-AZU-40", 1)],
            overview.BestSellingVariants.Select(variant => (variant.Sku, variant.Quantity)));
    }

    [Fact]
    public async Task Stock_CountsSellableVariants_AndFlagsThoseBelowTheThreshold()
    {
        var (session, _) = await StoreWithCatalogAsync();

        var stock = (await OverviewAsync(session, DateTimeOffset.UtcNow)).Stock;

        Assert.Equal((4, 14, 1, 2, 2), (stock.VariantCount, stock.PieceCount, stock.OutOfStockCount, stock.LowStockThreshold, stock.LowStockCount));
        Assert.Equal([("CAM-BRA-M", 0), ("CAM-PRE-G", 1)], stock.LowStockVariants.Select(variant => (variant.Sku, variant.StockQuantity)));
    }

    [Fact]
    public async Task LowStock_FollowsTheThresholdTheAdministratorSets()
    {
        var (session, _) = await StoreWithCatalogAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeThresholdAsync(session, 0)).StatusCode);
        var off = (await OverviewAsync(session, DateTimeOffset.UtcNow)).Stock;
        Assert.Equal((0, 0), (off.LowStockThreshold, off.LowStockCount));
        Assert.Empty(off.LowStockVariants);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeThresholdAsync(session, 11)).StatusCode);
        var high = (await OverviewAsync(session, DateTimeOffset.UtcNow)).Stock;
        Assert.Equal((11, 4), (high.LowStockThreshold, high.LowStockCount));
        Assert.Equal(["CAM-BRA-M", "CAM-PRE-G", "CAL-AZU-40", "CAM-PRE-M"], high.LowStockVariants.Select(variant => variant.Sku));
    }

    [Fact]
    public async Task StockList_LowStockFilter_ListsTheSameVariantsAsTheOverview()
    {
        var (session, _) = await StoreWithCatalogAsync();

        var page = await session.GetJsonAsync<PagedResponse<StockProductResponse>>("/api/stock?lowStock=true");

        var product = Assert.Single(page.Items);
        Assert.Equal("Camiseta", product.Name);
        Assert.Equal(["CAM-BRA-M", "CAM-PRE-G"], product.Variants.Select(variant => variant.Sku).Order());
    }

    [Fact]
    public async Task Overview_OfAnotherStore_IsNeverMixedIn()
    {
        var (sessionA, variantsA) = await StoreWithCatalogAsync();
        var saleDay = await RegisterSalesAsync(sessionA, variantsA);
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeThresholdAsync(sessionA, 50)).StatusCode);

        var storeB = await factory.ProvisionStoreAsync();
        var sessionB = await ApiSession.LoginAsync(_client, storeB.AdministratorEmail);
        var overviewB = await OverviewAsync(sessionB, saleDay);

        var stockB = overviewB.Stock;
        Assert.Equal((NoSales, NoSales), (overviewB.Today, overviewB.Last30Days));
        Assert.Empty(overviewB.BestSellingVariants);
        Assert.Equal((0, 0, 0, 2, 0), (stockB.VariantCount, stockB.PieceCount, stockB.OutOfStockCount, stockB.LowStockThreshold, stockB.LowStockCount));
        Assert.Empty(stockB.LowStockVariants);
        Assert.Empty((await sessionB.GetJsonAsync<PagedResponse<StockProductResponse>>("/api/stock?lowStock=true")).Items);
    }

    [Fact]
    public async Task Overview_IsOpenToAttendants_ButNotWithoutSession()
    {
        var store = await factory.ProvisionStoreAsync();
        var attendant = await factory.CreateUserAsync(store);
        var attendantSession = await ApiSession.LoginAsync(_client, attendant.Email);

        Assert.Equal(HttpStatusCode.OK, (await GetOverviewAsync(attendantSession, DateTimeOffset.UtcNow)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetOverviewAsync(await ApiSession.StartAsync(_client), DateTimeOffset.UtcNow)).StatusCode);
    }

    [Fact]
    public async Task Overview_WithoutTheStartOfTheDay_IsRefused()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        Assert.Equal(HttpStatusCode.BadRequest, (await session.GetAsync("/api/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetOverviewAsync(session, DateTimeOffset.MinValue)).StatusCode);
    }
}
