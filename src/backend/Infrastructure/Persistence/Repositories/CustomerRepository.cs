using Application.Abstractions.Persistence;
using Application.Common;
using Application.Customers.Responses;
using Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // The query filter in AppDbContext limits every query here to the current store.
    internal sealed class CustomerRepository(AppDbContext dbContext) : ICustomerRepository
    {
        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return dbContext.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public async Task<CustomerResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken)
        {
            var details = await (
                from customer in dbContext.Customers.AsNoTracking()
                join user in dbContext.Users on customer.CommercialContactRecordedByUserId equals user.Id
                where customer.Id == id
                select new { Customer = customer, RecordedByName = user.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (details is null)
                return null;

            var purchases = await PurchasesByCustomer()
                .Where(purchase => purchase.CustomerId == id)
                .Select(purchase => new CustomerPurchasesResponse(purchase.Count, purchase.Total, purchase.LastAtUtc))
                .FirstOrDefaultAsync(cancellationToken);

            var saved = details.Customer;
            return new CustomerResponse(
                saved.Id,
                saved.Name,
                saved.Phone,
                saved.Email,
                saved.PreferredChannel,
                saved.AcceptsCommercialContact,
                saved.CommercialContactRecordedAtUtc,
                details.RecordedByName,
                saved.IsActive,
                saved.IsAnonymized,
                saved.CreatedAtUtc,
                purchases ?? new CustomerPurchasesResponse(0, 0, null));
        }

        public async Task<PagedResponse<InactiveCustomerResponse>> SearchInactiveAsync(InactiveCustomerSearch search, CancellationToken cancellationToken)
        {
            var rows =
                from customer in dbContext.Customers.AsNoTracking()
                join purchases in PurchasesByCustomer() on (Guid?)customer.Id equals purchases.CustomerId
                where customer.IsActive && purchases.LastAtUtc < search.BeforeUtc
                select new
                {
                    Customer = customer,
                    LastPurchaseAtUtc = purchases.LastAtUtc,
                    PurchaseCount = purchases.Count,
                    PurchaseTotal = purchases.Total
                };

            if (search.OnlyAcceptingContact)
                rows = rows.Where(row => row.Customer.AcceptsCommercialContact);

            var totalCount = await rows.CountAsync(cancellationToken);

            var items = await rows
                .OrderBy(row => row.LastPurchaseAtUtc)
                .ThenBy(row => row.Customer.Name)
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .Select(row => new InactiveCustomerResponse(
                    row.Customer.Id,
                    row.Customer.Name,
                    row.Customer.AcceptsCommercialContact ? row.Customer.Phone : null,
                    row.Customer.AcceptsCommercialContact ? row.Customer.Email : null,
                    row.Customer.AcceptsCommercialContact ? row.Customer.PreferredChannel : null,
                    row.Customer.AcceptsCommercialContact,
                    row.LastPurchaseAtUtc,
                    row.PurchaseCount,
                    row.PurchaseTotal))
                .ToListAsync(cancellationToken);

            return new PagedResponse<InactiveCustomerResponse>(items, totalCount, search.Page, search.PageSize);
        }

        public async Task<PagedResponse<CustomerListItemResponse>> SearchAsync(CustomerSearch search, CancellationToken cancellationToken)
        {
            var customers = dbContext.Customers.AsNoTracking();

            if (!string.IsNullOrEmpty(search.Text))
            {
                var text = search.Text;
                var digits = new string(text.Where(char.IsAsciiDigit).ToArray());
                var looksLikePhone = digits.Length > 0 && text.All(character => char.IsAsciiDigit(character) || " ().+-".Contains(character));

                customers = looksLikePhone
                    ? customers.Where(c => c.Name.Contains(text) || c.Email!.Contains(text) || c.Phone!.Contains(digits))
                    : customers.Where(c => c.Name.Contains(text) || c.Email!.Contains(text));
            }

            if (search.IsActive is { } isActive)
                customers = customers.Where(c => c.IsActive == isActive);

            var totalCount = await customers.CountAsync(cancellationToken);

            var items = await customers
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Skip((search.Page - 1) * search.PageSize)
                .Take(search.PageSize)
                .Select(c => new CustomerListItemResponse(
                    c.Id, c.Name, c.Phone, c.Email, c.AcceptsCommercialContact, c.IsActive, c.AnonymizedAtUtc != null))
                .ToListAsync(cancellationToken);

            return new PagedResponse<CustomerListItemResponse>(items, totalCount, search.Page, search.PageSize);
        }

        // One row per customer who bought, counting only sales that weren't cancelled.
        private IQueryable<CustomerPurchases> PurchasesByCustomer() =>
            from sale in dbContext.Sales
            where sale.CustomerId != null && sale.CancelledAtUtc == null
            group sale by sale.CustomerId into purchases
            select new CustomerPurchases
            {
                CustomerId = purchases.Key,
                Count = purchases.Count(),
                Total = purchases.Sum(sale => sale.Total),
                LastAtUtc = purchases.Max(sale => sale.CreatedAtUtc)
            };

        public void Add(Customer customer)
        {
            dbContext.Customers.Add(customer);
        }

        public void Remove(Customer customer)
        {
            dbContext.Customers.Remove(customer);
        }

        // Set through properties rather than a constructor, so EF can keep composing queries on it.
        private sealed class CustomerPurchases
        {
            public Guid? CustomerId { get; init; }

            public int Count { get; init; }

            public decimal Total { get; init; }

            public DateTime LastAtUtc { get; init; }
        }
    }
}
