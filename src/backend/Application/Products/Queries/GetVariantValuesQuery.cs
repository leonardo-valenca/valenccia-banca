using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    public sealed record GetVariantValuesQuery : IRequest<Result<VariantValuesResponse>>;
}
