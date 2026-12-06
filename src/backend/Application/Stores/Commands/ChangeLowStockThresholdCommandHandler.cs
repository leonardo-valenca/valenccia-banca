using Application.Abstractions.Persistence;
using Domain.Common;
using Domain.Stores;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Stores.Commands
{
    public sealed class ChangeLowStockThresholdCommandHandler(
        IStoreRepository storeRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChangeLowStockThresholdCommandHandler> logger) : IRequestHandler<ChangeLowStockThresholdCommand, Result>
    {
        public async ValueTask<Result> Handle(ChangeLowStockThresholdCommand request, CancellationToken cancellationToken)
        {
            var store = await storeRepository.GetByIdAsync(request.StoreId, cancellationToken);
            if (store is null)
                return Result.Failure(StoreErrors.NotFound);

            var changeResult = store.ChangeLowStockThreshold(request.LowStockThreshold);
            if (changeResult.IsFailure)
                return changeResult;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LowStockThresholdChanged(store.Id, store.LowStockThreshold, request.ActingUserId);

            return Result.Success();
        }
    }
}
