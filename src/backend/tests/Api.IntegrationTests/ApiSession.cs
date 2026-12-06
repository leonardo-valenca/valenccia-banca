using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Endpoints;

namespace Api.IntegrationTests;

// A browser session in miniature: keeps the cookies between requests and sends the token from the
// CSRF endpoint in the header, as the Angular client does.
internal sealed class ApiSession
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client;

    private ApiSession(HttpClient client, CookieJar jar)
    {
        _client = client;
        Jar = jar;
    }

    public CookieJar Jar { get; }

    public string? CsrfToken { get; private set; }

    public static async Task<ApiSession> StartAsync(HttpClient client)
    {
        var session = new ApiSession(client, new CookieJar());

        var csrf = await session.GetJsonAsync<CsrfTokenResponse>("/api/csrf-token");
        session.CsrfToken = csrf.Token;

        return session;
    }

    public static async Task<ApiSession> LoginAsync(HttpClient client, string email, string password = CustomWebApplicationFactory.DefaultPassword)
    {
        var session = await StartAsync(client);

        var response = await session.LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return session;
    }

    public Task<HttpResponseMessage> LoginAsync(string email, string password, bool withCsrfHeader = true) =>
        SendAsync(HttpMethod.Post, "/api/authentication/login", new { email, password }, withCsrfHeader);

    // A copy whose cookies can be changed without affecting this session, used to replay stale tokens.
    public ApiSession Clone() => new(_client, Jar.Clone()) { CsrfToken = CsrfToken };

    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(HttpMethod.Get, url);

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null, bool withCsrfHeader = true) =>
        SendAsync(HttpMethod.Post, url, body, withCsrfHeader);

    public Task<HttpResponseMessage> PutAsync(string url, object body, bool withCsrfHeader = true) =>
        SendAsync(HttpMethod.Put, url, body, withCsrfHeader);

    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url);

    public Task<HttpResponseMessage> PostRawJsonAsync(string url, string json) =>
        SendAsync(HttpMethod.Post, url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

    public async Task<T> GetJsonAsync<T>(string url)
    {
        var response = await GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, bool withCsrfHeader = true)
    {
        var request = new HttpRequestMessage(method, url);

        var cookieHeader = Jar.ToHeader();
        if (!string.IsNullOrEmpty(cookieHeader))
            request.Headers.Add("Cookie", cookieHeader);

        if (withCsrfHeader && method != HttpMethod.Get && CsrfToken is { } csrfToken)
            request.Headers.Add("X-XSRF-TOKEN", csrfToken);

        request.Content = body switch
        {
            null => null,
            HttpContent content => content,
            _ => JsonContent.Create(body, options: JsonOptions)
        };

        var response = await _client.SendAsync(request);
        Jar.CaptureFrom(response);
        return response;
    }
}
