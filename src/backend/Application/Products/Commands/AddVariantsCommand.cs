using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed record AddVariantsCommand(Guid ProductId, IReadOnlyList<NewVariant> Variants, Guid ActingUserId) : IRequest<Result<ProductResponse>>;
}
