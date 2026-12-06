using System.Net;
using System.Net.Http.Json;
using Api.Endpoints;

namespace Api.IntegrationTests;

public sealed class CsrfTokenTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CsrfTokenTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task TokenEndpoint_ReturnsTheValueOfAnHttpOnlyCookie_AndForbidsCaching()
    {
        var response = await _client.GetAsync("/api/csrf-token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var body = await response.Content.ReadFromJsonAsync<CsrfTokenResponse>(ApiSession.JsonOptions);
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), header => header.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));

        Assert.StartsWith($"XSRF-TOKEN={body!.Token};", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TokenEndpoint_KeepsTheTokenTheBrowserAlreadyHas()
    {
        var first = await _client.GetFromJsonAsync<CsrfTokenResponse>("/api/csrf-token", ApiSession.JsonOptions);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/csrf-token");
        request.Headers.Add("Cookie", $"XSRF-TOKEN={first!.Token}");
        var response = await _client.SendAsync(request);
        var second = await response.Content.ReadFromJsonAsync<CsrfTokenResponse>(ApiSession.JsonOptions);

        Assert.Equal(first.Token, second!.Token);
    }

    [Fact]
    public async Task StateChangingRequest_WithTheTokenFromTheBody_PassesTheCheck()
    {
        var session = await ApiSession.StartAsync(_client);

        var response = await session.PostAsync("/api/authentication/logout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task StateChangingRequest_WithATokenOtherThanTheCookie_IsForbidden()
    {
        var session = await ApiSession.StartAsync(_client);
        session.Jar.Set("XSRF-TOKEN", new string('A', 64));

        var response = await session.PostAsync("/api/authentication/logout");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
