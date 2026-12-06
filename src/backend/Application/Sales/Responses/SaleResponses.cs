using Domain.Sales;

namespace Application.Sales.Responses
{
    public sealed record SaleListItemResponse(
        Guid Id,
        int Number,
        DateTime CreatedAtUtc,
        Guid? CustomerId,
        string? CustomerName,
        string OperatorName,
        PaymentMethod PaymentMethod,
        int PieceCount,
        decimal Total,
        bool IsCancelled);

    public sealed record SaleItemResponse(
        Guid VariantId,
        Guid ProductId,
        string ProductName,
        string ModelCode,
        string Color,
        string Size,
        string Sku,
        int Quantity,
        decimal UnitPrice,
        decimal Subtotal);

    public sealed record SaleCancellationResponse(DateTime CancelledAtUtc, string CancelledByName, string Reason);

    public sealed record SaleResponse(
        Guid Id,
        int Number,
        DateTime CreatedAtUtc,
        Guid? CustomerId,
        string? CustomerName,
        string OperatorName,
        PaymentMethod PaymentMethod,
        decimal Total,
        IReadOnlyList<SaleItemResponse> Items,
        SaleCancellationResponse? Cancellation);
}
