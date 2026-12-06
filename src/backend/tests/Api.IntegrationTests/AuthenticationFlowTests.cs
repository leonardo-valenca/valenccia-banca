using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Authentication.Responses;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class AuthenticationFlowTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string Password = CustomWebApplicationFactory.DefaultPassword;

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthenticationFlowTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task FullAuthenticationLifecycle_BehavesCorrectly()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.StartAsync(_client);

        var loginResponse = await session.LoginAsync(store.AdministratorEmail, Password);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loggedIn = await loginResponse.Content.ReadFromJsonAsync<AuthenticationResponse>(ApiSession.JsonOptions);
        Assert.Equal(UserRole.Administrator, loggedIn!.Role);
        Assert.Equal(store.Name, loggedIn.StoreName);

        var me = await session.GetJsonAsync<AuthenticationResponse>("/api/authentication/me");
        Assert.Equal(store.AdministratorId, me.Id);

        var oldRefreshToken = session.Jar.Get("refresh_token")!;

        var refreshResponse = await session.PostAsync("/api/authentication/refresh");
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        Assert.NotEqual(oldRefreshToken, session.Jar.Get("refresh_token"));

        var replay = session.Clone();
        replay.Jar.Set("refresh_token", oldRefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.PostAsync("/api/authentication/refresh")).StatusCode);

        // Replaying the rotated token must also have revoked the token that replaced it.
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.PostAsync("/api/authentication/refresh")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await session.LoginAsync(store.AdministratorEmail, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsync("/api/authentication/logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/authentication/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WithoutCsrfHeader_ReturnsForbidden()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.StartAsync(_client);

        var response = await session.LoginAsync(store.AdministratorEmail, Password, withCsrfHeader: false);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmailAndWrongPassword_AreIndistinguishable()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.StartAsync(_client);

        var wrongPasswordResponse = await session.LoginAsync(store.AdministratorEmail, "WrongPassword1!");
        var unknownEmailResponse = await session.LoginAsync($"unknown-{Guid.NewGuid():N}@example.com", Password);

        Assert.Equal(HttpStatusCode.BadRequest, wrongPasswordResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownEmailResponse.StatusCode);
        Assert.Equal(await ReadErrorsAsync(wrongPasswordResponse), await ReadErrorsAsync(unknownEmailResponse));
    }

    [Fact]
    public async Task Login_AfterTooManyFailedAttempts_LocksAccountEvenWithCorrectPassword()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.StartAsync(_client);

        // Identity is configured with MaxFailedAccessAttempts = 5.
        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Equal(HttpStatusCode.BadRequest, (await session.LoginAsync(store.AdministratorEmail, "WrongPassword1!")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await session.LoginAsync(store.AdministratorEmail, Password)).StatusCode);
    }

    [Fact]
    public async Task Refresh_ExtendsCsrfCookieWithoutChangingItsValue()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var csrfToken = session.CsrfToken;

        var refreshResponse = await session.PostAsync("/api/authentication/refresh");
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var csrfSetCookie = Assert.Single(
            refreshResponse.Headers.GetValues("Set-Cookie"),
            header => header.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.StartsWith($"XSRF-TOKEN={csrfToken};", csrfSetCookie);

        var expires = DateTimeOffset.Parse(
            Regex.Match(csrfSetCookie, "expires=([^;]+)", RegexOptions.IgnoreCase).Groups[1].Value,
            CultureInfo.InvariantCulture);
        Assert.True(expires > DateTimeOffset.UtcNow.AddDays(29));
    }

    [Fact]
    public async Task ChangePassword_ThenLogin_RequiresNewPassword()
    {
        var store = await _factory.ProvisionStoreAsync();
        var session = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var refreshTokenBeforeChange = session.Jar.Get("refresh_token")!;

        var changeResponse = await session.PostAsync("/api/authentication/change-password",
            new { currentPassword = Password, newPassword = "NewStrongPass1!" });
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);
        Assert.True(string.IsNullOrEmpty(session.Jar.Get("access_token")));
        Assert.True(string.IsNullOrEmpty(session.Jar.Get("refresh_token")));

        Assert.Equal(HttpStatusCode.BadRequest, (await session.LoginAsync(store.AdministratorEmail, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await session.LoginAsync(store.AdministratorEmail, "NewStrongPass1!")).StatusCode);

        // The session used to change the password must not survive the change either.
        var replay = session.Clone();
        replay.Jar.Set("refresh_token", refreshTokenBeforeChange);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.PostAsync("/api/authentication/refresh")).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithoutAuthentication_ReturnsUnauthorized()
    {
        var session = await ApiSession.StartAsync(_client);

        var response = await session.PostAsync("/api/authentication/change-password",
            new { currentPassword = "Whatever1!", newPassword = "NewStrongPass1!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> ReadErrorsAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("errors").GetRawText();
    }
}
