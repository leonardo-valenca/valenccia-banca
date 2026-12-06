using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Customers;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed class SetCustomerActiveCommandHandler(ICustomerRepository customerRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<SetCustomerActiveCommand, Result>
    {
        public async ValueTask<Result> Handle(SetCustomerActiveCommand request, CancellationToken cancellationToken)
        {
            var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
            if (customer is null)
                return Result.Failure(CustomerErrors.NotFound);

            var result = customer.SetActive(request.IsActive);
            if (result.IsFailure)
                return result;

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
}
