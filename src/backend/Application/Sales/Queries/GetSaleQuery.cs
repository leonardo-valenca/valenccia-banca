using Application.Sales.Responses;
using Domain.Common;
using Mediator;

namespace Application.Sales.Queries
{
    public sealed record GetSaleQuery(Guid SaleId) : IRequest<Result<SaleResponse>>;
}
