using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Customers.Responses;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

// Two stores in the same database, with a user of store A trying to reach the customers of store B.
public sealed class CustomerIsolationTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(ApiSession Session, TestStore Store)> StoreSessionAsync()
    {
        var store = await factory.ProvisionStoreAsync();
        return (await ApiSession.LoginAsync(_client, store.AdministratorEmail), store);
    }

    private static async Task<CustomerResponse> CreateAsync(ApiSession session)
    {
        var response = await session.PostAsync("/api/customers", new
        {
            name = "Ana Souza",
            phone = "51999990000",
            email = "ana@example.com",
            preferredChannel = (string?)null,
            acceptsCommercialContact = true
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(ApiSession.JsonOptions))!;
    }

    [Fact]
    public async Task CustomerOfAnotherStore_IsNotListedAndEveryRouteAnswersNotFound()
    {
        var (sessionA, _) = await StoreSessionAsync();
        var (sessionB, _) = await StoreSessionAsync();
        var customerB = await CreateAsync(sessionB);

        Assert.Empty((await sessionA.GetJsonAsync<PagedResponse<CustomerListItemResponse>>("/api/customers?search=Ana")).Items);

        var customer = $"/api/customers/{customerB.Id}";
        var body = new { name = "Invadido", phone = (string?)null, email = (string?)null, preferredChannel = (string?)null, acceptsCommercialContact = false };
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.GetAsync(customer)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PutAsync(customer, body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"{customer}/deactivate")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.PostAsync($"{customer}/anonymize")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sessionA.DeleteAsync(customer)).StatusCode);

        var unchanged = await sessionB.GetJsonAsync<CustomerResponse>(customer);
        Assert.Equal(("Ana Souza", "51999990000", true, false), (unchanged.Name, unchanged.Phone, unchanged.IsActive, unchanged.IsAnonymized));
    }

    // Goes around the application with plain SQL: the composite foreign key alone refuses a consent
    // attributed to a user of another store.
    [Fact]
    public async Task ConsentRecordedByAUserOfAnotherStore_IsRefusedByTheDatabase()
    {
        var (_, storeA) = await StoreSessionAsync();
        var (_, storeB) = await StoreSessionAsync();

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Task<int> InsertCustomerAsync(Guid storeId, Guid userId) =>
            dbContext.Database.ExecuteSqlAsync($"""
                INSERT INTO Customers (Id, StoreId, Name, AcceptsCommercialContact, CommercialContactRecordedAtUtc, CommercialContactRecordedByUserId, IsActive, CreatedAtUtc)
                VALUES ({Guid.NewGuid()}, {storeId}, 'Ana', 0, {DateTime.UtcNow}, {userId}, 1, {DateTime.UtcNow})
                """);

        await Assert.ThrowsAnyAsync<DbException>(() => InsertCustomerAsync(storeB.StoreId, storeA.AdministratorId));

        Assert.Equal(1, await InsertCustomerAsync(storeB.StoreId, storeB.AdministratorId));
    }
}
