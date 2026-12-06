using Application.Abstractions.Persistence;
using Application.Common;
using Application.Products.Responses;
using Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // The query filter in AppDbContext limits every query here to the current store.
    internal sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
    {
        public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return dbContext.Products
                .Include(p => p.Variants)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<PagedResponse<ProductListItemResponse>> SearchAsync(ProductSearch search, CancellationToken cancellationToken)
        {
            var products = dbContext.Products.AsNoTracking();

            if (!string.IsNullOrEmpty(search.Text))
            {
                products = products.Where(p =>
                    p.Name.Contains(search.Text) ||
                    p.ModelCode.Contains(search.Text) ||
                    p.Variants.Any(v => v.Sku.Contains(search.Text)));
            }

            if (search.CategoryId is { } categoryId)
                products = products.Where(p => p.CategoryId == categoryId);

            if (search.IsActive is { } isActive)
                products = products.Where(p => p.IsActive == isActive);

            var totalCount = await products.CountAsync(cancellationToken);

            var items = await (
                from product in products
                join category in dbContext.Categories on product.CategoryId equals category.Id
                orderby product.Name, product.Id
                select new ProductListItemResponse(product.Id, product.ModelCode, product.Name, category.Name, product.Price, product.IsActive, product.Variants.Count))
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResponse<ProductListItemResponse>(items, totalCount, search.Page, search.PageSize);
        }

        public Task<bool> ModelCodeExistsAsync(string modelCode, CancellationToken cancellationToken)
        {
            return dbContext.Products.AnyAsync(p => p.ModelCode == modelCode, cancellationToken);
        }

        public async Task<IReadOnlyList<string>> FindModelCodesInUseAsync(IReadOnlyCollection<string> modelCodes, CancellationToken cancellationToken)
        {
            return await dbContext.Products
                .Where(p => modelCodes.Contains(p.ModelCode))
                .Select(p => p.ModelCode)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<string>> ListSkusAsync(CancellationToken cancellationToken)
        {
            return await dbContext.ProductVariants.Select(v => v.Sku).ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<string>> FindSkusInUseAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken)
        {
            return await dbContext.ProductVariants
                .Where(v => skus.Contains(v.Sku))
                .Select(v => v.Sku)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<string>> ListColorsInUseAsync(CancellationToken cancellationToken)
        {
            return await dbContext.ProductVariants.Select(v => v.Color).Distinct().ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<string>> ListSizesInUseAsync(CancellationToken cancellationToken)
        {
            return await dbContext.ProductVariants.Select(v => v.Size).Distinct().ToListAsync(cancellationToken);
        }

        public void Add(Product product)
        {
            dbContext.Products.Add(product);
        }

        public void Remove(Product product)
        {
            dbContext.Products.Remove(product);
        }
    }
}
