using Application.Common;
using Application.Overview.Responses;
using Application.Stock.Responses;
using Domain.Catalog;
using Domain.Stock;

namespace Application.Abstractions.Persistence
{
    // Text matches the product name, the model code or the SKU. A name or model code match brings every
    // variant of the product, a SKU match only the variants with that SKU. LowStock keeps the variants a
    // sale can take whose balance is below the store's low stock threshold.
    public sealed record StockSearch(string? Text, Guid? CategoryId, bool? IsActive, bool LowStock, int Page, int PageSize);

    // FromUtc is inclusive and ToUtc exclusive.
    public sealed record StockMovementSearch(
        Guid? VariantId, string? Text, StockMovementType? Type, DateTime? FromUtc, DateTime? ToUtc, int Page, int PageSize);

    public sealed record VariantForStockChange(ProductVariant Variant, Product Product);

    // Counts only the variants a sale can take: active, of an active product. Low stock means a balance
    // below the store's threshold, and the list brings the lowest balances first.
    public sealed record StockSummary(
        int VariantCount, int PieceCount, int OutOfStockCount, int LowStockCount, IReadOnlyList<LowStockVariantResponse> LowStockVariants);

    // Scoped to the store of the signed in user.
    public interface IStockRepository
    {
        // Locks the variant until the transaction ends, so movements of the same variant run one
        // after the other and each sees the balance the previous one left. Call it in a transaction.
        Task<VariantForStockChange?> GetVariantForChangeAsync(Guid variantId, CancellationToken cancellationToken);

        Task<bool> AnyMovementOfAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken);

        // Paged by product, each with the variants that match. Variants come unsorted.
        Task<PagedResponse<StockProductResponse>> SearchBalancesAsync(StockSearch search, CancellationToken cancellationToken);

        Task<StockSummary> SummarizeAsync(int lowStockListSize, CancellationToken cancellationToken);

        // Newest first.
        Task<PagedResponse<StockMovementResponse>> SearchMovementsAsync(StockMovementSearch search, CancellationToken cancellationToken);

        void Add(StockMovement movement);
    }
}
