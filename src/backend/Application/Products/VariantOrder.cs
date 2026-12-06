using System.Globalization;

namespace Application.Products
{
    // Variants are listed by color, then from the smallest size up.
    public static class VariantOrder
    {
        private static readonly StringComparer ColorComparer = StringComparer.Create(new CultureInfo("pt-BR"), ignoreCase: true);

        public static List<T> Sort<T>(IEnumerable<T> variants, Func<T, string> color, Func<T, string> size) =>
            variants
                .OrderBy(color, ColorComparer)
                .ThenBy(variant => SizeOrder.Key(size(variant)))
                .ToList();
    }
}
