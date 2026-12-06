using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record DeleteProductCommand(Guid ProductId, Guid ActingUserId) : IRequest<Result>;
}
