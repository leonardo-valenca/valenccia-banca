using Domain.Stock;

namespace Application.Stock.Responses
{
    public sealed record StockVariantResponse(Guid Id, string Color, string Size, string Sku, bool IsActive, int StockQuantity);

    public sealed record StockProductResponse(
        Guid Id, string ModelCode, string Name, string CategoryName, decimal Price, bool IsActive, IReadOnlyList<StockVariantResponse> Variants);

    public sealed record StockMovementResponse(
        Guid Id,
        Guid VariantId,
        string ProductName,
        string Color,
        string Size,
        string Sku,
        StockMovementType Type,
        int Quantity,
        int BalanceAfter,
        string? Reason,
        Guid? SaleId,
        int? SaleNumber,
        string? ImportFileName,
        string CreatedByName,
        DateTime CreatedAtUtc);

    // What a recorded entry or adjustment left, so the screen updates the balance it shows.
    public sealed record StockChangeResponse(Guid MovementId, Guid VariantId, int StockQuantity);
}
