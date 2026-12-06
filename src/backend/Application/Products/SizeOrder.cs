using System.Globalization;

namespace Application.Products
{
    // Orders sizes as a store reads them: letter sizes from the smallest up, then numeric sizes in
    // ascending order, then anything else alphabetically.
    public static class SizeOrder
    {
        private static readonly string[] LetterSizes = ["PP", "P", "M", "G", "GG", "XG", "XGG", "EG", "EGG"];

        public static (int Group, int Rank, decimal Number, string Text) Key(string size)
        {
            var rank = Array.IndexOf(LetterSizes, size);
            if (rank >= 0)
                return (0, rank, 0, size);

            if (decimal.TryParse(size, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                return (1, 0, number, size);

            return (2, 0, 0, size);
        }
    }
}
