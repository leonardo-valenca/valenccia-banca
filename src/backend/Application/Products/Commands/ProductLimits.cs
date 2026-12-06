namespace Application.Products.Commands
{
    internal static class ProductLimits
    {
        // Bounds the work of one request. A grid of 10 colors by 10 sizes still fits.
        public const int MaxVariantsPerRequest = 100;
    }
}
