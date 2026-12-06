using System.Security.Cryptography;
using System.Text;

namespace Api.Authentication
{
    // Double submit check for state changing endpoints. SameSite=Strict already keeps the cookies
    // off cross site requests in current browsers; this covers the ones that don't honor it, since
    // another origin can read neither the cookie nor the token endpoint's answer, and CORS refuses
    // the custom header from any origin but the SPA's.
    public sealed class CsrfEndpointFilter : IEndpointFilter
    {
        public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var request = context.HttpContext.Request;

            var cookieValue = request.Cookies[CsrfCookie.CookieName];
            var headerValue = request.Headers[CsrfCookie.HeaderName].ToString();

            if (string.IsNullOrEmpty(cookieValue) || string.IsNullOrEmpty(headerValue) ||
                !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cookieValue), Encoding.UTF8.GetBytes(headerValue)))
            {
                return ValueTask.FromResult<object?>(Results.StatusCode(StatusCodes.Status403Forbidden));
            }

            return next(context);
        }
    }
}
