using Application.Sales.Responses;
using Domain.Common;
using Mediator;

namespace Application.Sales.Commands
{
    public sealed record CancelSaleCommand(Guid SaleId, string? Reason, Guid ActingUserId) : IRequest<Result<SaleResponse>>;
}
