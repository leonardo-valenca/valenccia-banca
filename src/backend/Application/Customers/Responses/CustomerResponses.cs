using Domain.Customers;

namespace Application.Customers.Responses
{
    public sealed record CustomerListItemResponse(
        Guid Id,
        string Name,
        string? Phone,
        string? Email,
        bool AcceptsCommercialContact,
        bool IsActive,
        bool IsAnonymized);

    public sealed record CustomerResponse(
        Guid Id,
        string Name,
        string? Phone,
        string? Email,
        ContactChannel? PreferredChannel,
        bool AcceptsCommercialContact,
        DateTime CommercialContactRecordedAtUtc,
        string CommercialContactRecordedByName,
        bool IsActive,
        bool IsAnonymized,
        DateTime CreatedAtUtc,
        CustomerPurchasesResponse Purchases);

    // Cancelled sales are left out.
    public sealed record CustomerPurchasesResponse(int Count, decimal Total, DateTime? LastAtUtc);

    // The phone, the email and the preferred channel are left out when the customer doesn't accept
    // commercial contact, since this list is meant for contacting customers.
    public sealed record InactiveCustomerResponse(
        Guid Id,
        string Name,
        string? Phone,
        string? Email,
        ContactChannel? PreferredChannel,
        bool AcceptsCommercialContact,
        DateTime LastPurchaseAtUtc,
        int PurchaseCount,
        decimal PurchaseTotal);
}
