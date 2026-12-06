using Domain.Catalog;

namespace Application.Products.Responses
{
    public sealed record ProductVariantResponse(Guid Id, string Color, string Size, string Sku, bool IsActive, int StockQuantity);

    public sealed record ProductResponse(
        Guid Id,
        Guid CategoryId,
        string ModelCode,
        string Name,
        string? Description,
        decimal Price,
        bool IsActive,
        DateTime CreatedAtUtc,
        IReadOnlyList<ProductVariantResponse> Variants)
    {
        public static ProductResponse From(Product product) =>
            new(
                product.Id,
                product.CategoryId,
                product.ModelCode,
                product.Name,
                product.Description,
                product.Price,
                product.IsActive,
                product.CreatedAtUtc,
                VariantOrder.Sort(product.Variants, variant => variant.Color, variant => variant.Size)
                    .Select(variant => new ProductVariantResponse(
                        variant.Id, variant.Color, variant.Size, variant.Sku, variant.IsActive, variant.StockQuantity))
                    .ToList());
    }
}
