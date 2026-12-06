using Application.Abstractions.Persistence;
using Application.Products.Responses;
using Domain.Catalog;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    public sealed class GetProductQueryHandler(IProductRepository productRepository)
        : IRequestHandler<GetProductQuery, Result<ProductResponse>>
    {
        public async ValueTask<Result<ProductResponse>> Handle(GetProductQuery request, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product is null)
                return Result.Failure<ProductResponse>(ProductErrors.NotFound);

            return ProductResponse.From(product);
        }
    }
}
