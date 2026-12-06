using Application.Abstractions.Persistence;
using Application.Products.Responses;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed class AddVariantsCommandHandler(
        IProductRepository productRepository,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IRequestHandler<AddVariantsCommand, Result<ProductResponse>>
    {
        public async ValueTask<Result<ProductResponse>> Handle(AddVariantsCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure<ProductResponse>(ProductErrors.NotFound);

            var variantsResult = await ProductRules.AddVariantsAsync(
                product, request.Variants, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime, productRepository, cancellationToken);
            if (variantsResult.IsFailure)
                return Result.Failure<ProductResponse>(variantsResult.Error);

            foreach (var entry in variantsResult.Value)
                stockRepository.Add(entry);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return ProductResponse.From(product);
        }
    }
}
