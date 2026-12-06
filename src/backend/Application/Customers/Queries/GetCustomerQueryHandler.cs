using Application.Abstractions.Persistence;
using Application.Customers.Responses;
using Domain.Common;
using Domain.Customers;
using Mediator;

namespace Application.Customers.Queries
{
    public sealed class GetCustomerQueryHandler(ICustomerRepository customerRepository)
        : IRequestHandler<GetCustomerQuery, Result<CustomerResponse>>
    {
        public async ValueTask<Result<CustomerResponse>> Handle(GetCustomerQuery request, CancellationToken cancellationToken)
        {
            var customer = await customerRepository.GetDetailsAsync(request.CustomerId, cancellationToken);
            if (customer is null)
                return Result.Failure<CustomerResponse>(CustomerErrors.NotFound);

            return customer;
        }
    }
}
