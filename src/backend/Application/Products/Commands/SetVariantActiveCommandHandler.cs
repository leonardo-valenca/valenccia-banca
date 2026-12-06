using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed class SetVariantActiveCommandHandler(IProductRepository productRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<SetVariantActiveCommand, Result>
    {
        public async ValueTask<Result> Handle(SetVariantActiveCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure(ProductErrors.NotFound);

            var result = product.SetVariantActive(request.VariantId, request.IsActive);
            if (result.IsFailure)
                return result;

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
}
