using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record UpdateProductCommand(Guid ProductId, Guid CategoryId, string Name, string? Description, decimal Price) : IRequest<Result>;
}
