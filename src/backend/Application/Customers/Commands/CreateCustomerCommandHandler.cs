using Application.Abstractions.Persistence;
using Application.Customers.Responses;
using Domain.Common;
using Domain.Customers;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed class CreateCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IRequestHandler<CreateCustomerCommand, Result<CustomerResponse>>
    {
        public async ValueTask<Result<CustomerResponse>> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
        {
            var customerResult = Customer.Create(
                request.StoreId,
                request.Name,
                request.Phone,
                request.Email,
                request.PreferredChannel,
                request.AcceptsCommercialContact,
                request.ActingUserId,
                timeProvider.GetUtcNow().UtcDateTime);
            if (customerResult.IsFailure)
                return Result.Failure<CustomerResponse>(customerResult.Error);

            customerRepository.Add(customerResult.Value);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return (await customerRepository.GetDetailsAsync(customerResult.Value.Id, cancellationToken))!;
        }
    }
}
