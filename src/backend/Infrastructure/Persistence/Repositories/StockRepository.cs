using Application.Abstractions.Persistence;
using Application.Common;
using Application.Overview.Responses;
using Application.Stock.Responses;
using Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // The query filter in AppDbContext limits every query here to the current store.
    internal sealed class StockRepository(AppDbContext dbContext) : IStockRepository
    {
        public async Task<VariantForStockChange?> GetVariantForChangeAsync(Guid variantId, CancellationToken cancellationToken)
        {
            // UPDLOCK keeps the row locked until the transaction ends, so a second movement of the
            // same variant waits here and then reads the balance the first one saved. EF applies the
            // store filter on top of this SQL.
            var variant = await dbContext.ProductVariants
                .FromSql($"SELECT * FROM [ProductVariants] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {variantId}")
                .SingleOrDefaultAsync(cancellationToken);

            if (variant is null)
                return null;

            var product = await dbContext.Products.SingleAsync(product => product.Id == variant.ProductId, cancellationToken);

            return new VariantForStockChange(variant, product);
        }

        public Task<bool> AnyMovementOfAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken)
        {
            return dbContext.StockMovements.AnyAsync(movement => variantIds.Contains(movement.VariantId), cancellationToken);
        }

        public async Task<PagedResponse<StockProductResponse>> SearchBalancesAsync(StockSearch search, CancellationToken cancellationToken)
        {
            var rows =
                from variant in dbContext.ProductVariants.AsNoTracking()
                join product in dbContext.Products on variant.ProductId equals product.Id
                select new { Variant = variant, Product = product };

            if (!string.IsNullOrEmpty(search.Text))
            {
                rows = rows.Where(row =>
                    row.Product.Name.Contains(search.Text) ||
                    row.Product.ModelCode.Contains(search.Text) ||
                    row.Variant.Sku.Contains(search.Text));
            }

            if (search.CategoryId is { } categoryId)
                rows = rows.Where(row => row.Product.CategoryId == categoryId);

            if (search.IsActive == true)
                rows = rows.Where(row => row.Product.IsActive && row.Variant.IsActive);
            else if (search.IsActive == false)
                rows = rows.Where(row => !row.Product.IsActive || !row.Variant.IsActive);

            if (search.LowStock)
            {
                rows = rows.Where(row =>
                    row.Product.IsActive &&
                    row.Variant.IsActive &&
                    row.Variant.StockQuantity < dbContext.Stores
                        .Where(store => store.Id == row.Variant.StoreId)
                        .Select(store => store.LowStockThreshold)
                        .First());
            }

            var matchingProductIds = rows.Select(row => row.Product.Id).Distinct();
            var totalCount = await matchingProductIds.CountAsync(cancellationToken);

            var products = await (
                from product in dbContext.Products
                join category in dbContext.Categories on product.CategoryId equals category.Id
                where matchingProductIds.Contains(product.Id)
                orderby product.Name, product.Id
                select new { product.Id, product.ModelCode, product.Name, CategoryName = category.Name, product.Price, product.IsActive })
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .ToListAsync(cancellationToken);

            var pageProductIds = products.Select(product => product.Id).ToList();

            var variants = await rows
                .Where(row => pageProductIds.Contains(row.Product.Id))
                .Select(row => new
                {
                    row.Variant.ProductId,
                    Response = new StockVariantResponse(
                        row.Variant.Id, row.Variant.Color, row.Variant.Size, row.Variant.Sku, row.Variant.IsActive, row.Variant.StockQuantity)
                })
                .ToListAsync(cancellationToken);

            var variantsByProduct = variants.ToLookup(variant => variant.ProductId, variant => variant.Response);

            var items = products
                .Select(product => new StockProductResponse(
                    product.Id,
                    product.ModelCode,
                    product.Name,
                    product.CategoryName,
                    product.Price,
                    product.IsActive,
                    variantsByProduct[product.Id].ToList()))
                .ToList();

            return new PagedResponse<StockProductResponse>(items, totalCount, search.Page, search.PageSize);
        }

        public async Task<StockSummary> SummarizeAsync(int lowStockListSize, CancellationToken cancellationToken)
        {
            var sellable =
                from variant in dbContext.ProductVariants.AsNoTracking()
                join product in dbContext.Products on variant.ProductId equals product.Id
                join store in dbContext.Stores on variant.StoreId equals store.Id
                where variant.IsActive && product.IsActive
                select new { Variant = variant, ProductName = product.Name, store.LowStockThreshold };

            var totals = await sellable
                .GroupBy(row => 1)
                .Select(group => new
                {
                    VariantCount = group.Count(),
                    PieceCount = group.Sum(row => row.Variant.StockQuantity),
                    OutOfStockCount = group.Count(row => row.Variant.StockQuantity == 0),
                    LowStockCount = group.Count(row => row.Variant.StockQuantity < row.LowStockThreshold)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (totals is null)
                return new StockSummary(0, 0, 0, 0, []);

            var lowStockVariants = await sellable
                .Where(row => row.Variant.StockQuantity < row.LowStockThreshold)
                .OrderBy(row => row.Variant.StockQuantity)
                .ThenBy(row => row.ProductName)
                .ThenBy(row => row.Variant.Color)
                .ThenBy(row => row.Variant.Size)
                .Take(lowStockListSize)
                .Select(row => new LowStockVariantResponse(
                    row.Variant.Id,
                    row.Variant.ProductId,
                    row.ProductName,
                    row.Variant.Color,
                    row.Variant.Size,
                    row.Variant.Sku,
                    row.Variant.StockQuantity))
                .ToListAsync(cancellationToken);

            return new StockSummary(totals.VariantCount, totals.PieceCount, totals.OutOfStockCount, totals.LowStockCount, lowStockVariants);
        }

        public async Task<PagedResponse<StockMovementResponse>> SearchMovementsAsync(StockMovementSearch search, CancellationToken cancellationToken)
        {
            var rows =
                from movement in dbContext.StockMovements.AsNoTracking()
                join variant in dbContext.ProductVariants on movement.VariantId equals variant.Id
                join product in dbContext.Products on variant.ProductId equals product.Id
                join user in dbContext.Users on movement.CreatedByUserId equals user.Id
                join sale in dbContext.Sales on movement.SaleId equals sale.Id into sales
                from sale in sales.DefaultIfEmpty()
                join import in dbContext.ProductImports on movement.ImportId equals import.Id into imports
                from import in imports.DefaultIfEmpty()
                select new
                {
                    Movement = movement,
                    Variant = variant,
                    ProductName = product.Name,
                    UserName = user.Name,
                    SaleNumber = sale == null ? (int?)null : sale.Number,
                    ImportFileName = import == null ? null : import.FileName
                };

            if (search.VariantId is { } variantId)
                rows = rows.Where(row => row.Movement.VariantId == variantId);

            if (!string.IsNullOrEmpty(search.Text))
                rows = rows.Where(row => row.ProductName.Contains(search.Text) || row.Variant.Sku.Contains(search.Text));

            if (search.Type is { } type)
                rows = rows.Where(row => row.Movement.Type == type);

            if (search.FromUtc is { } fromUtc)
                rows = rows.Where(row => row.Movement.CreatedAtUtc >= fromUtc);

            if (search.ToUtc is { } toUtc)
                rows = rows.Where(row => row.Movement.CreatedAtUtc < toUtc);

            var totalCount = await rows.CountAsync(cancellationToken);

            var items = await rows
                .OrderByDescending(row => row.Movement.CreatedAtUtc)
                .ThenByDescending(row => row.Movement.Id)
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .Select(row => new StockMovementResponse(
                    row.Movement.Id,
                    row.Movement.VariantId,
                    row.ProductName,
                    row.Variant.Color,
                    row.Variant.Size,
                    row.Variant.Sku,
                    row.Movement.Type,
                    row.Movement.Quantity,
                    row.Movement.BalanceAfter,
                    row.Movement.Reason,
                    row.Movement.SaleId,
                    row.SaleNumber,
                    row.ImportFileName,
                    row.UserName,
                    row.Movement.CreatedAtUtc))
                .ToListAsync(cancellationToken);

            return new PagedResponse<StockMovementResponse>(items, totalCount, search.Page, search.PageSize);
        }

        public void Add(StockMovement movement)
        {
            dbContext.StockMovements.Add(movement);
        }
    }
}
