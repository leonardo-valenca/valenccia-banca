using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Customers;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Customers.Commands
{
    public sealed class AnonymizeCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<AnonymizeCustomerCommandHandler> logger) : IRequestHandler<AnonymizeCustomerCommand, Result>
    {
        public async ValueTask<Result> Handle(AnonymizeCustomerCommand request, CancellationToken cancellationToken)
        {
            var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
            if (customer is null)
                return Result.Failure(CustomerErrors.NotFound);

            var result = customer.Anonymize(request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime);
            if (result.IsFailure)
                return result;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.CustomerAnonymized(customer.Id, request.ActingUserId);
            return Result.Success();
        }
    }
}
