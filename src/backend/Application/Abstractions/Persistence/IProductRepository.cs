using Application.Common;
using Application.Products.Responses;
using Domain.Catalog;

namespace Application.Abstractions.Persistence
{
    // Text matches the product name, its model code or any of its SKUs.
    public sealed record ProductSearch(string? Text, Guid? CategoryId, bool? IsActive, int Page, int PageSize);

    // Scoped to the store of the signed in user: products of other stores are never returned.
    public interface IProductRepository
    {
        // Includes the variants.
        Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        Task<PagedResponse<ProductListItemResponse>> SearchAsync(ProductSearch search, CancellationToken cancellationToken);

        Task<bool> ModelCodeExistsAsync(string modelCode, CancellationToken cancellationToken);

        // The given model codes that some product of the store already uses.
        Task<IReadOnlyList<string>> FindModelCodesInUseAsync(IReadOnlyCollection<string> modelCodes, CancellationToken cancellationToken);

        // Every SKU of the store. A store's catalog is small enough to check a whole spreadsheet against it in memory.
        Task<IReadOnlyList<string>> ListSkusAsync(CancellationToken cancellationToken);

        // The given SKUs that some saved variant of the store already uses.
        Task<IReadOnlyList<string>> FindSkusInUseAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken);

        Task<IReadOnlyList<string>> ListColorsInUseAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<string>> ListSizesInUseAsync(CancellationToken cancellationToken);

        void Add(Product product);

        // Deletes the variants along with the product.
        void Remove(Product product);
    }
}
