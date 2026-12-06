using Application.Authentication;

namespace Infrastructure.Notifications
{
    internal static class PasswordResetLink
    {
        public const int LifetimeHours = 2;

        // The values go in the fragment, which browsers never send to a server, so the token stays
        // out of access logs and Referer headers. Both are made of URL safe characters only.
        public static string Build(string baseUrl, PasswordResetToken token) =>
            $"{baseUrl.TrimEnd('/')}/redefinir-senha#id={token.UserId}&token={token.Value}";
    }
}
