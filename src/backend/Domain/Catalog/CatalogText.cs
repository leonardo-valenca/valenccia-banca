using System.Text.RegularExpressions;

namespace Domain.Catalog
{
    internal static partial class CatalogText
    {
        // Trims and turns any run of whitespace into a single space, so "Azul  marinho" and
        // "Azul marinho" are the same value.
        public static string Collapse(string? value) =>
            value is null ? string.Empty : Whitespace().Replace(value.Trim(), " ");

        // The format shared by SKUs and model codes: upper case letters without accents and digits,
        // in groups separated by single hyphens.
        public static bool IsCode(string value) => Code().IsMatch(value);

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();

        [GeneratedRegex("^[A-Z0-9]+(-[A-Z0-9]+)*$")]
        private static partial Regex Code();
    }
}
