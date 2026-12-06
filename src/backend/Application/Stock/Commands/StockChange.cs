using Application.Abstractions.Persistence;
using Application.Stock.Responses;
using Domain.Catalog;
using Domain.Common;
using Domain.Stock;

namespace Application.Stock.Commands
{
    // Loads the variant locked, applies the movement and saves both in one transaction, so two
    // movements of the same variant can never both pass the check against a negative balance.
    internal static class StockChange
    {
        public static Task<Result<StockChangeResponse>> RecordAsync(
            IStockRepository stockRepository,
            IUnitOfWork unitOfWork,
            Guid variantId,
            Func<VariantForStockChange, Result<StockMovement>> record,
            CancellationToken cancellationToken)
        {
            return unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var target = await stockRepository.GetVariantForChangeAsync(variantId, token);
                if (target is null)
                    return Result.Failure<StockChangeResponse>(ProductErrors.VariantNotFound);

                var movementResult = record(target);
                if (movementResult.IsFailure)
                    return Result.Failure<StockChangeResponse>(movementResult.Error);

                var movement = movementResult.Value;
                stockRepository.Add(movement);
                await unitOfWork.SaveChangesAsync(token);

                return Result.Success(new StockChangeResponse(movement.Id, movement.VariantId, movement.BalanceAfter));
            }, cancellationToken);
        }
    }
}
