using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Stores;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Stores.Commands
{
    public sealed class RenameStoreCommandHandler(
        IStoreRepository storeRepository,
        IUnitOfWork unitOfWork,
        ILogger<RenameStoreCommandHandler> logger) : IRequestHandler<RenameStoreCommand, Result>
    {
        public async ValueTask<Result> Handle(RenameStoreCommand request, CancellationToken cancellationToken)
        {
            var store = await storeRepository.GetByIdAsync(request.StoreId, cancellationToken);
            if (store is null)
                return Result.Failure(StoreErrors.NotFound);

            var renameResult = store.Rename(request.Name);
            if (renameResult.IsFailure)
                return renameResult;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.StoreRenamed(store.Id, request.ActingUserId);

            return Result.Success();
        }
    }
}
