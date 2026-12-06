using Application.Sales.Responses;
using Domain.Common;
using Domain.Sales;
using Mediator;

namespace Application.Sales.Commands
{
    // Only what was sold and how many. Prices come from the catalog.
    public sealed record SaleLine(Guid VariantId, int Quantity);

    public sealed record RegisterSaleCommand(
        Guid StoreId,
        Guid ActingUserId,
        Guid? CustomerId,
        PaymentMethod? PaymentMethod,
        IReadOnlyList<SaleLine> Items) : IRequest<Result<SaleResponse>>;
}
