namespace Application.Products.Responses
{
    // Colors and sizes the store already uses, offered when building a new grid.
    public sealed record VariantValuesResponse(IReadOnlyList<string> Colors, IReadOnlyList<string> Sizes);
}
