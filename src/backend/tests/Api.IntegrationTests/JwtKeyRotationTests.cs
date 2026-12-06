using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Application.Authentication;
using Domain.Users;
using Microsoft.IdentityModel.Tokens;

namespace Api.IntegrationTests;

// The factory trusts a current and a previous key, the state of a deployment halfway through a
// rotation. A token signed with the previous key must still work; one signed with an unknown key must not.
public sealed class JwtKeyRotationTests : IClassFixture<CustomWebApplicationFactory>
{
    // Signed by hand here, so these must match Jwt:Issuer and Jwt:Audience in appsettings.json.
    private const string Issuer = "Valenccia";
    private const string Audience = "Valenccia";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public JwtKeyRotationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Me_WithAccessTokenSignedByPreviousKey_StillAuthenticates()
    {
        var store = await _factory.ProvisionStoreAsync();
        var token = IssueToken(store, CustomWebApplicationFactory.PreviousSigningKeyId, CustomWebApplicationFactory.PreviousSigningKey);

        var response = await SendWithAccessTokenAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithAccessTokenSignedByUnconfiguredKey_ReturnsUnauthorized()
    {
        var store = await _factory.ProvisionStoreAsync();
        var token = IssueToken(store, "rogue", "a-key-never-configured-on-the-test-host-at-all-not-trusted");

        var response = await SendWithAccessTokenAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendWithAccessTokenAsync(string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/authentication/me");
        request.Headers.Add("Cookie", $"access_token={accessToken}");
        return await _client.SendAsync(request);
    }

    private static string IssueToken(TestStore store, string keyId, string key)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, store.AdministratorId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, store.AdministratorEmail),
            new Claim(SessionClaimTypes.StoreId, store.StoreId.ToString()),
            new Claim(SessionClaimTypes.Role, nameof(UserRole.Administrator))
        };

        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)) { KeyId = keyId },
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
