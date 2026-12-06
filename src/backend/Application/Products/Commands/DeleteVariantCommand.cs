using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record DeleteVariantCommand(Guid ProductId, Guid VariantId, Guid ActingUserId) : IRequest<Result>;
}
