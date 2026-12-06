using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Stores;
using Domain.Users;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Stores.Commands
{
    public sealed class ProvisionStoreCommandHandler(
        IStoreRepository storeRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<ProvisionStoreCommandHandler> logger) : IRequestHandler<ProvisionStoreCommand, Result<ProvisionedStore>>
    {
        public async ValueTask<Result<ProvisionedStore>> Handle(ProvisionStoreCommand request, CancellationToken cancellationToken)
        {
            var emailResult = Email.Create(request.AdministratorEmail);
            if (emailResult.IsFailure)
                return Result.Failure<ProvisionedStore>(emailResult.Error);

            var storeResult = Store.Create(request.StoreName);
            if (storeResult.IsFailure)
                return Result.Failure<ProvisionedStore>(storeResult.Error);

            var store = storeResult.Value;

            var administratorResult = User.Create(store.Id, request.AdministratorName, emailResult.Value, UserRole.Administrator);
            if (administratorResult.IsFailure)
                return Result.Failure<ProvisionedStore>(administratorResult.Error);

            var administrator = administratorResult.Value;

            // A store without its administrator would be unreachable, so both are saved or neither is.
            var result = await unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
            {
                storeRepository.Add(store);
                await unitOfWork.SaveChangesAsync(transactionToken);

                var created = await userRepository.CreateAsync(administrator, request.AdministratorPassword, transactionToken);

                return created.IsSuccess
                    ? Result.Success(new ProvisionedStore(store.Id, administrator.Id))
                    : Result.Failure<ProvisionedStore>(created.Error);
            }, cancellationToken);

            if (result.IsSuccess)
                logger.StoreProvisioned(store.Id, administrator.Id);

            return result;
        }
    }
}
