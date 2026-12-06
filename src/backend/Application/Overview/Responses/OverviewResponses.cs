namespace Application.Overview.Responses
{
    // Cancelled sales are left out of every figure.
    public sealed record SalesPeriodResponse(int SaleCount, int PieceCount, decimal Total);

    public sealed record BestSellingVariantResponse(
        Guid VariantId, Guid ProductId, string ProductName, string Color, string Size, string Sku, int Quantity);

    public sealed record LowStockVariantResponse(
        Guid VariantId, Guid ProductId, string ProductName, string Color, string Size, string Sku, int StockQuantity);

    public sealed record StockOverviewResponse(
        int VariantCount,
        int PieceCount,
        int OutOfStockCount,
        int LowStockThreshold,
        int LowStockCount,
        IReadOnlyList<LowStockVariantResponse> LowStockVariants);

    public sealed record OverviewResponse(
        SalesPeriodResponse Today,
        SalesPeriodResponse Last7Days,
        SalesPeriodResponse Last30Days,
        IReadOnlyList<BestSellingVariantResponse> BestSellingVariants,
        StockOverviewResponse Stock);
}
