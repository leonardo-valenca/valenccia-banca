using System.Net;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Persistence;
using Application.Authentication;
using Domain.Common;
using Domain.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.IntegrationTests;

// Expected failures return a Result instead of throwing, so the handler can only be reached by
// forcing an exception. A repository that always throws does that.
public sealed class GlobalExceptionHandlerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public GlobalExceptionHandlerTests(CustomWebApplicationFactory factory)
    {
        var throwingFactory = factory.WithWebHostBuilder(builder =>
        {
            // Development adds the exception to the response on purpose, so check what production returns.
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IUserRepository>();
                services.AddScoped<IUserRepository, ThrowingUserRepository>();
            });
        });

        _client = throwingFactory.CreateClient();
    }

    [Fact]
    public async Task UnhandledException_ReturnsProblemDetailsFiveHundredWithoutDetails()
    {
        var jar = new CookieJar();

        var csrfResponse = await _client.GetAsync("/api/csrf-token");
        jar.CaptureFrom(csrfResponse);
        var csrfToken = jar.Get("XSRF-TOKEN")!;

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/authentication/login")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { email = "exception-handler-test@example.com", password = "StrongPass1!" }),
                Encoding.UTF8,
                "application/json")
        };
        request.Headers.Add("Cookie", jar.ToHeader());
        request.Headers.Add("X-XSRF-TOKEN", csrfToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        using var problemDetails = JsonDocument.Parse(body);
        Assert.Equal(500, problemDetails.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Ocorreu um erro inesperado.", problemDetails.RootElement.GetProperty("title").GetString());
        Assert.DoesNotContain(ThrowingUserRepository.FailureMessage, body);
    }

    private sealed class ThrowingUserRepository : IUserRepository
    {
        public const string FailureMessage = "Simulated infrastructure failure";

        private static InvalidOperationException Failure() => new(FailureMessage);

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw Failure();
        public Task<User?> GetInStoreAsync(Guid id, Guid storeId, CancellationToken cancellationToken) => throw Failure();
        public Task<IReadOnlyList<User>> ListByStoreAsync(Guid storeId, CancellationToken cancellationToken) => throw Failure();
        public Task<Result<User>> VerifyCredentialsAsync(Email email, string password, CancellationToken cancellationToken) => throw Failure();
        public Task<Result> CreateAsync(User user, string password, CancellationToken cancellationToken) => throw Failure();
        public Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken) => throw Failure();
        public Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken) => throw Failure();
        public Task<PasswordResetToken?> GeneratePasswordResetTokenAsync(Email email, CancellationToken cancellationToken) => throw Failure();
        public Task<Result> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken) => throw Failure();
    }
}
