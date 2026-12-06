using Application.Abstractions.Persistence;
using Application.Sales.Responses;
using Domain.Common;
using Domain.Sales;
using Mediator;

namespace Application.Sales.Queries
{
    public sealed class GetSaleQueryHandler(ISaleRepository saleRepository)
        : IRequestHandler<GetSaleQuery, Result<SaleResponse>>
    {
        public async ValueTask<Result<SaleResponse>> Handle(GetSaleQuery request, CancellationToken cancellationToken)
        {
            var sale = await saleRepository.GetDetailsAsync(request.SaleId, cancellationToken);
            if (sale is null)
                return Result.Failure<SaleResponse>(SaleErrors.NotFound);

            return sale;
        }
    }
}
