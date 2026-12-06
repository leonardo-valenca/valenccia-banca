using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record SetVariantActiveCommand(Guid ProductId, Guid VariantId, bool IsActive) : IRequest<Result>;
}
