using Application.Stock.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stock.Commands
{
    // A positive quantity adds to the balance and a negative one takes from it.
    public sealed record RecordStockAdjustmentCommand(Guid VariantId, int Quantity, string? Reason, Guid ActingUserId)
        : IRequest<Result<StockChangeResponse>>;
}
