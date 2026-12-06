using System.Net;
using System.Net.Http.Json;
using Application.Authentication.Responses;
using Application.Users.Responses;

namespace Api.IntegrationTests;

// Two stores in the same database, with the administrator of store A trying to reach store B.
public sealed class TenantIsolationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public TenantIsolationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ListUsers_ReturnsOnlyUsersOfTheSessionStore()
    {
        var storeA = await _factory.ProvisionStoreAsync();
        var storeB = await _factory.ProvisionStoreAsync();
        var userA = await _factory.CreateUserAsync(storeA);
        var userB = await _factory.CreateUserAsync(storeB);
        var administratorA = await ApiSession.LoginAsync(_client, storeA.AdministratorEmail);

        var users = await administratorA.GetJsonAsync<List<UserResponse>>("/api/users");

        Assert.Equal(new[] { storeA.AdministratorId, userA.Id }.Order(), users.Select(u => u.Id).Order());
        Assert.DoesNotContain(users, u => u.Id == userB.Id || u.Id == storeB.AdministratorId);
    }

    [Theory]
    [InlineData("deactivate")]
    [InlineData("activate")]
    public async Task ChangingStatusOfAnotherStoresUser_ReturnsNotFoundAndChangesNothing(string action)
    {
        var storeA = await _factory.ProvisionStoreAsync();
        var storeB = await _factory.ProvisionStoreAsync();
        var userB = await _factory.CreateUserAsync(storeB);
        var administratorA = await ApiSession.LoginAsync(_client, storeA.AdministratorEmail);

        var response = await administratorA.PostAsync($"/api/users/{userB.Id}/{action}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ApiSession.StartAsync(_client)).LoginAsync(userB.Email, CustomWebApplicationFactory.DefaultPassword)).StatusCode);
    }

    [Fact]
    public async Task CreateUser_IgnoresAStoreIdInTheBodyAndUsesTheSessionStore()
    {
        var storeA = await _factory.ProvisionStoreAsync();
        var storeB = await _factory.ProvisionStoreAsync();
        var administratorA = await ApiSession.LoginAsync(_client, storeA.AdministratorEmail);

        var response = await administratorA.PostAsync("/api/users", new
        {
            name = "Tentativa",
            email = $"cross-{Guid.NewGuid():N}@example.com",
            role = "Attendant",
            password = CustomWebApplicationFactory.DefaultPassword,
            storeId = storeB.StoreId
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<UserResponse>(ApiSession.JsonOptions))!;

        var administratorB = await ApiSession.LoginAsync(_client, storeB.AdministratorEmail);
        Assert.Contains(await administratorA.GetJsonAsync<List<UserResponse>>("/api/users"), u => u.Id == created.Id);
        Assert.DoesNotContain(await administratorB.GetJsonAsync<List<UserResponse>>("/api/users"), u => u.Id == created.Id);
    }

    [Fact]
    public async Task RenameStore_ChangesOnlyTheSessionStore()
    {
        var storeA = await _factory.ProvisionStoreAsync();
        var storeB = await _factory.ProvisionStoreAsync();
        var administratorA = await ApiSession.LoginAsync(_client, storeA.AdministratorEmail);
        var administratorB = await ApiSession.LoginAsync(_client, storeB.AdministratorEmail);

        var response = await administratorA.PutAsync("/api/store", new { name = "Loja A renomeada" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Loja A renomeada", (await administratorA.GetJsonAsync<AuthenticationResponse>("/api/authentication/me")).StoreName);
        Assert.Equal(storeB.Name, (await administratorB.GetJsonAsync<AuthenticationResponse>("/api/authentication/me")).StoreName);
    }
}
