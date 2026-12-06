using Application.Stock.Responses;
using Domain.Common;
using Mediator;

namespace Application.Stock.Commands
{
    public sealed record RecordStockEntryCommand(Guid VariantId, int Quantity, Guid ActingUserId) : IRequest<Result<StockChangeResponse>>;
}
