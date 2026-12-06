using Application.Abstractions.Persistence;
using Application.Sales.Responses;
using Domain.Catalog;
using Domain.Common;
using Domain.Sales;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Sales.Commands
{
    // Returns the pieces of the sale to the stock and marks it cancelled, in one transaction.
    public sealed class CancelSaleCommandHandler(
        ISaleRepository saleRepository,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<CancelSaleCommandHandler> logger) : IRequestHandler<CancelSaleCommand, Result<SaleResponse>>
    {
        public async ValueTask<Result<SaleResponse>> Handle(CancelSaleCommand request, CancellationToken cancellationToken)
        {
            return await unitOfWork.ExecuteInTransactionAsync(token => CancelAsync(request, token), cancellationToken);
        }

        private async Task<Result<SaleResponse>> CancelAsync(CancelSaleCommand request, CancellationToken cancellationToken)
        {
            var sale = await saleRepository.GetForCancellationAsync(request.SaleId, cancellationToken);
            if (sale is null)
                return Result.Failure<SaleResponse>(SaleErrors.NotFound);

            if (sale.IsCancelled)
                return Result.Failure<SaleResponse>(SaleErrors.AlreadyCancelled);

            // The same order as a sale uses, so the two never deadlock.
            var variants = new List<ProductVariant>(sale.Items.Count);
            foreach (var variantId in sale.Items.Select(item => item.VariantId).Order())
            {
                var target = await stockRepository.GetVariantForChangeAsync(variantId, cancellationToken)
                    ?? throw new InvalidOperationException($"Variant {variantId} of sale {sale.Id} was not found.");

                variants.Add(target.Variant);
            }

            var cancelResult = sale.Cancel(variants, request.Reason, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime);
            if (cancelResult.IsFailure)
                return Result.Failure<SaleResponse>(cancelResult.Error);

            foreach (var movement in cancelResult.Value)
                stockRepository.Add(movement);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.SaleCancelled(sale.Id, request.ActingUserId);
            return (await saleRepository.GetDetailsAsync(sale.Id, cancellationToken))!;
        }
    }
}
