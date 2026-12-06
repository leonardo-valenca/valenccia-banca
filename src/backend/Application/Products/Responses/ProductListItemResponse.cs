namespace Application.Products.Responses
{
    public sealed record ProductListItemResponse(Guid Id, string ModelCode, string Name, string CategoryName, decimal Price, bool IsActive, int VariantCount);
}
