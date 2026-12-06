using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace Api.IntegrationTests;

// App Service ends TLS at its front end and forwards plain HTTP. It tells the app the original
// scheme in a forwarded proto header, and appends the address it saw to the forwarded for header,
// after anything the client sent in that header itself.
public sealed class ForwardedHeadersTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ForwardedHeadersTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProxyHeaders_AreAppliedOnce_WhetherOrNotTheHostAlsoAppliesThem(bool hostAppliesThem)
    {
        using var production = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1");
            if (hostAppliesThem)
                builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true");
        });
        var client = production.CreateClient();

        // Same client behind the proxy, each time claiming a different address of its own.
        var first = await LoginThroughProxyAsync(client, "198.51.100.1, 203.0.113.9");
        var second = await LoginThroughProxyAsync(client, "198.51.100.2, 203.0.113.9");

        Assert.True(first.Headers.Contains("Strict-Transport-Security"));
        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    // HSTS is never sent to localhost, so the request names the production host.
    private static async Task<HttpResponseMessage> LoginThroughProxyAsync(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://api.example.com/api/authentication/login");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", forwardedFor);

        return await client.SendAsync(request);
    }
}
