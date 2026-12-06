using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace Infrastructure.Notifications
{
    public sealed class SmtpOptions
    {
        public const string SectionName = "Smtp";

        [Required]
        public string Host { get; init; } = string.Empty;

        [Range(1, 65535)]
        public int Port { get; init; } = 465;

        // SslOnConnect (port 465) and StartTls (port 587) both refuse to send unencrypted.
        // None is only accepted in Development, for a local test server.
        public SecureSocketOptions Security { get; init; } = SecureSocketOptions.SslOnConnect;

        public string? Username { get; init; }

        public string? Password { get; init; }

        [Required]
        [EmailAddress]
        public string FromAddress { get; init; } = string.Empty;

        [Required]
        public string FromName { get; init; } = "Valenccia";
    }
}
