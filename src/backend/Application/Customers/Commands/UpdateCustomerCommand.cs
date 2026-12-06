using Application.Customers.Responses;
using Domain.Common;
using Domain.Customers;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed record UpdateCustomerCommand(
        Guid CustomerId,
        Guid ActingUserId,
        string Name,
        string? Phone,
        string? Email,
        ContactChannel? PreferredChannel,
        bool AcceptsCommercialContact) : IRequest<Result<CustomerResponse>>;
}
