using Application.Abstractions.Persistence;
using Application.Stock.Responses;
using Domain.Common;
using Domain.Stock;
using Mediator;

namespace Application.Stock.Commands
{
    public sealed class RecordStockAdjustmentCommandHandler(IStockRepository stockRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        : IRequestHandler<RecordStockAdjustmentCommand, Result<StockChangeResponse>>
    {
        public async ValueTask<Result<StockChangeResponse>> Handle(RecordStockAdjustmentCommand request, CancellationToken cancellationToken)
        {
            return await StockChange.RecordAsync(stockRepository, unitOfWork, request.VariantId, target =>
                StockMovement.RecordAdjustment(
                    target.Variant, request.Quantity, request.Reason, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime),
                cancellationToken);
        }
    }
}
