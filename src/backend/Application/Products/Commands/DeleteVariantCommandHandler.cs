using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Products.Commands
{
    public sealed class DeleteVariantCommandHandler(
        IProductRepository productRepository,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork,
        ILogger<DeleteVariantCommandHandler> logger) : IRequestHandler<DeleteVariantCommand, Result>
    {
        public async ValueTask<Result> Handle(DeleteVariantCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure(ProductErrors.NotFound);

            if (product.Variants.All(variant => variant.Id != request.VariantId))
                return Result.Failure(ProductErrors.VariantNotFound);

            if (await stockRepository.AnyMovementOfAsync([request.VariantId], cancellationToken))
                return Result.Failure(ProductErrors.VariantHasHistory);

            var result = product.RemoveVariant(request.VariantId);
            if (result.IsFailure)
                return result;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.VariantDeleted(request.VariantId, product.Id, request.ActingUserId);
            return Result.Success();
        }
    }
}
