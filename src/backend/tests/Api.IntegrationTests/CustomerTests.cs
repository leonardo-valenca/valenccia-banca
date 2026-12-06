using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Customers.Responses;
using Domain.Customers;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class CustomerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string AttendantName = "Usuário de teste";
    private const string AdministratorName = "Administradora";

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(ApiSession Administrator, ApiSession Attendant)> StoreSessionsAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);
        return (administrator, attendant);
    }

    private static object Body(
        string name = "Ana Souza",
        string? phone = "(51) 99999-0000",
        string? email = "ana@example.com",
        ContactChannel? preferredChannel = ContactChannel.WhatsApp,
        bool acceptsCommercialContact = true) =>
        new { name, phone, email, preferredChannel, acceptsCommercialContact };

    private static async Task<CustomerResponse> ReadCustomerAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(ApiSession.JsonOptions))!;
    }

    private static async Task<CustomerResponse> CreateAsync(ApiSession session, object body) =>
        await ReadCustomerAsync(await session.PostAsync("/api/customers", body), HttpStatusCode.Created);

    [Fact]
    public async Task Attendant_RegistersEditsAndInactivatesCustomers_AndEachConsentChangeKeepsItsAuthor()
    {
        var (administrator, attendant) = await StoreSessionsAsync();

        var created = await CreateAsync(attendant, Body(name: " Ana  Souza ", phone: "+55 (51) 99999-0000", email: "Ana@Example.com"));
        Assert.Equal(("Ana Souza", "51999990000", "ana@example.com"), (created.Name, created.Phone, created.Email));
        Assert.Equal(ContactChannel.WhatsApp, created.PreferredChannel);
        Assert.True(created.AcceptsCommercialContact);
        Assert.Equal(AttendantName, created.CommercialContactRecordedByName);

        var renamed = await ReadCustomerAsync(
            await administrator.PutAsync($"/api/customers/{created.Id}", Body(name: "Ana Souza Lima")), HttpStatusCode.OK);
        Assert.Equal("Ana Souza Lima", renamed.Name);
        Assert.Equal((created.CommercialContactRecordedAtUtc, AttendantName), (renamed.CommercialContactRecordedAtUtc, renamed.CommercialContactRecordedByName));

        var withdrawn = await ReadCustomerAsync(
            await administrator.PutAsync($"/api/customers/{created.Id}", Body(name: "Ana Souza Lima", acceptsCommercialContact: false)), HttpStatusCode.OK);
        Assert.False(withdrawn.AcceptsCommercialContact);
        Assert.Equal(AdministratorName, withdrawn.CommercialContactRecordedByName);
        Assert.True(withdrawn.CommercialContactRecordedAtUtc >= created.CommercialContactRecordedAtUtc);

        Assert.Equal(HttpStatusCode.NoContent, (await attendant.PostAsync($"/api/customers/{created.Id}/deactivate")).StatusCode);
        Assert.False((await attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{created.Id}")).IsActive);
        Assert.Equal(HttpStatusCode.NoContent, (await attendant.PostAsync($"/api/customers/{created.Id}/activate")).StatusCode);
        Assert.True((await attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{created.Id}")).IsActive);
    }

    [Fact]
    public async Task InvalidData_IsRefused()
    {
        var (_, attendant) = await StoreSessionsAsync();

        async Task<string> RefusedAsync(object body)
        {
            var response = await attendant.PostAsync("/api/customers", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            return await CatalogApi.ReadErrorCodesAsync(response);
        }

        Assert.Equal("Name", await RefusedAsync(Body(name: "")));
        Assert.Equal(CustomerErrors.PhoneInvalid.Code, await RefusedAsync(Body(phone: "99999-0000")));
        Assert.Equal(CustomerErrors.EmailInvalid.Code, await RefusedAsync(Body(email: "ana@")));
        Assert.Equal(CustomerErrors.PreferredChannelWithoutContact.Code, await RefusedAsync(Body(email: null, preferredChannel: ContactChannel.Email)));

        Assert.Equal(0, (await attendant.GetJsonAsync<PagedResponse<CustomerListItemResponse>>("/api/customers")).TotalCount);
    }

    [Fact]
    public async Task Search_MatchesTheNameEmailOrPhone_AndFiltersByStatus()
    {
        var (_, attendant) = await StoreSessionsAsync();
        var ana = await CreateAsync(attendant, Body(name: "Ana Souza", phone: "51999990000", email: "ana@example.com"));
        var bruna = await CreateAsync(attendant, Body(name: "Bruna Lima", phone: "5133334444", email: "bruna@loja.com", preferredChannel: null));
        var carla = await CreateAsync(attendant, Body(name: "Carla Dias", phone: null, email: null, preferredChannel: null, acceptsCommercialContact: false));
        await attendant.PostAsync($"/api/customers/{carla.Id}/deactivate");

        async Task<string[]> NamesAsync(string query) =>
            (await attendant.GetJsonAsync<PagedResponse<CustomerListItemResponse>>($"/api/customers?{query}")).Items.Select(c => c.Name).ToArray();

        Assert.Equal(["Ana Souza", "Bruna Lima", "Carla Dias"], await NamesAsync(""));
        Assert.Equal(["Bruna Lima"], await NamesAsync("search=lima"));
        Assert.Equal(["Bruna Lima"], await NamesAsync("search=loja.com"));
        Assert.Equal(["Ana Souza"], await NamesAsync($"search={Uri.EscapeDataString("(51) 99999")}"));
        Assert.Equal(["Carla Dias"], await NamesAsync("isActive=false"));
        Assert.Equal(["Ana Souza", "Bruna Lima"], await NamesAsync("isActive=true&pageSize=5"));

        var secondPage = await attendant.GetJsonAsync<PagedResponse<CustomerListItemResponse>>("/api/customers?page=2&pageSize=2");
        Assert.Equal(3, secondPage.TotalCount);
        var item = Assert.Single(secondPage.Items);
        Assert.Equal(("Carla Dias", false, false), (item.Name, item.AcceptsCommercialContact, item.IsActive));
        Assert.NotEqual(ana.Id, bruna.Id);
    }

    [Fact]
    public async Task Administrator_AnonymizesOrDeletesACustomer_AndAnAttendantCannot()
    {
        var (administrator, attendant) = await StoreSessionsAsync();
        var ana = await CreateAsync(attendant, Body());
        var bruna = await CreateAsync(attendant, Body(name: "Bruna Lima", phone: "5133334444", email: "bruna@loja.com"));

        Assert.Equal(HttpStatusCode.Forbidden, (await attendant.PostAsync($"/api/customers/{ana.Id}/anonymize")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await attendant.DeleteAsync($"/api/customers/{bruna.Id}")).StatusCode);
        Assert.Equal("Ana Souza", (await attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{ana.Id}")).Name);

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.PostAsync($"/api/customers/{ana.Id}/anonymize")).StatusCode);
        var anonymized = await attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{ana.Id}");
        Assert.Equal((Customer.AnonymizedName, null, null, null), (anonymized.Name, anonymized.Phone, anonymized.Email, anonymized.PreferredChannel));
        Assert.Equal((true, false, false), (anonymized.IsAnonymized, anonymized.IsActive, anonymized.AcceptsCommercialContact));
        Assert.Equal(AdministratorName, anonymized.CommercialContactRecordedByName);

        var edit = await administrator.PutAsync($"/api/customers/{ana.Id}", Body());
        Assert.Equal(CustomerErrors.Anonymized.Code, await CatalogApi.ReadErrorCodesAsync(edit));
        Assert.Equal(HttpStatusCode.BadRequest, (await administrator.PostAsync($"/api/customers/{ana.Id}/activate")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await administrator.PostAsync($"/api/customers/{ana.Id}/anonymize")).StatusCode);
        Assert.Empty((await attendant.GetJsonAsync<PagedResponse<CustomerListItemResponse>>("/api/customers?search=99999")).Items);

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.DeleteAsync($"/api/customers/{bruna.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await attendant.GetAsync($"/api/customers/{bruna.Id}")).StatusCode);
    }

    [Fact]
    public async Task CustomerRoutes_RequireASessionAndTheCsrfHeader()
    {
        var anonymous = await ApiSession.StartAsync(_client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/customers")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/api/customers", Body())).StatusCode);

        var (administrator, _) = await StoreSessionsAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await administrator.PostAsync("/api/customers", Body(), withCsrfHeader: false)).StatusCode);
        Assert.Equal(0, (await administrator.GetJsonAsync<PagedResponse<CustomerListItemResponse>>("/api/customers")).TotalCount);
    }
}
