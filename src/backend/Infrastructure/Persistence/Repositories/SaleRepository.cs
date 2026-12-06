using System.Globalization;
using Application.Abstractions.Persistence;
using Application.Common;
using Application.Overview.Responses;
using Application.Products;
using Application.Sales.Responses;
using Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // The query filter in AppDbContext limits every query here to the current store.
    internal sealed class SaleRepository(AppDbContext dbContext) : ISaleRepository
    {
        private static readonly StringComparer NameComparer = StringComparer.Create(new CultureInfo("pt-BR"), ignoreCase: true);

        public Task<int> ReserveNextNumberAsync(Guid storeId, CancellationToken cancellationToken)
        {
            // UPDLOCK with HOLDLOCK locks the store's range of the (StoreId, Number) index until the
            // transaction ends, so a second sale waits here and then reads the number the first one
            // saved. Plain SQL skips the query filter, hence the explicit store.
            return dbContext.Database
                .SqlQuery<int>($"SELECT ISNULL(MAX([Number]), 0) + 1 AS [Value] FROM [Sales] WITH (UPDLOCK, HOLDLOCK) WHERE [StoreId] = {storeId}")
                .SingleAsync(cancellationToken);
        }

        public Task<Sale?> GetForCancellationAsync(Guid saleId, CancellationToken cancellationToken)
        {
            return dbContext.Sales
                .FromSql($"SELECT * FROM [Sales] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {saleId}")
                .Include(sale => sale.Items)
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<SaleResponse?> GetDetailsAsync(Guid saleId, CancellationToken cancellationToken)
        {
            var header = await (
                from sale in dbContext.Sales.AsNoTracking()
                join seller in dbContext.Users on sale.CreatedByUserId equals seller.Id
                join customer in dbContext.Customers on sale.CustomerId equals (Guid?)customer.Id into customers
                from customer in customers.DefaultIfEmpty()
                join canceller in dbContext.Users on sale.CancelledByUserId equals (Guid?)canceller.Id into cancellers
                from canceller in cancellers.DefaultIfEmpty()
                where sale.Id == saleId
                select new
                {
                    sale.Id,
                    sale.Number,
                    sale.CreatedAtUtc,
                    sale.CustomerId,
                    CustomerName = customer == null ? null : customer.Name,
                    OperatorName = seller.Name,
                    sale.PaymentMethod,
                    sale.Total,
                    sale.CancelledAtUtc,
                    CancelledByName = canceller == null ? null : canceller.Name,
                    sale.CancellationReason
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (header is null)
                return null;

            var items = await (
                from item in dbContext.SaleItems.AsNoTracking()
                join variant in dbContext.ProductVariants on item.VariantId equals variant.Id
                join product in dbContext.Products on variant.ProductId equals product.Id
                where item.SaleId == saleId
                select new SaleItemResponse(
                    variant.Id,
                    product.Id,
                    product.Name,
                    product.ModelCode,
                    variant.Color,
                    variant.Size,
                    variant.Sku,
                    item.Quantity,
                    item.UnitPrice,
                    item.UnitPrice * item.Quantity))
                .ToListAsync(cancellationToken);

            // By product name, then each product's variants as the catalog lists them.
            var orderedItems = items
                .GroupBy(item => item.ProductId)
                .OrderBy(group => group.First().ProductName, NameComparer)
                .SelectMany(group => VariantOrder.Sort(group, item => item.Color, item => item.Size))
                .ToList();

            var cancellation = header.CancelledAtUtc is { } cancelledAtUtc
                ? new SaleCancellationResponse(cancelledAtUtc, header.CancelledByName!, header.CancellationReason!)
                : null;

            return new SaleResponse(
                header.Id,
                header.Number,
                header.CreatedAtUtc,
                header.CustomerId,
                header.CustomerName,
                header.OperatorName,
                header.PaymentMethod,
                header.Total,
                orderedItems,
                cancellation);
        }

        public async Task<PagedResponse<SaleListItemResponse>> SearchAsync(SaleSearch search, CancellationToken cancellationToken)
        {
            var rows =
                from sale in dbContext.Sales.AsNoTracking()
                join seller in dbContext.Users on sale.CreatedByUserId equals seller.Id
                join customer in dbContext.Customers on sale.CustomerId equals (Guid?)customer.Id into customers
                from customer in customers.DefaultIfEmpty()
                select new { Sale = sale, OperatorName = seller.Name, CustomerName = customer == null ? null : customer.Name };

            if (!string.IsNullOrEmpty(search.Text))
            {
                var text = search.Text;
                rows = int.TryParse(text, out var number)
                    ? rows.Where(row => row.Sale.Number == number || row.CustomerName!.Contains(text))
                    : rows.Where(row => row.CustomerName!.Contains(text));
            }

            if (search.CustomerId is { } customerId)
                rows = rows.Where(row => row.Sale.CustomerId == customerId);

            if (search.FromUtc is { } fromUtc)
                rows = rows.Where(row => row.Sale.CreatedAtUtc >= fromUtc);

            if (search.ToUtc is { } toUtc)
                rows = rows.Where(row => row.Sale.CreatedAtUtc < toUtc);

            var totalCount = await rows.CountAsync(cancellationToken);

            var items = await rows
                .OrderByDescending(row => row.Sale.CreatedAtUtc)
                .ThenByDescending(row => row.Sale.Number)
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .Select(row => new SaleListItemResponse(
                    row.Sale.Id,
                    row.Sale.Number,
                    row.Sale.CreatedAtUtc,
                    row.Sale.CustomerId,
                    row.CustomerName,
                    row.OperatorName,
                    row.Sale.PaymentMethod,
                    row.Sale.Items.Sum(item => item.Quantity),
                    row.Sale.Total,
                    row.Sale.CancelledAtUtc != null))
                .ToListAsync(cancellationToken);

            return new PagedResponse<SaleListItemResponse>(items, totalCount, search.Page, search.PageSize);
        }

        public async Task<SalesPeriodResponse> SummarizeAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
        {
            var sales = CompletedSalesBetween(fromUtc, toUtc);

            var totals = await sales
                .GroupBy(sale => 1)
                .Select(group => new { SaleCount = group.Count(), Total = group.Sum(sale => sale.Total) })
                .SingleOrDefaultAsync(cancellationToken);

            if (totals is null)
                return new SalesPeriodResponse(0, 0, 0m);

            var pieceCount = await sales.SelectMany(sale => sale.Items).SumAsync(item => item.Quantity, cancellationToken);

            return new SalesPeriodResponse(totals.SaleCount, pieceCount, totals.Total);
        }

        public async Task<IReadOnlyList<BestSellingVariantResponse>> GetBestSellingVariantsAsync(
            DateTime fromUtc, DateTime toUtc, int count, CancellationToken cancellationToken)
        {
            var soldByVariant =
                from sale in CompletedSalesBetween(fromUtc, toUtc)
                from item in sale.Items
                group item by item.VariantId into variantItems
                select new { VariantId = variantItems.Key, Quantity = variantItems.Sum(item => item.Quantity) };

            return await (
                from sold in soldByVariant
                join variant in dbContext.ProductVariants on sold.VariantId equals variant.Id
                join product in dbContext.Products on variant.ProductId equals product.Id
                orderby sold.Quantity descending, product.Name, variant.Color, variant.Size
                select new BestSellingVariantResponse(
                    variant.Id, product.Id, product.Name, variant.Color, variant.Size, variant.Sku, sold.Quantity))
                .Take(count)
                .ToListAsync(cancellationToken);
        }

        public Task<bool> AnyForCustomerAsync(Guid customerId, CancellationToken cancellationToken)
        {
            return dbContext.Sales.AnyAsync(sale => sale.CustomerId == customerId, cancellationToken);
        }

        public void Add(Sale sale)
        {
            dbContext.Sales.Add(sale);
        }

        private IQueryable<Sale> CompletedSalesBetween(DateTime fromUtc, DateTime toUtc)
        {
            return dbContext.Sales
                .AsNoTracking()
                .Where(sale => sale.CancelledAtUtc == null && sale.CreatedAtUtc >= fromUtc && sale.CreatedAtUtc < toUtc);
        }
    }
}
