using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Categories.Responses;
using Application.Products.Responses;

namespace Api.IntegrationTests;

// Builds catalog data through the API, the same way the screens do.
internal static class CatalogApi
{
    private static int _lastModelNumber;

    // A model code no other product of the test run has, for tests that don't care which one it is.
    public static string NextModelCode() => $"MOD{Interlocked.Increment(ref _lastModelNumber)}";

    public static async Task<CategoryResponse> CreateCategoryAsync(ApiSession session, string name = "Camisetas")
    {
        var response = await session.PostAsync("/api/categories", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>(ApiSession.JsonOptions))!;
    }

    public static Task<HttpResponseMessage> PostProductAsync(
        ApiSession session, Guid categoryId, string name, params (string Color, string Size, string? Sku)[] variants) =>
        PostProductWithCodeAsync(session, categoryId, NextModelCode(), name, variants);

    public static Task<HttpResponseMessage> PostProductWithCodeAsync(
        ApiSession session, Guid categoryId, string modelCode, string name, params (string Color, string Size, string? Sku)[] variants) =>
        session.PostAsync("/api/products", new
        {
            categoryId,
            modelCode,
            name,
            description = (string?)null,
            price = 79.90m,
            variants = variants.Select(v => new { color = v.Color, size = v.Size, sku = v.Sku })
        });

    public static async Task<ProductResponse> CreateProductAsync(
        ApiSession session, Guid categoryId, string name, params (string Color, string Size, string? Sku)[] variants) =>
        await ReadProductAsync(await PostProductAsync(session, categoryId, name, variants));

    public static async Task<ProductResponse> CreateProductWithCodeAsync(
        ApiSession session, Guid categoryId, string modelCode, string name, params (string Color, string Size, string? Sku)[] variants) =>
        await ReadProductAsync(await PostProductWithCodeAsync(session, categoryId, modelCode, name, variants));

    public static async Task<string> ReadErrorCodesAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return string.Join(",", body.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name));
    }

    private static async Task<ProductResponse> ReadProductAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductResponse>(ApiSession.JsonOptions))!;
    }
}
