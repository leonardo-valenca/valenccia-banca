using System.Globalization;

namespace Application.Imports
{
    // How spreadsheet cells are read. The import screen states the same rules to the user.
    public static class ImportValues
    {
        // "89,90", "89.90", "1.234,56", "1,234.56" and "R$ 89,90". When both separators appear, the
        // last one is the decimal separator. A single dot followed by exactly three digits, as in
        // "1.234", is read as a thousands separator, the way Brazilian spreadsheets write it.
        public static bool TryParsePrice(string text, out decimal price)
        {
            price = 0;
            // Spreadsheets often put a non breaking space between "R$" and the number.
            var value = text.Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(" ", string.Empty)
                .Replace(" ", string.Empty);

            if (value.Length == 0 || value.Any(character => !char.IsAsciiDigit(character) && character is not ('.' or ',')))
                return false;

            var lastComma = value.LastIndexOf(',');
            var lastDot = value.LastIndexOf('.');
            var dots = value.Count(character => character == '.');
            var commas = value.Count(character => character == ',');

            string normalized;
            if (lastComma >= 0 && lastDot >= 0)
            {
                var decimalSeparator = lastComma > lastDot ? ',' : '.';
                var thousandsSeparator = decimalSeparator == ',' ? '.' : ',';
                if (value.Count(character => character == decimalSeparator) > 1)
                    return false;

                normalized = value.Replace(thousandsSeparator.ToString(), string.Empty).Replace(',', '.');
            }
            else if (commas > 0)
            {
                if (commas > 1)
                    return false;

                normalized = value.Replace(',', '.');
            }
            else if (dots > 1 || (dots == 1 && value.Length - lastDot - 1 == 3))
            {
                normalized = value.Replace(".", string.Empty);
            }
            else
            {
                normalized = value;
            }

            return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price);
        }

        // Digits only. An empty cell means no initial stock.
        public static bool TryParseQuantity(string text, out int quantity)
        {
            quantity = 0;
            if (text.Length == 0)
                return true;

            return text.All(char.IsAsciiDigit) && text.Length <= 9 && int.TryParse(text, CultureInfo.InvariantCulture, out quantity);
        }
    }
}
