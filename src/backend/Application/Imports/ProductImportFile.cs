using Application.Abstractions.Persistence;
using Application.Imports.Csv;
using Domain.Catalog;
using Domain.Common;

namespace Application.Imports
{
    public sealed record PreparedImport(
        CsvTable Table, IReadOnlyList<VariationColumns> VariationColumns, ImportMapping Mapping, IReadOnlyList<ImportField> MissingFields);

    // The steps the preview and the confirmation share, so both read the file the same way.
    internal static class ProductImportFile
    {
        public static Result<PreparedImport> Prepare(string? fileName, byte[]? content, ImportMapping? mapping, ImportOptions options)
        {
            if (content is null || string.IsNullOrWhiteSpace(fileName))
                return Result.Failure<PreparedImport>(ImportErrors.FileMissing);

            if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) || fileName.Length > ProductImport.FileNameMaxLength)
                return Result.Failure<PreparedImport>(ImportErrors.FileNameInvalid);

            if (content.Length > options.MaxFileSizeBytes)
                return Result.Failure<PreparedImport>(ImportErrors.FileTooLarge(options.MaxFileSizeKilobytes));

            if (content.Length == 0)
                return Result.Failure<PreparedImport>(ImportErrors.Empty);

            var tableResult = CsvReader.Read(content, options.MaxLines);
            if (tableResult.IsFailure)
                return Result.Failure<PreparedImport>(tableResult.Error);

            var table = tableResult.Value;
            var variationColumns = VariationColumns.Find(table.Headers);
            var chosenMapping = mapping ?? ImportMapping.Suggest(table.Headers, variationColumns);

            var mappingResult = chosenMapping.Validate(table.Headers.Count, variationColumns);
            if (mappingResult.IsFailure)
                return Result.Failure<PreparedImport>(mappingResult.Error);

            return new PreparedImport(table, variationColumns, chosenMapping, chosenMapping.MissingFields());
        }

        public static async Task<ImportPlan> PlanAsync(
            PreparedImport prepared,
            ICategoryRepository categoryRepository,
            IProductRepository productRepository,
            CancellationToken cancellationToken)
        {
            var categories = await categoryRepository.ListAsync(cancellationToken);
            var modelCodesInUse = await productRepository.FindModelCodesInUseAsync(
                ProductImportPlanner.ModelCodes(prepared.Table, prepared.Mapping), cancellationToken);
            var skusInUse = await productRepository.ListSkusAsync(cancellationToken);

            var catalog = new ImportCatalog(categories, modelCodesInUse.ToHashSet(), skusInUse.ToHashSet());
            return ProductImportPlanner.Build(prepared.Table, prepared.Mapping, prepared.VariationColumns, catalog);
        }
    }
}
