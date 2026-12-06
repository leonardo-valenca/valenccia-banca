using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Customers;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Customers.Commands
{
    public sealed class DeleteCustomerCommandHandler(
        ICustomerRepository customerRepository,
        ISaleRepository saleRepository,
        IUnitOfWork unitOfWork,
        ILogger<DeleteCustomerCommandHandler> logger) : IRequestHandler<DeleteCustomerCommand, Result>
    {
        public async ValueTask<Result> Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
        {
            var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
            if (customer is null)
                return Result.Failure(CustomerErrors.NotFound);

            if (await saleRepository.AnyForCustomerAsync(customer.Id, cancellationToken))
                return Result.Failure(CustomerErrors.HasSales);

            customerRepository.Remove(customer);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.CustomerDeleted(customer.Id, request.ActingUserId);
            return Result.Success();
        }
    }
}
