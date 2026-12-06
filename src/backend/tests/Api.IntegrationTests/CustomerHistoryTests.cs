using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Customers.Responses;
using Domain.Customers;
using Domain.Sales;
using Domain.Users;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

public sealed class CustomerHistoryTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private sealed record Store(ApiSession Administrator, ApiSession Attendant, Guid VariantId);

    private async Task<Store> StoreAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);
        var category = await CatalogApi.CreateCategoryAsync(administrator);
        var product = await StockApi.CreateProductAsync(administrator, category.Id, "Camiseta Básica", ("Preto", "M", "CAMBAS-PRE-M", 100));
        return new Store(administrator, attendant, product.Variants[0].Id);
    }

    private static async Task<CustomerResponse> CustomerAsync(ApiSession session, string name, bool acceptsCommercialContact)
    {
        var response = await session.PostAsync("/api/customers", new
        {
            name,
            phone = "51999990000",
            email = $"{name.Split(' ')[0].ToLowerInvariant()}@example.com",
            preferredChannel = ContactChannel.WhatsApp,
            acceptsCommercialContact
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(ApiSession.JsonOptions))!;
    }

    private static async Task<Guid> SellAsync(Store store, CustomerResponse customer, int quantity = 1) =>
        (await SaleApi.ReadSaleAsync(await SaleApi.PostSaleAsync(store.Attendant, customer.Id, PaymentMethod.Cash, (store.VariantId, quantity)))).Id;

    // The sales are registered now; the test moves them back in time in the database.
    private async Task MoveBackAsync(Guid saleId, int days)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlAsync($"UPDATE Sales SET CreatedAtUtc = DATEADD(day, {-days}, CreatedAtUtc) WHERE Id = {saleId}");
    }

    private static Task<PagedResponse<InactiveCustomerResponse>> InactiveAsync(ApiSession session, string query) =>
        session.GetJsonAsync<PagedResponse<InactiveCustomerResponse>>($"/api/customers/inactive?{query}");

    [Fact]
    public async Task CustomerPage_SummarizesThePurchases_LeavingCancelledSalesOut()
    {
        var store = await StoreAsync();
        var ana = await CustomerAsync(store.Attendant, "Ana Souza", acceptsCommercialContact: true);
        Assert.Equal((0, 0m, null), (ana.Purchases.Count, ana.Purchases.Total, ana.Purchases.LastAtUtc));

        var kept = await SellAsync(store, ana, quantity: 2);
        await MoveBackAsync(kept, days: 5);
        var cancelled = await SellAsync(store, ana);
        await SaleApi.CancelAsync(store.Administrator, cancelled, "Engano");

        var summary = (await store.Attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{ana.Id}")).Purchases;
        Assert.Equal((1, 159.80m), (summary.Count, summary.Total));
        Assert.InRange(summary.LastAtUtc!.Value, DateTime.UtcNow.AddDays(-5).AddMinutes(-5), DateTime.UtcNow.AddDays(-5).AddMinutes(5));

        var history = await SaleApi.SearchAsync(store.Attendant, $"?customerId={ana.Id}");
        Assert.Equal([true, false], history.Items.Select(sale => sale.IsCancelled));
    }

    [Fact]
    public async Task InactiveCustomers_AreThoseWhoBoughtBeforeButNotInThePeriod_LongestWithoutBuyingFirst()
    {
        var store = await StoreAsync();
        var ana = await CustomerAsync(store.Attendant, "Ana Souza", acceptsCommercialContact: true);
        var bruna = await CustomerAsync(store.Attendant, "Bruna Lima", acceptsCommercialContact: false);
        var carla = await CustomerAsync(store.Attendant, "Carla Dias", acceptsCommercialContact: true);
        await CustomerAsync(store.Attendant, "Dora Melo", acceptsCommercialContact: true);
        var eva = await CustomerAsync(store.Attendant, "Eva Rocha", acceptsCommercialContact: true);
        var fernanda = await CustomerAsync(store.Attendant, "Fernanda Reis", acceptsCommercialContact: true);

        await MoveBackAsync(await SellAsync(store, ana, quantity: 2), days: 120);
        await MoveBackAsync(await SellAsync(store, bruna), days: 100);
        await MoveBackAsync(await SellAsync(store, carla), days: 10);
        await MoveBackAsync(await SellAsync(store, eva), days: 200);
        await store.Attendant.PostAsync($"/api/customers/{eva.Id}/deactivate");
        await MoveBackAsync(await SellAsync(store, fernanda), days: 95);
        await SaleApi.CancelAsync(store.Administrator, await SellAsync(store, fernanda), "Engano");

        var inactive = await InactiveAsync(store.Attendant, "days=90");
        Assert.Equal(["Ana Souza", "Bruna Lima", "Fernanda Reis"], inactive.Items.Select(c => c.Name));

        var first = inactive.Items[0];
        Assert.Equal((1, 159.80m, "51999990000", "ana@example.com", ContactChannel.WhatsApp),
            (first.PurchaseCount, first.PurchaseTotal, first.Phone, first.Email, first.PreferredChannel!.Value));

        var refused = inactive.Items[1];
        Assert.False(refused.AcceptsCommercialContact);
        Assert.Equal((null, null, null), (refused.Phone, refused.Email, refused.PreferredChannel));

        Assert.Equal(["Ana Souza", "Fernanda Reis"], (await InactiveAsync(store.Attendant, "days=90&onlyAcceptingContact=true")).Items.Select(c => c.Name));
        Assert.Equal(["Ana Souza"], (await InactiveAsync(store.Attendant, "days=110")).Items.Select(c => c.Name));
        Assert.Equal(4, (await InactiveAsync(store.Attendant, "days=5")).TotalCount);
        Assert.Empty((await InactiveAsync(store.Attendant, "days=150")).Items);

        await store.Administrator.PostAsync($"/api/customers/{ana.Id}/anonymize");
        Assert.DoesNotContain(ana.Id, (await InactiveAsync(store.Attendant, "days=90")).Items.Select(c => c.Id));
    }

    [Fact]
    public async Task InactiveCustomers_ComeOnlyFromTheSessionStore_AndNeedAValidPeriod()
    {
        var storeA = await StoreAsync();
        var storeB = await StoreAsync();
        var customerB = await CustomerAsync(storeB.Attendant, "Ana Souza", acceptsCommercialContact: true);
        await MoveBackAsync(await SellAsync(storeB, customerB), days: 100);

        Assert.Empty((await InactiveAsync(storeA.Attendant, "days=90")).Items);
        Assert.Single((await InactiveAsync(storeB.Attendant, "days=90")).Items);

        var invalid = await storeA.Attendant.GetAsync("/api/customers/inactive?days=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("Days", await CatalogApi.ReadErrorCodesAsync(invalid));

        var anonymous = await ApiSession.StartAsync(_client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/customers/inactive")).StatusCode);
    }
}
