using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Authentication.Responses;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class UserManagementTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string Password = CustomWebApplicationFactory.DefaultPassword;

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public UserManagementTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Attendant_CannotManageUsersOrTheStore()
    {
        var store = await _factory.ProvisionStoreAsync();
        var attendant = await _factory.CreateUserAsync(store, UserRole.Attendant);
        var session = await ApiSession.LoginAsync(_client, attendant.Email);

        Assert.Equal(HttpStatusCode.Forbidden, (await session.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await session.PostAsync("/api/users", NewUserBody(UniqueEmail()))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await session.PostAsync($"/api/users/{store.AdministratorId}/deactivate")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await session.PutAsync("/api/store", new { name = "Outro nome" })).StatusCode);
    }

    [Fact]
    public async Task UserManagement_WithoutSession_ReturnsUnauthorized()
    {
        var session = await ApiSession.StartAsync(_client);

        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task UserManagement_WithoutCsrfHeader_ReturnsForbidden()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await session.PostAsync("/api/users", NewUserBody(UniqueEmail()), withCsrfHeader: false);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreatedUser_LogsInWithTheInitialPasswordAndTheGivenRole()
    {
        var store = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var email = UniqueEmail();

        var response = await administrator.PostAsync("/api/users", NewUserBody(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var newUser = await ApiSession.LoginAsync(_client, email);
        var me = await newUser.GetJsonAsync<AuthenticationResponse>("/api/authentication/me");
        Assert.Equal(UserRole.Attendant, me.Role);
        Assert.Equal(store.Name, me.StoreName);
    }

    [Fact]
    public async Task CreateUser_EmailRegisteredInAnotherStore_ReturnsBadRequest()
    {
        var store = await _factory.ProvisionStoreAsync();
        var otherStore = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await administrator.PostAsync("/api/users", NewUserBody(otherStore.AdministratorEmail));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(nameof(UserErrors.EmailAlreadyInUse), await ReadErrorCodesAsync(response));
    }

    [Fact]
    public async Task CreateUser_WithoutRole_ReturnsBadRequest()
    {
        var store = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await administrator.PostAsync("/api/users", new { name = "Sem perfil", email = UniqueEmail(), password = Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_LosesAccessUntilReactivated()
    {
        var store = await _factory.ProvisionStoreAsync();
        var attendant = await _factory.CreateUserAsync(store);
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var attendantSession = await ApiSession.LoginAsync(_client, attendant.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.PostAsync($"/api/users/{attendant.Id}/deactivate")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await attendantSession.GetAsync("/api/authentication/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await attendantSession.PostAsync("/api/authentication/refresh")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await (await ApiSession.StartAsync(_client)).LoginAsync(attendant.Email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.PostAsync($"/api/users/{attendant.Id}/activate")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await (await ApiSession.StartAsync(_client)).LoginAsync(attendant.Email, Password)).StatusCode);
    }

    [Fact]
    public async Task ListUsers_ReturnsTimestampsMarkedAsUtc()
    {
        var store = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await administrator.GetAsync("/api/users");

        // Regression: SQL Server returns datetime2 without a kind, which serialized with no offset
        // and made browsers read the value as local time.
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var createdAtUtc = body.RootElement[0].GetProperty("createdAtUtc").GetString();
        Assert.EndsWith("Z", createdAtUtc);
    }

    [Fact]
    public async Task CreateUser_WithUnreadableBody_ReturnsBadRequest()
    {
        var store = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        // Regression: in Development the binding exception reached the global handler and became a 500.
        var response = await administrator.PostRawJsonAsync("/api/users", "{\"name\":");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_CannotDeactivateThemselves()
    {
        var store = await _factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);

        var response = await administrator.PostAsync($"/api/users/{store.AdministratorId}/deactivate");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(nameof(UserErrors.CannotDeactivateSelf), await ReadErrorCodesAsync(response));
    }

    private static string UniqueEmail() => $"new-{Guid.NewGuid():N}@example.com";

    private static object NewUserBody(string email) =>
        new { name = "Novo atendente", email, role = "Attendant", password = Password };

    private static async Task<string> ReadErrorCodesAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return string.Join(",", body.RootElement.GetProperty("errors").EnumerateObject().Select(p => p.Name));
    }
}
