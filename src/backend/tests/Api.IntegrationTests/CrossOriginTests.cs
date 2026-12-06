using System.Net;

namespace Api.IntegrationTests;

// In production the SPA runs on its own subdomain, so every call it makes to the API is cross
// origin. The factory sets Frontend:BaseUrl to https://localhost.
public sealed class CrossOriginTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string FrontendOrigin = "https://localhost";

    private readonly HttpClient _client;

    public CrossOriginTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Preflight_FromTheFrontend_AllowsCredentialsAndTheCsrfHeader()
    {
        var response = await PreflightAsync(FrontendOrigin, "PUT", "content-type,x-xsrf-token");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(FrontendOrigin, Header(response, "Access-Control-Allow-Origin"));
        Assert.Equal("true", Header(response, "Access-Control-Allow-Credentials"));
        Assert.Contains("x-xsrf-token", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PUT", Header(response, "Access-Control-Allow-Methods"));
        Assert.Equal("3600", Header(response, "Access-Control-Max-Age"));
    }

    [Theory]
    [InlineData("https://outra-loja.example")]
    [InlineData("http://localhost")]
    [InlineData("https://localhost:4200")]
    public async Task Preflight_FromAnyOtherOrigin_IsNotAllowed(string origin)
    {
        var response = await PreflightAsync(origin, "POST", "content-type,x-xsrf-token");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_ForAHeaderTheSpaNeverSends_IsNotAllowed()
    {
        var response = await PreflightAsync(FrontendOrigin, "POST", "authorization");

        // The browser compares the list itself, so the answer only has to leave the header out.
        Assert.DoesNotContain("authorization", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Request_FromTheFrontend_CanBeReadWithCredentials()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/csrf-token");
        request.Headers.Add("Origin", FrontendOrigin);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(FrontendOrigin, Header(response, "Access-Control-Allow-Origin"));
        Assert.Equal("true", Header(response, "Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Request_FromAnotherOrigin_CannotBeRead()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/csrf-token");
        request.Headers.Add("Origin", "https://outra-loja.example");

        var response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private async Task<HttpResponseMessage> PreflightAsync(string origin, string method, string headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/sales");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", headers);

        return await _client.SendAsync(request);
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;
}
