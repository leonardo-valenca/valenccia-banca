using System.Globalization;
using System.Text;
using Domain.Common;

namespace Application.Imports
{
    public enum ImportField
    {
        ModelCode,
        Name,
        Category,
        Color,
        Size,
        Sku,
        Price,
        Quantity
    }

    // A Nuvemshop export keeps each variant attribute in a pair of columns, "Nome da variação 1" with
    // "Cor" and "Valor da variação 1" with "Preto". Taken from Nuvemshop's documentation, not yet
    // tried against a real export.
    public sealed record VariationColumns(int NameColumn, int ValueColumn)
    {
        private const int MaxPairs = 3;

        public static IReadOnlyList<VariationColumns> Find(IReadOnlyList<string> headers)
        {
            var normalized = headers.Select(ImportText.NormalizeHeader).ToList();
            var pairs = new List<VariationColumns>();

            for (var pair = 1; pair <= MaxPairs; pair++)
            {
                var nameColumn = normalized.IndexOf($"nome da variacao {pair}");
                var valueColumn = normalized.IndexOf($"valor da variacao {pair}");
                if (nameColumn >= 0 && valueColumn >= 0)
                    pairs.Add(new VariationColumns(nameColumn, valueColumn));
            }

            return pairs;
        }
    }

    // The column of the file each field comes from, by position. With VariationPairs, color and
    // size come from the Nuvemshop variation columns instead of columns of their own.
    public sealed record ImportMapping(
        int? ModelCode,
        int? Name,
        int? Category,
        int? Color,
        int? Size,
        int? Sku,
        int? Price,
        int? Quantity,
        bool VariationPairs = false)
    {
        private static readonly Dictionary<ImportField, string[]> HeaderNames = new()
        {
            [ImportField.ModelCode] = ["codigo do modelo", "codigo modelo", "modelo", "codigo", "referencia", "ref", "identificador url", "identificador"],
            [ImportField.Name] = ["nome", "nome do produto", "produto"],
            [ImportField.Category] = ["categoria", "categorias"],
            [ImportField.Color] = ["cor", "cores"],
            [ImportField.Size] = ["tamanho", "tamanhos", "tam"],
            [ImportField.Sku] = ["sku", "codigo sku"],
            [ImportField.Price] = ["preco", "preco de venda", "preco unitario", "valor", "valor de venda"],
            [ImportField.Quantity] = ["quantidade inicial", "quantidade", "qtd", "qtde", "estoque", "estoque inicial", "saldo", "saldo inicial"]
        };

        // Matches each field to the first header that has one of its usual names, ignoring case and accents.
        public static ImportMapping Suggest(IReadOnlyList<string> headers, IReadOnlyList<VariationColumns> variationColumns)
        {
            var normalized = headers.Select(ImportText.NormalizeHeader).ToList();

            int? Find(ImportField field)
            {
                foreach (var name in HeaderNames[field])
                {
                    var index = normalized.IndexOf(name);
                    if (index >= 0)
                        return index;
                }

                return null;
            }

            var color = Find(ImportField.Color);
            var size = Find(ImportField.Size);
            var useVariationPairs = color is null && size is null && variationColumns.Count > 0;

            return new ImportMapping(
                Find(ImportField.ModelCode),
                Find(ImportField.Name),
                Find(ImportField.Category),
                useVariationPairs ? null : color,
                useVariationPairs ? null : size,
                Find(ImportField.Sku),
                Find(ImportField.Price),
                Find(ImportField.Quantity),
                useVariationPairs);
        }

        public int? ColumnOf(ImportField field) => field switch
        {
            ImportField.ModelCode => ModelCode,
            ImportField.Name => Name,
            ImportField.Category => Category,
            ImportField.Color => VariationPairs ? null : Color,
            ImportField.Size => VariationPairs ? null : Size,
            ImportField.Sku => Sku,
            ImportField.Price => Price,
            ImportField.Quantity => Quantity,
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };

        // SKU and quantity may be left out: SKUs are generated and the quantity starts at zero.
        public IReadOnlyList<ImportField> MissingFields()
        {
            var required = new List<ImportField> { ImportField.ModelCode, ImportField.Name, ImportField.Category, ImportField.Price };
            if (!VariationPairs)
                required.AddRange([ImportField.Color, ImportField.Size]);

            return required.Where(field => ColumnOf(field) is null).ToList();
        }

        public Result Validate(int columnCount, IReadOnlyList<VariationColumns> variationColumns)
        {
            if (VariationPairs && variationColumns.Count == 0)
                return Result.Failure(ImportErrors.MappingInvalid);

            var columns = Enum.GetValues<ImportField>()
                .Select(ColumnOf)
                .OfType<int>()
                .ToList();

            if (columns.Any(column => column < 0 || column >= columnCount))
                return Result.Failure(ImportErrors.MappingInvalid);

            if (columns.Distinct().Count() != columns.Count)
                return Result.Failure(ImportErrors.MappingRepeated);

            return Result.Success();
        }
    }

    internal static class ImportText
    {
        // "Código do Modelo" and "codigo do modelo" become the same text, and so do "Tam." and "tam".
        public static string NormalizeHeader(string header)
        {
            var withoutAccents = new StringBuilder(header.Length);
            foreach (var character in header.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    withoutAccents.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
            }

            return string.Join(' ', withoutAccents.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
