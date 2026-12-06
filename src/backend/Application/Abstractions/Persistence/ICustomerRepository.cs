using Application.Common;
using Application.Customers.Responses;
using Domain.Customers;

namespace Application.Abstractions.Persistence
{
    // Text matches the name or the email. Text typed like a phone, such as "(51) 9999", also matches
    // the digits of the phone.
    public sealed record CustomerSearch(string? Text, bool? IsActive, int Page, int PageSize);

    // Active customers whose last sale that wasn't cancelled happened before BeforeUtc. Customers who
    // never bought are left out.
    public sealed record InactiveCustomerSearch(DateTime BeforeUtc, bool OnlyAcceptingContact, int Page, int PageSize);

    // Scoped to the store of the signed in user: customers of other stores are never returned.
    public interface ICustomerRepository
    {
        Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        // With the name of the user who recorded the commercial contact choice and a summary of the purchases.
        Task<CustomerResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

        // Those who went longest without buying first.
        Task<PagedResponse<InactiveCustomerResponse>> SearchInactiveAsync(InactiveCustomerSearch search, CancellationToken cancellationToken);

        Task<PagedResponse<CustomerListItemResponse>> SearchAsync(CustomerSearch search, CancellationToken cancellationToken);

        void Add(Customer customer);

        void Remove(Customer customer);
    }
}
