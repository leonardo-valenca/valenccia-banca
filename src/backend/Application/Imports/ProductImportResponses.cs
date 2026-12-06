namespace Application.Imports
{
    public sealed record ImportLineResponse(
        int LineNumber,
        string? ModelCode,
        string? ProductName,
        string? CategoryName,
        bool IsNewCategory,
        string? Color,
        string? Size,
        string? Sku,
        bool IsSkuGenerated,
        decimal? Price,
        int? Quantity,
        IReadOnlyList<string> Errors)
    {
        public static ImportLineResponse From(ImportLine line) =>
            new(line.LineNumber, line.ModelCode, line.ProductName, line.CategoryName, line.IsNewCategory, line.Color, line.Size,
                line.Sku, line.IsSkuGenerated, line.Price, line.Quantity, line.Errors);
    }

    // The counts cover the lines without errors.
    public sealed record ImportSummaryResponse(
        int LineCount,
        int ValidLineCount,
        int ErrorLineCount,
        int ProductCount,
        int VariantCount,
        int PieceCount,
        int GeneratedSkuCount,
        IReadOnlyList<string> NewCategories)
    {
        public static ImportSummaryResponse From(ImportPlan plan) =>
            new(plan.Lines.Count, plan.VariantCount, plan.Lines.Count - plan.VariantCount, plan.ProductCount,
                plan.VariantCount, plan.PieceCount, plan.GeneratedSkuCount, plan.NewCategories);
    }

    // Lines and Summary are empty while a required field has no column.
    public sealed record ProductImportPreviewResponse(
        string FileName,
        string Encoding,
        string Delimiter,
        IReadOnlyList<string> Headers,
        bool VariationPairsAvailable,
        ImportMapping Mapping,
        IReadOnlyList<ImportField> MissingFields,
        IReadOnlyList<ImportLineResponse> Lines,
        ImportSummaryResponse? Summary);

    public sealed record ProductImportResultResponse(
        Guid ImportId, int ProductCount, int VariantCount, int PieceCount, IReadOnlyList<string> NewCategories);
}
