using Application.Abstractions.Persistence;
using Application.Sales.Responses;
using Domain.Common;
using Domain.Customers;
using Domain.Sales;
using Mediator;

namespace Application.Sales.Commands
{
    // The sale, its items and the stock movements are saved in one transaction: an item without
    // enough stock, or any other failure, leaves nothing behind.
    public sealed class RegisterSaleCommandHandler(
        ISaleRepository saleRepository,
        IStockRepository stockRepository,
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IRequestHandler<RegisterSaleCommand, Result<SaleResponse>>
    {
        public async ValueTask<Result<SaleResponse>> Handle(RegisterSaleCommand request, CancellationToken cancellationToken)
        {
            return await unitOfWork.ExecuteInTransactionAsync(token => RegisterAsync(request, token), cancellationToken);
        }

        private async Task<Result<SaleResponse>> RegisterAsync(RegisterSaleCommand request, CancellationToken cancellationToken)
        {
            Customer? customer = null;
            if (request.CustomerId is { } customerId)
            {
                customer = await customerRepository.GetByIdAsync(customerId, cancellationToken);
                if (customer is null)
                    return Result.Failure<SaleResponse>(SaleErrors.CustomerNotFound);
            }

            // Every sale and cancellation locks its variants in the same order, so two of them with
            // variants in common wait for each other instead of deadlocking.
            var targets = new Dictionary<Guid, VariantForStockChange>();
            foreach (var variantId in request.Items.Select(item => item.VariantId).Distinct().Order())
            {
                var target = await stockRepository.GetVariantForChangeAsync(variantId, cancellationToken);
                if (target is null)
                    return Result.Failure<SaleResponse>(SaleErrors.ItemNotFound);

                targets[variantId] = target;
            }

            var number = await saleRepository.ReserveNextNumberAsync(request.StoreId, cancellationToken);
            var saleResult = Sale.Start(
                request.StoreId, number, customer, request.PaymentMethod, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime);
            if (saleResult.IsFailure)
                return Result.Failure<SaleResponse>(saleResult.Error);

            var sale = saleResult.Value;
            foreach (var line in request.Items)
            {
                var target = targets[line.VariantId];
                var movementResult = sale.AddItem(target.Product, target.Variant, line.Quantity);
                if (movementResult.IsFailure)
                    return Result.Failure<SaleResponse>(movementResult.Error);

                stockRepository.Add(movementResult.Value);
            }

            saleRepository.Add(sale);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return (await saleRepository.GetDetailsAsync(sale.Id, cancellationToken))!;
        }
    }
}
