using Application.Stores.Commands;
using Domain.Users;
using Infrastructure.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

public sealed class StoreProvisioningTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public StoreProvisioningTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Provisioning_WhenTheAdministratorIsRejected_LeavesNoStoreBehind()
    {
        var existing = await _factory.ProvisionStoreAsync();
        var storeName = $"Loja órfã {Guid.NewGuid():N}";

        using var scope = _factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var result = await mediator.Send(new ProvisionStoreCommand(
            storeName, "Outra administradora", existing.AdministratorEmail, CustomWebApplicationFactory.DefaultPassword));

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.EmailAlreadyInUse, result.Error);
        Assert.False(await dbContext.Stores.AnyAsync(s => s.Name == storeName));
    }
}
