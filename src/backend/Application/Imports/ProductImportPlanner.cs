using Application.Imports.Csv;
using Domain.Catalog;
using Domain.Stock;

namespace Application.Imports
{
    // One line of the spreadsheet as it would be imported, with every problem found in it.
    public sealed class ImportLine
    {
        public required int LineNumber { get; init; }

        public string? ModelCode { get; set; }

        public string? ProductName { get; set; }

        public string? CategoryName { get; set; }

        public bool IsNewCategory { get; set; }

        public string? Color { get; set; }

        public string? Size { get; set; }

        public string? Sku { get; set; }

        public bool IsSkuGenerated { get; set; }

        public decimal? Price { get; set; }

        public int? Quantity { get; set; }

        public List<string> Errors { get; } = [];

        public bool IsValid => Errors.Count == 0;

        internal bool HasValidModelCode { get; set; }

        // Whether the cell had anything, even a value that couldn't be used.
        internal bool NameGiven { get; set; }

        internal bool CategoryGiven { get; set; }

        internal bool PriceGiven { get; set; }

        internal string? OwnName { get; set; }

        internal string? OwnCategory { get; set; }

        internal decimal? OwnPrice { get; set; }
    }

    // What the store already has, which the lines are checked against.
    public sealed record ImportCatalog(IReadOnlyList<Category> Categories, IReadOnlySet<string> ModelCodesInUse, IReadOnlySet<string> SkusInUse);

    public sealed class ImportPlan(IReadOnlyList<ImportLine> lines, IReadOnlyList<string> newCategories)
    {
        public IReadOnlyList<ImportLine> Lines { get; } = lines;

        // Spelled as in the first line that uses each one.
        public IReadOnlyList<string> NewCategories { get; } = newCategories;

        public bool HasErrors => Lines.Any(line => !line.IsValid);

        // Each model code becomes a product, with one variant per line.
        public IEnumerable<IGrouping<string, ImportLine>> Products =>
            Lines.Where(line => line.IsValid).GroupBy(line => line.ModelCode!);

        public int ProductCount => Products.Count();

        public int VariantCount => Lines.Count(line => line.IsValid);

        public int PieceCount => Lines.Where(line => line.IsValid).Sum(line => line.Quantity ?? 0);

        public int GeneratedSkuCount => Lines.Count(line => line.IsValid && line.IsSkuGenerated);
    }

    // Applies the rules of the product screen to each line, plus what only a file can get wrong:
    // lines of a model that disagree, repeated SKUs and combinations, codes the store already has.
    public static class ProductImportPlanner
    {
        private const string QuantityInvalid = "A quantidade inicial deve ser um número inteiro de 0 a 9.999.";

        // The valid model codes of the file, to ask the store which ones it already has.
        public static IReadOnlyList<string> ModelCodes(CsvTable table, ImportMapping mapping) =>
            table.Rows
                .Select(row => Cell(row, mapping.ModelCode))
                .Select(code => Product.NormalizeModelCode(code))
                .Where(result => result.IsSuccess)
                .Select(result => result.Value)
                .Distinct()
                .ToList();

        public static ImportPlan Build(CsvTable table, ImportMapping mapping, IReadOnlyList<VariationColumns> variationColumns, ImportCatalog catalog)
        {
            var lines = table.Rows
                .Where(row => !IsBlank(row, mapping, variationColumns))
                .Select(row => ReadLine(row, mapping, variationColumns))
                .ToList();

            foreach (var model in lines.Where(line => line.HasValidModelCode).GroupBy(line => line.ModelCode!))
                CheckModel(model.Key, model.ToList(), catalog);

            // Without a valid model code there is no product to share values with; the preview shows
            // what the line itself has.
            foreach (var line in lines.Where(line => !line.HasValidModelCode))
            {
                line.ProductName = line.OwnName;
                line.CategoryName = line.OwnCategory;
                line.Price = line.OwnPrice;
            }

            var newCategories = ResolveCategories(lines, catalog);
            AssignSkus(lines, catalog);

            return new ImportPlan(lines, newCategories);
        }

        private static ImportLine ReadLine(CsvRow row, ImportMapping mapping, IReadOnlyList<VariationColumns> variationColumns)
        {
            var line = new ImportLine { LineNumber = row.LineNumber };

            if (row.HasValuesBeyondHeader)
                line.Errors.Add("Há valores em colunas sem cabeçalho.");

            var modelCode = Cell(row, mapping.ModelCode);
            if (modelCode.Length == 0)
            {
                line.Errors.Add("Informe o código do modelo.");
            }
            else
            {
                var modelCodeResult = Product.NormalizeModelCode(modelCode);
                line.ModelCode = modelCodeResult.IsSuccess ? modelCodeResult.Value : modelCode;
                line.HasValidModelCode = modelCodeResult.IsSuccess;
                if (modelCodeResult.IsFailure)
                    line.Errors.Add(modelCodeResult.Error.Message);
            }

            var name = Collapse(Cell(row, mapping.Name));
            line.NameGiven = name.Length > 0;
            if (name.Length > Product.NameMaxLength)
                line.Errors.Add(ProductErrors.NameTooLong.Message);
            else if (name.Length > 0)
                line.OwnName = name;

            var category = Collapse(Cell(row, mapping.Category));
            line.CategoryGiven = category.Length > 0;
            if (category.Length > Category.NameMaxLength)
                line.Errors.Add(CategoryErrors.NameTooLong.Message);
            else if (category.Length > 0)
                line.OwnCategory = category;

            var price = Cell(row, mapping.Price);
            line.PriceGiven = price.Length > 0;
            if (price.Length > 0)
            {
                if (!ImportValues.TryParsePrice(price, out var parsedPrice))
                    line.Errors.Add("Preço inválido. Use números como 89,90.");
                else if (parsedPrice <= 0 || decimal.Round(parsedPrice, 2) != parsedPrice)
                    line.Errors.Add(ProductErrors.PriceInvalid.Message);
                else if (parsedPrice > Product.MaxPrice)
                    line.Errors.Add(ProductErrors.PriceTooHigh.Message);
                else
                    line.OwnPrice = parsedPrice;
            }

            var (color, size) = mapping.VariationPairs
                ? Variation(row, variationColumns)
                : (Cell(row, mapping.Color), Cell(row, mapping.Size));

            var colorResult = ProductVariant.NormalizeColor(color);
            if (colorResult.IsSuccess)
                line.Color = colorResult.Value;
            else
                line.Errors.Add(colorResult.Error.Message);

            var sizeResult = ProductVariant.NormalizeSize(size);
            if (sizeResult.IsSuccess)
                line.Size = sizeResult.Value;
            else
                line.Errors.Add(sizeResult.Error.Message);

            if (ImportValues.TryParseQuantity(Cell(row, mapping.Quantity), out var quantity) && quantity <= StockMovement.MaxQuantity)
                line.Quantity = quantity;
            else
                line.Errors.Add(QuantityInvalid);

            var sku = Cell(row, mapping.Sku);
            if (sku.Length > 0)
            {
                var skuResult = ProductVariant.NormalizeSku(sku);
                line.Sku = skuResult.IsSuccess ? skuResult.Value : sku;
                if (skuResult.IsFailure)
                    line.Errors.Add(skuResult.Error.Message);
            }

            return line;
        }

        // Name, category and price belong to the product, so the lines of a model may leave them blank
        // after the first one, but can't contradict it.
        private static void CheckModel(string modelCode, List<ImportLine> lines, ImportCatalog catalog)
        {
            Share(lines, line => line.OwnName, line => line.NameGiven, (line, name) => line.ProductName = name,
                $"Falta o nome do produto do modelo {modelCode}.",
                first => $"O nome é diferente do informado na linha {first} para o modelo {modelCode}.");

            Share(lines, line => line.OwnCategory, line => line.CategoryGiven, (line, category) => line.CategoryName = category,
                $"Falta a categoria do modelo {modelCode}.",
                first => $"A categoria é diferente da informada na linha {first} para o modelo {modelCode}.");

            var priceLine = lines.FirstOrDefault(line => line.OwnPrice is not null);
            var priceGiven = lines.Any(line => line.PriceGiven);
            foreach (var line in lines)
            {
                if (priceLine is null)
                {
                    // A price that was written but couldn't be read is already an error on its line.
                    if (!priceGiven)
                        line.Errors.Add($"Falta o preço do modelo {modelCode}.");

                    continue;
                }

                if (line.OwnPrice is { } ownPrice && ownPrice != priceLine.OwnPrice)
                    line.Errors.Add($"O preço é diferente do informado na linha {priceLine.LineNumber} para o modelo {modelCode}. O preço vale para todas as cores e tamanhos do produto.");

                line.Price = priceLine.OwnPrice;
            }

            if (catalog.ModelCodesInUse.Contains(modelCode))
            {
                foreach (var line in lines)
                    line.Errors.Add($"O código {modelCode} já está cadastrado na loja. Novas cores e tamanhos entram pela tela do produto.");
            }

            var combinations = new Dictionary<(string Color, string Size), int>();
            foreach (var line in lines.Where(line => line.Color is not null && line.Size is not null))
            {
                if (combinations.TryGetValue((line.Color!, line.Size!), out var firstLine))
                    line.Errors.Add($"{line.Color} {line.Size} repete a linha {firstLine} do modelo {modelCode}.");
                else
                    combinations[(line.Color!, line.Size!)] = line.LineNumber;
            }
        }

        private static void Share(
            List<ImportLine> lines,
            Func<ImportLine, string?> own,
            Func<ImportLine, bool> given,
            Action<ImportLine, string> set,
            string missing,
            Func<int, string> different)
        {
            var source = lines.FirstOrDefault(line => own(line) is not null);
            var anyGiven = lines.Any(given);
            foreach (var line in lines)
            {
                if (source is null)
                {
                    // A value that was written but couldn't be used is already an error on its line.
                    if (!anyGiven)
                        line.Errors.Add(missing);

                    continue;
                }

                var value = own(source)!;
                if (own(line) is { } ownValue && !string.Equals(ownValue, value, StringComparison.OrdinalIgnoreCase))
                    line.Errors.Add(different(source.LineNumber));

                set(line, value);
            }
        }

        // Categories are matched ignoring case, as their unique index does. A missing one is created on
        // confirmation; an inactive one is refused, as on the product screen.
        private static List<string> ResolveCategories(List<ImportLine> lines, ImportCatalog catalog)
        {
            var newCategories = new List<string>();

            foreach (var line in lines.Where(line => line.CategoryName is not null))
            {
                var existing = catalog.Categories.FirstOrDefault(category =>
                    string.Equals(category.Name, line.CategoryName, StringComparison.OrdinalIgnoreCase));

                if (existing is null)
                {
                    line.IsNewCategory = true;
                    var spelled = newCategories.FirstOrDefault(name => string.Equals(name, line.CategoryName, StringComparison.OrdinalIgnoreCase));
                    if (spelled is null)
                        newCategories.Add(line.CategoryName!);
                    else
                        line.CategoryName = spelled;

                    continue;
                }

                line.CategoryName = existing.Name;
                if (!existing.IsActive)
                    line.Errors.Add($"A categoria {existing.Name} está inativa. Ative a categoria ou use outra.");
            }

            return newCategories;
        }

        private static void AssignSkus(List<ImportLine> lines, ImportCatalog catalog)
        {
            var given = lines.Where(line => line.Sku is not null).ToList();

            foreach (var repeated in given.GroupBy(line => line.Sku!).Where(group => group.Count() > 1))
            {
                var numbers = string.Join(", ", repeated.Select(line => line.LineNumber));
                foreach (var line in repeated)
                    line.Errors.Add($"O SKU {line.Sku} aparece mais de uma vez na planilha (linhas {numbers}).");
            }

            foreach (var line in given.Where(line => catalog.SkusInUse.Contains(line.Sku!)))
                line.Errors.Add(ProductErrors.SkuAlreadyInUse(line.Sku!).Message);

            var taken = new HashSet<string>(catalog.SkusInUse);
            taken.UnionWith(given.Select(line => line.Sku!));

            foreach (var line in lines.Where(line => line.Sku is null && line.HasValidModelCode && line.Color is not null && line.Size is not null))
            {
                var suggestion = SkuSuggestion.For(line.ModelCode!, line.Color!, line.Size!);
                var number = 1;
                while (!taken.Add(SkuSuggestion.Numbered(suggestion, number)))
                    number++;

                line.Sku = SkuSuggestion.Numbered(suggestion, number);
                line.IsSkuGenerated = true;
            }
        }

        // Rows with nothing in the columns that are read, such as a total line or leftover formatting.
        private static bool IsBlank(CsvRow row, ImportMapping mapping, IReadOnlyList<VariationColumns> variationColumns)
        {
            var columns = Enum.GetValues<ImportField>().Select(mapping.ColumnOf).OfType<int>().ToList();
            if (mapping.VariationPairs)
                columns.AddRange(variationColumns.SelectMany(pair => new[] { pair.NameColumn, pair.ValueColumn }));

            return columns.All(column => string.IsNullOrWhiteSpace(row.Cells[column])) && !row.HasValuesBeyondHeader;
        }

        // The pair named "Cor" gives the color and the one named "Tamanho" the size.
        private static (string Color, string Size) Variation(CsvRow row, IReadOnlyList<VariationColumns> variationColumns)
        {
            var color = string.Empty;
            var size = string.Empty;

            foreach (var pair in variationColumns)
            {
                var name = ImportText.NormalizeHeader(row.Cells[pair.NameColumn]);
                var value = row.Cells[pair.ValueColumn].Trim();

                if (name is "cor" or "cores")
                    color = value;
                else if (name is "tamanho" or "tamanhos" or "tam")
                    size = value;
            }

            return (color, size);
        }

        private static string Cell(CsvRow row, int? column) =>
            column is { } index && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

        private static string Collapse(string text) =>
            string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
