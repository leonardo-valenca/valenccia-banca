using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    public sealed record GetProductQuery(Guid ProductId) : IRequest<Result<ProductResponse>>;
}
