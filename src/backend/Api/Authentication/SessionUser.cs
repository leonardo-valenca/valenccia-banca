using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Authentication;

namespace Api.Authentication
{
    public sealed record SessionUser(Guid UserId, Guid StoreId);

    public static class SessionUserExtensions
    {
        // Null when the token lacks the claims, which only a token issued before stores existed can.
        public static SessionUser? GetSessionUser(this ClaimsPrincipal principal)
        {
            if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId) ||
                !Guid.TryParse(principal.FindFirstValue(SessionClaimTypes.StoreId), out var storeId))
            {
                return null;
            }

            return new SessionUser(userId, storeId);
        }
    }
}
