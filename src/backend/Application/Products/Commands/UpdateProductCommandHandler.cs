using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed class UpdateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork) : IRequestHandler<UpdateProductCommand, Result>
    {
        public async ValueTask<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure(ProductErrors.NotFound);

            // A product may stay in a category that was inactivated after it was put there.
            if (request.CategoryId != product.CategoryId)
            {
                var categoryResult = await ProductRules.EnsureCategoryCanBeChosenAsync(categoryRepository, request.CategoryId, cancellationToken);
                if (categoryResult.IsFailure)
                    return categoryResult;
            }

            var updateResult = product.Update(request.CategoryId, request.Name, request.Description, request.Price);
            if (updateResult.IsFailure)
                return updateResult;

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
}
