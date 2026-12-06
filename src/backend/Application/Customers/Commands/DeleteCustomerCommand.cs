using Domain.Common;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed record DeleteCustomerCommand(Guid CustomerId, Guid ActingUserId) : IRequest<Result>;
}
