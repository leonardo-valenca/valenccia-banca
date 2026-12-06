using Application.Abstractions.Persistence;
using Application.Products.Responses;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed class CreateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IRequestHandler<CreateProductCommand, Result<ProductResponse>>
    {
        public async ValueTask<Result<ProductResponse>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            var categoryResult = await ProductRules.EnsureCategoryCanBeChosenAsync(categoryRepository, request.CategoryId, cancellationToken);
            if (categoryResult.IsFailure)
                return Result.Failure<ProductResponse>(categoryResult.Error);

            var productResult = Product.Create(request.StoreId, request.CategoryId, request.ModelCode, request.Name, request.Description, request.Price);
            if (productResult.IsFailure)
                return Result.Failure<ProductResponse>(productResult.Error);

            var product = productResult.Value;

            if (await productRepository.ModelCodeExistsAsync(product.ModelCode, cancellationToken))
                return Result.Failure<ProductResponse>(ProductErrors.ModelCodeAlreadyInUse(product.ModelCode));

            var variantsResult = await ProductRules.AddVariantsAsync(
                product, request.Variants, request.ActingUserId, timeProvider.GetUtcNow().UtcDateTime, productRepository, cancellationToken);
            if (variantsResult.IsFailure)
                return Result.Failure<ProductResponse>(variantsResult.Error);

            productRepository.Add(product);
            foreach (var entry in variantsResult.Value)
                stockRepository.Add(entry);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return ProductResponse.From(product);
        }
    }
}
