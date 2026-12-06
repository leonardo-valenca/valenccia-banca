namespace Application.Products.Commands
{
    // A variant sent without a SKU gets one from the model code, the color and the size.
    // A positive initial stock is saved as a stock entry by the user creating the variant.
    public sealed record NewVariant(string Color, string Size, string? Sku = null, int InitialStock = 0);
}
