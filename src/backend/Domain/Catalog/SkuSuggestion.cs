using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Domain.Catalog
{
    // The SKU given to a variant registered without one: the model code, a short code for the color
    // and the size, joined by hyphens. The variant grid of the frontend suggests the same values,
    // and nothing keeps the two in sync automatically. The tests of both have the same examples.
    public static partial class SkuSuggestion
    {
        public static string For(string modelCode, string color, string size)
        {
            var colorAndSize = string.Join('-', new[] { ColorCode(color), string.Concat(Words(size)) }.Where(part => part.Length > 0));
            var code = string.Join('-', Words(modelCode));

            if (colorAndSize.Length == 0)
                return Cut(code, ProductVariant.SkuMaxLength);

            // A long model code is shortened, so the SKU always fits.
            var shortCode = Cut(code, ProductVariant.SkuMaxLength - colorAndSize.Length - 1);
            return shortCode.Length == 0 ? colorAndSize : $"{shortCode}-{colorAndSize}";
        }

        // The SKU followed by a counter, for when the plain one is taken. Number 1 is the SKU itself.
        public static string Numbered(string sku, int number)
        {
            if (number <= 1)
                return sku;

            var counter = $"-{number}";
            return Cut(sku, ProductVariant.SkuMaxLength - counter.Length) + counter;
        }

        // Three letters of a single word, or two of the first word and the initial of each other one.
        private static string ColorCode(string color)
        {
            var words = Words(color);

            return words.Length switch
            {
                0 => string.Empty,
                1 => Start(words[0], 3),
                _ => Start(Start(words[0], 2) + string.Concat(words.Skip(1).Select(word => word[0])), 4)
            };
        }

        // Upper case without accents, split on anything that is not a letter or a digit.
        private static string[] Words(string text)
        {
            var withoutAccents = new StringBuilder(text.Length);
            foreach (var character in text.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    withoutAccents.Append(character);
            }

            return NotLetterOrDigit()
                .Split(withoutAccents.ToString().ToUpperInvariant())
                .Where(word => word.Length > 0)
                .ToArray();
        }

        private static string Start(string text, int length) => text.Length <= length ? text : text[..length];

        private static string Cut(string text, int maxLength) =>
            text.Length <= maxLength ? text : text[..maxLength].TrimEnd('-');

        [GeneratedRegex("[^A-Z0-9]+")]
        private static partial Regex NotLetterOrDigit();
    }
}
