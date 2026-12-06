using Application.Abstractions.Persistence;
using Application.Stock.Responses;
using Domain.Common;
using Domain.Stock;
using Mediator;

namespace Application.Stock.Commands
{
    public sealed class RecordStockEntryCommandHandler(IStockRepository stockRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        : IRequestHandler<RecordStockEntryCommand, Result<StockChangeResponse>>
    {
        public async ValueTask<Result<StockChangeResponse>> Handle(RecordStockEntryCommand request, CancellationToken cancellationToken)
        {
            return await StockChange.RecordAsync(stockRepository, unitOfWork, request.VariantId, target =>
            {
                // Adjustments stay allowed, so leftover pieces of an inactive item can be written off.
                if (!target.Variant.IsActive || !target.Product.IsActive)
                    return Result.Failure<StockMovement>(StockErrors.EntryForInactiveItem);

                return StockMovement.RecordEntry(target.Variant, request.Quantity, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime);
            }, cancellationToken);
        }
    }
}
