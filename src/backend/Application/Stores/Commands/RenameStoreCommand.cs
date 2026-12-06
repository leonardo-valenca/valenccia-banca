using Domain.Common;
using Mediator;

namespace Application.Stores.Commands
{
    public sealed record RenameStoreCommand(Guid StoreId, Guid ActingUserId, string Name) : IRequest<Result>;
}
