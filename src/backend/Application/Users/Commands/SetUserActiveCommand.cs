using Domain.Common;
using Mediator;

namespace Application.Users.Commands
{
    public sealed record SetUserActiveCommand(Guid StoreId, Guid ActingUserId, Guid UserId, bool IsActive) : IRequest<Result>;
}
