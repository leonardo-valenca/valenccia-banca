using Application.Common;
using Application.Overview.Responses;
using Application.Sales.Responses;
using Domain.Sales;

namespace Application.Abstractions.Persistence
{
    // Text matches the sale number or the customer's name. FromUtc is inclusive and ToUtc exclusive.
    public sealed record SaleSearch(string? Text, Guid? CustomerId, DateTime? FromUtc, DateTime? ToUtc, int Page, int PageSize);

    // Scoped to the store of the signed in user: sales of other stores are never returned.
    public interface ISaleRepository
    {
        // The number the next sale of the store gets. The numbers stay reserved until the transaction
        // ends, so two sales registered at the same time never get the same one. Call it in a transaction.
        Task<int> ReserveNextNumberAsync(Guid storeId, CancellationToken cancellationToken);

        // With its items, locked until the transaction ends, so a sale is cancelled only once.
        Task<Sale?> GetForCancellationAsync(Guid saleId, CancellationToken cancellationToken);

        Task<SaleResponse?> GetDetailsAsync(Guid saleId, CancellationToken cancellationToken);

        // Newest first.
        Task<PagedResponse<SaleListItemResponse>> SearchAsync(SaleSearch search, CancellationToken cancellationToken);

        // Both leave out cancelled sales. FromUtc is inclusive and ToUtc exclusive.
        Task<SalesPeriodResponse> SummarizeAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

        // Most pieces sold first.
        Task<IReadOnlyList<BestSellingVariantResponse>> GetBestSellingVariantsAsync(
            DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken);

        Task<bool> AnyForCustomerAsync(Guid customerId, CancellationToken cancellationToken);

        void Add(Sale sale);
    }
}
