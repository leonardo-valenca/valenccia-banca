using Application.Abstractions.Persistence;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Commands
{
    public sealed class SetProductActiveCommandHandler(IProductRepository productRepository, IUnitOfWork unitOfWork)
        : IRequestHandler<SetProductActiveCommand, Result>
    {
        public async ValueTask<Result> Handle(SetProductActiveCommand request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure(ProductErrors.NotFound);

            product.SetActive(request.IsActive);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
