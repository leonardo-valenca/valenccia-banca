using Domain.Common;
using Mediator;

namespace Application.Stores.Commands
{
    public sealed record ChangeLowStockThresholdCommand(Guid StoreId, Guid ActingUserId, int LowStockThreshold) : IRequest<Result>;
}
