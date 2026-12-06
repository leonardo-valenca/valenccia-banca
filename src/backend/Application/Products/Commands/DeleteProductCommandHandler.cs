using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Products.Commands
{
    public sealed class DeleteProductCommandHandler(
        IProductRepository productRepository,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork,
        ILogger<DeleteProductCommandHandler> logger) : IRequestHandler<DeleteProductCommand, Result>
    {
        public async ValueTask<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure(ProductErrors.NotFound);

            var variantIds = product.Variants.Select(variant => variant.Id).ToList();
            if (variantIds.Count > 0 && await stockRepository.AnyMovementOfAsync(variantIds, cancellationToken))
                return Result.Failure(ProductErrors.HasHistory);

            productRepository.Remove(product);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.ProductDeleted(product.Id, request.ActingUserId);
            return Result.Success();
        }
    }
}
