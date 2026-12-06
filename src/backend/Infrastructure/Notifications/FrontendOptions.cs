using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Notifications
{
    public sealed class FrontendOptions
    {
        public const string SectionName = "Frontend";

        // Configured rather than taken from the request: a link built from the Host header would let
        // anyone who sends a forged header receive a reset link pointing at their own site.
        [Required]
        [Url]
        public string BaseUrl { get; init; } = string.Empty;
    }
}
