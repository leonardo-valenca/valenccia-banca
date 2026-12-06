using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record CreateProductCommand(
        Guid StoreId,
        Guid ActingUserId,
        Guid CategoryId,
        string ModelCode,
        string Name,
        string? Description,
        decimal Price,
        IReadOnlyList<NewVariant> Variants) : IRequest<Result<ProductResponse>>;
}
