using Application.Abstractions.Notifications;
using Application.Stores.Commands;
using Application.Users.Commands;
using Domain.Users;
using Mediator;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace Api.IntegrationTests;

public sealed record TestStore(Guid StoreId, string Name, Guid AdministratorId, string AdministratorEmail);

public sealed record TestUser(Guid Id, string Email);

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DefaultPassword = "StrongPass1!";

    // Two trusted keys, as in a deployment halfway through a key rotation. See JwtKeyRotationTests.
    public const string CurrentSigningKeyId = "current";
    public const string CurrentSigningKey = "test-signing-key-current-not-for-production-use-in-ci";
    public const string PreviousSigningKeyId = "previous";
    public const string PreviousSigningKey = "test-signing-key-previous-not-for-production-use-in-ci";

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _sqlContainer.GetConnectionString());

        builder.UseSetting("Jwt:SigningKeys:0:Id", CurrentSigningKeyId);
        builder.UseSetting("Jwt:SigningKeys:0:Key", CurrentSigningKey);
        builder.UseSetting("Jwt:SigningKeys:1:Id", PreviousSigningKeyId);
        builder.UseSetting("Jwt:SigningKeys:1:Key", PreviousSigningKey);

        // The production limit is tuned against brute force, not for a suite sending many requests in a row.
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

        // Registers the email services as in production; the queue is then replaced so nothing is sent.
        builder.UseSetting("Smtp:Host", "localhost");
        builder.UseSetting("Smtp:FromAddress", "nao-responda@example.com");
        builder.UseSetting("Frontend:BaseUrl", "https://localhost");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailQueue>();
            services.AddSingleton<IEmailQueue>(EmailQueue);
        });
    }

    public CapturingEmailQueue EmailQueue { get; } = new();

    // Goes through the same command as the provisioning command line.
    public async Task<TestStore> ProvisionStoreAsync()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var name = $"Loja {suffix[..8]}";
        var administratorEmail = $"admin-{suffix}@example.com";

        var result = await SendAsync(new ProvisionStoreCommand(name, "Administradora", administratorEmail, DefaultPassword));
        if (result.IsFailure)
            throw new InvalidOperationException($"Could not provision test store: {result.Error.Code}");

        return new TestStore(result.Value.StoreId, name, result.Value.AdministratorId, administratorEmail);
    }

    public async Task<TestUser> CreateUserAsync(TestStore store, UserRole role = UserRole.Attendant)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var result = await SendAsync(new CreateUserCommand(store.StoreId, store.AdministratorId, "Usuário de teste", email, role, DefaultPassword));
        if (result.IsFailure)
            throw new InvalidOperationException($"Could not create test user: {result.Error.Code}");

        return new TestUser(result.Value.Id, email);
    }

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        using var scope = Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    Task IAsyncLifetime.InitializeAsync() => _sqlContainer.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _sqlContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}
