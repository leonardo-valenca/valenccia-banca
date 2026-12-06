using System.Net;
using System.Text.Json;
using Application.Authentication;
using Domain.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Api.IntegrationTests;

public sealed class PasswordResetTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string NewPassword = "NewStrongPass1!";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ForgotThenReset_ReplacesThePasswordAndEndsEarlierSessions()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var earlierSession = await ApiSession.LoginAsync(_client, user.Email);

        var session = await ApiSession.StartAsync(_client);
        var token = await RequestResetAsync(session, user.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(session, token, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await session.LoginAsync(user.Email, CustomWebApplicationFactory.DefaultPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await session.LoginAsync(user.Email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await earlierSession.PostAsync("/api/authentication/refresh")).StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_UnknownEmail_AnswersLikeARegisteredOneAndSendsNothing()
    {
        var session = await ApiSession.StartAsync(_client);
        var email = $"unknown-{Guid.NewGuid():N}@example.com";

        var response = await session.PostAsync("/api/authentication/forgot-password", new { email });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(factory.EmailQueue.LastTokenFor(email));
    }

    [Fact]
    public async Task ForgotPassword_DeactivatedUser_AnswersTheSameAndSendsNothing()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        await DeactivateAsync(store, user);

        var session = await ApiSession.StartAsync(_client);
        var response = await session.PostAsync("/api/authentication/forgot-password", new { email = user.Email });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(factory.EmailQueue.LastTokenFor(user.Email));
    }

    [Fact]
    public async Task ForgotPassword_AskedAgainRightAway_AnswersTheSameAndSendsOneEmail()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);

        var firstResponse = await session.PostAsync("/api/authentication/forgot-password", new { email = user.Email });
        var secondResponse = await session.PostAsync("/api/authentication/forgot-password", new { email = user.Email });

        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondResponse.StatusCode);
        Assert.Equal(1, factory.EmailQueue.CountFor(user.Email));
    }

    [Fact]
    public async Task ResetPassword_LinkSentBeforeDeactivation_IsRejected()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        var token = await RequestResetAsync(session, user.Email);

        await DeactivateAsync(store, user);
        var response = await ResetAsync(session, token, NewPassword);

        await AssertInvalidResetTokenAsync(response);
    }

    [Fact]
    public async Task ResetPassword_SameLinkTwice_IsRejectedTheSecondTime()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        var token = await RequestResetAsync(session, user.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(session, token, NewPassword)).StatusCode);
        var secondResponse = await ResetAsync(session, token, "AnotherStrongPass1!");

        await AssertInvalidResetTokenAsync(secondResponse);
    }

    [Fact]
    public async Task ResetPassword_TokenIssuedForAnotherUser_IsRejected()
    {
        var store = await factory.ProvisionStoreAsync();
        var requester = await factory.CreateUserAsync(store);
        var target = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        var requesterToken = await RequestResetAsync(session, requester.Email);

        var response = await ResetAsync(session, requesterToken with { UserId = target.Id }, NewPassword);

        await AssertInvalidResetTokenAsync(response);
        Assert.Equal(HttpStatusCode.OK, (await session.LoginAsync(target.Email, CustomWebApplicationFactory.DefaultPassword)).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_MalformedToken_IsRejected()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);

        var response = await ResetAsync(session, new PasswordResetToken(user.Id, "not*base64url"), NewPassword);

        await AssertInvalidResetTokenAsync(response);
    }

    [Fact]
    public async Task ResetPassword_WeakPassword_IsRejectedAndTheLinkStillWorks()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        var token = await RequestResetAsync(session, user.Email);

        var weakResponse = await ResetAsync(session, token, "fraca");
        Assert.Equal(HttpStatusCode.BadRequest, weakResponse.StatusCode);
        Assert.Contains(nameof(UserErrors.WeakPassword), await ReadErrorCodesAsync(weakResponse));

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(session, token, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_LockedOutAccount_CanLogInRightAway()
    {
        var store = await factory.ProvisionStoreAsync();
        var user = await factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        for (var attempt = 0; attempt < 5; attempt++)
            await session.LoginAsync(user.Email, "WrongPass1!");
        Assert.Equal(HttpStatusCode.BadRequest, (await session.LoginAsync(user.Email, CustomWebApplicationFactory.DefaultPassword)).StatusCode);

        var token = await RequestResetAsync(session, user.Email);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(session, token, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await session.LoginAsync(user.Email, NewPassword)).StatusCode);
    }

    [Theory]
    [InlineData("Smtp:Host", "")]
    [InlineData("Smtp:Security", "None")]
    public void Startup_OutsideDevelopmentWithoutSecureMailServer_Fails(string key, string value)
    {
        using var misconfigured = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting(key, value);
        });

        Assert.Throws<OptionsValidationException>(() => misconfigured.CreateClient());
    }

    private async Task<PasswordResetToken> RequestResetAsync(ApiSession session, string email)
    {
        var response = await session.PostAsync("/api/authentication/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var token = factory.EmailQueue.LastTokenFor(email);
        Assert.NotNull(token);
        return token;
    }

    private static Task<HttpResponseMessage> ResetAsync(ApiSession session, PasswordResetToken token, string newPassword) =>
        session.PostAsync("/api/authentication/reset-password", new { userId = token.UserId, token = token.Value, newPassword });

    private async Task DeactivateAsync(TestStore store, TestUser user)
    {
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        Assert.Equal(HttpStatusCode.NoContent, (await administrator.PostAsync($"/api/users/{user.Id}/deactivate")).StatusCode);
    }

    private static async Task AssertInvalidResetTokenAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(nameof(UserErrors.InvalidResetToken), await ReadErrorCodesAsync(response));
    }

    private static async Task<string> ReadErrorCodesAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return string.Join(",", body.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name));
    }
}
