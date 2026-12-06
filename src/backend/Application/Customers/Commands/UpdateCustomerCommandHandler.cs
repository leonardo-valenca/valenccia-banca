using Application.Abstractions.Persistence;
using Application.Customers.Responses;
using Domain.Common;
using Domain.Customers;
using Mediator;

namespace Application.Customers.Commands
{
    public sealed class UpdateCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IRequestHandler<UpdateCustomerCommand, Result<CustomerResponse>>
    {
        public async ValueTask<Result<CustomerResponse>> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
        {
            var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
            if (customer is null)
                return Result.Failure<CustomerResponse>(CustomerErrors.NotFound);

            var updateResult = customer.Update(
                request.Name,
                request.Phone,
                request.Email,
                request.PreferredChannel,
                request.AcceptsCommercialContact,
                request.ActingUserId,
                timeProvider.GetUtcNow().UtcDateTime);
            if (updateResult.IsFailure)
                return Result.Failure<CustomerResponse>(updateResult.Error);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return (await customerRepository.GetDetailsAsync(customer.Id, cancellationToken))!;
        }
    }
}
