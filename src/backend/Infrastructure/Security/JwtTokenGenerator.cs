using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Abstractions.Security;
using Application.Authentication;
using Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security
{
    internal sealed class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
    {
        private static readonly JwtSecurityTokenHandler TokenHandler = new();

        public AccessToken Generate(User user)
        {
            var jwtOptions = options.Value;
            var expiresAtUtc = DateTime.UtcNow.AddMinutes(jwtOptions.AccessTokenLifetimeMinutes);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email.Value),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(SessionClaimTypes.StoreId, user.StoreId.ToString()),
                new Claim(SessionClaimTypes.Role, user.Role.ToString())
            };

            var currentSigningKey = jwtOptions.SigningKeys[0];
            var signingCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(currentSigningKey.Key)) { KeyId = currentSigningKey.Id },
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtOptions.Issuer,
                audience: jwtOptions.Audience,
                claims: claims,
                expires: expiresAtUtc,
                signingCredentials: signingCredentials);

            return new AccessToken(TokenHandler.WriteToken(token), expiresAtUtc);
        }
    }
}
