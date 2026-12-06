using Application.Customers.Responses;
using Domain.Common;
using Mediator;

namespace Application.Customers.Queries
{
    public sealed record GetCustomerQuery(Guid CustomerId) : IRequest<Result<CustomerResponse>>;
}
