using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Application.Authentication;

namespace Api.Authentication
{
    public static class CsrfCookie
    {
        public const string CookieName = "XSRF-TOKEN";

        public const string HeaderName = "X-XSRF-TOKEN";

        private const int TokenSizeInBytes = 32;

        // Lives as long as a refresh token, so a page left open at the counter can still refresh
        // its session instead of failing the CSRF check once the cookie expires.
        private static readonly TimeSpan Lifetime = AuthenticationConstants.RefreshTokenLifetime;

        // Keeps the current value when the request already has a valid one, so requests in flight
        // with the old header still pass. Only the expiry moves forward.
        public static string Issue(HttpRequest request, HttpResponse response)
        {
            var token = request.Cookies[CookieName];
            if (!IsWellFormed(token))
                token = Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenSizeInBytes));

            response.Cookies.Append(CookieName, token, new CookieOptions
            {
                // The SPA gets the value from the token endpoint's response, since it runs on another
                // subdomain and could not read this cookie anyway.
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.Add(Lifetime),
                Path = "/"
            });

            return token;
        }

        // Hex rather than base64, so the value needs no encoding in a cookie or a header.
        private static bool IsWellFormed([NotNullWhen(true)] string? token) =>
            token is { Length: TokenSizeInBytes * 2 } && token.All(char.IsAsciiHexDigitUpper);
    }
}
