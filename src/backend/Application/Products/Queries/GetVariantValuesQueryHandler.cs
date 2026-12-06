using System.Globalization;
using Application.Abstractions.Persistence;
using Application.Products.Responses;
using Domain.Common;
using Mediator;

namespace Application.Products.Queries
{
    public sealed class GetVariantValuesQueryHandler(IProductRepository productRepository)
        : IRequestHandler<GetVariantValuesQuery, Result<VariantValuesResponse>>
    {
        private static readonly StringComparer ColorComparer = StringComparer.Create(new CultureInfo("pt-BR"), ignoreCase: true);

        public async ValueTask<Result<VariantValuesResponse>> Handle(GetVariantValuesQuery request, CancellationToken cancellationToken)
        {
            var colors = await productRepository.ListColorsInUseAsync(cancellationToken);
            var sizes = await productRepository.ListSizesInUseAsync(cancellationToken);

            return new VariantValuesResponse(
                colors.Order(ColorComparer).ToList(),
                sizes.OrderBy(SizeOrder.Key).ToList());
        }
    }
}
