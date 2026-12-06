using Domain.Common;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed record AnonymizeCustomerCommand(Guid CustomerId, Guid ActingUserId) : IRequest<Result>;
}
