using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Products.Responses;
using Application.Stock.Responses;

namespace Api.IntegrationTests;

// Builds stock data through the API, the same way the screens do.
internal static class StockApi
{
    public static async Task<ProductResponse> CreateProductAsync(
        ApiSession session, Guid categoryId, string name, params (string Color, string Size, string Sku, int InitialStock)[] variants)
    {
        var response = await session.PostAsync("/api/products", new
        {
            categoryId,
            modelCode = CatalogApi.NextModelCode(),
            name,
            description = (string?)null,
            price = 79.90m,
            variants = variants.Select(v => new { color = v.Color, size = v.Size, sku = v.Sku, initialStock = v.InitialStock })
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductResponse>(ApiSession.JsonOptions))!;
    }

    public static Task<HttpResponseMessage> PostEntryAsync(ApiSession session, Guid variantId, int quantity) =>
        session.PostAsync($"/api/stock/variants/{variantId}/entries", new { quantity });

    public static Task<HttpResponseMessage> PostAdjustmentAsync(ApiSession session, Guid variantId, int quantity, string? reason) =>
        session.PostAsync($"/api/stock/variants/{variantId}/adjustments", new { quantity, reason });

    public static async Task<StockChangeResponse> ReadChangeAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StockChangeResponse>(ApiSession.JsonOptions))!;
    }

    public static async Task<int> BalanceAsync(ApiSession session, Guid productId, string sku)
    {
        var product = await session.GetJsonAsync<ProductResponse>($"/api/products/{productId}");
        return product.Variants.Single(v => v.Sku == sku).StockQuantity;
    }

    public static Task<PagedResponse<StockMovementResponse>> MovementsAsync(ApiSession session, string query = "") =>
        session.GetJsonAsync<PagedResponse<StockMovementResponse>>($"/api/stock/movements{query}");
}
