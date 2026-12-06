using Domain.Common;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed record SetCustomerActiveCommand(Guid CustomerId, bool IsActive) : IRequest<Result>;
}
