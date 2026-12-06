using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record SetProductActiveCommand(Guid ProductId, bool IsActive) : IRequest<Result>;
}
