using System.Net;
using Application.Stores.Responses;
using Domain.Stores;

namespace Api.IntegrationTests;

public sealed class StoreSettingsTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static Task<HttpResponseMessage> ChangeThresholdAsync(ApiSession session, int threshold, bool withCsrfHeader = true) =>
        session.PutAsync("/api/store/low-stock-threshold", new { lowStockThreshold = threshold }, withCsrfHeader);

    [Fact]
    public async Task NewStore_StartsWithTheDefaultThreshold_AndTheAdministratorChangesIt()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        Assert.Equal(new StoreSettingsResponse(store.Name, Store.DefaultLowStockThreshold), await session.GetJsonAsync<StoreSettingsResponse>("/api/store"));

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeThresholdAsync(session, 5)).StatusCode);

        Assert.Equal(new StoreSettingsResponse(store.Name, 5), await session.GetJsonAsync<StoreSettingsResponse>("/api/store"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Store.MaxLowStockThreshold + 1)]
    public async Task ThresholdOutOfRange_IsRefused_AndTheCurrentOneStays(int threshold)
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await ChangeThresholdAsync(session, threshold);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("LowStockThreshold", await CatalogApi.ReadErrorCodesAsync(response));
        Assert.Equal(Store.DefaultLowStockThreshold, (await session.GetJsonAsync<StoreSettingsResponse>("/api/store")).LowStockThreshold);
    }

    [Fact]
    public async Task StoreSettings_AreForAdministratorsOnly()
    {
        var store = await factory.ProvisionStoreAsync();
        var attendant = await factory.CreateUserAsync(store);
        var session = await ApiSession.LoginAsync(_client, attendant.Email);

        Assert.Equal(HttpStatusCode.Forbidden, (await session.GetAsync("/api/store")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ChangeThresholdAsync(session, 5)).StatusCode);
    }

    [Fact]
    public async Task ThresholdChange_WithoutCsrfHeader_IsRefused()
    {
        var store = await factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        Assert.Equal(HttpStatusCode.Forbidden, (await ChangeThresholdAsync(session, 5, withCsrfHeader: false)).StatusCode);
        Assert.Equal(Store.DefaultLowStockThreshold, (await session.GetJsonAsync<StoreSettingsResponse>("/api/store")).LowStockThreshold);
    }

    [Fact]
    public async Task ThresholdChange_ReachesOnlyTheSessionStore()
    {
        var storeA = await factory.ProvisionStoreAsync();
        var storeB = await factory.ProvisionStoreAsync();
        var sessionA = await ApiSession.LoginAsync(_client, storeA.AdministratorEmail);
        var sessionB = await ApiSession.LoginAsync(_client, storeB.AdministratorEmail);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeThresholdAsync(sessionA, 7)).StatusCode);

        Assert.Equal(7, (await sessionA.GetJsonAsync<StoreSettingsResponse>("/api/store")).LowStockThreshold);
        Assert.Equal(Store.DefaultLowStockThreshold, (await sessionB.GetJsonAsync<StoreSettingsResponse>("/api/store")).LowStockThreshold);
    }
}
