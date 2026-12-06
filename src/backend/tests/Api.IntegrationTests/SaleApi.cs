using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.Customers.Responses;
using Application.Sales.Responses;
using Domain.Sales;

namespace Api.IntegrationTests;

// Builds sales data through the API, the same way the screens do.
internal static class SaleApi
{
    public static Task<HttpResponseMessage> PostSaleAsync(
        ApiSession session, Guid? customerId, PaymentMethod? paymentMethod, params (Guid VariantId, int Quantity)[] items) =>
        session.PostAsync("/api/sales", new
        {
            customerId,
            paymentMethod,
            items = items.Select(item => new { variantId = item.VariantId, quantity = item.Quantity })
        });

    public static async Task<SaleResponse> ReadSaleAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.Created)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SaleResponse>(ApiSession.JsonOptions))!;
    }

    public static async Task<SaleResponse> RegisterAsync(ApiSession session, params (Guid VariantId, int Quantity)[] items) =>
        await ReadSaleAsync(await PostSaleAsync(session, null, PaymentMethod.Cash, items));

    public static Task<HttpResponseMessage> CancelAsync(ApiSession session, Guid saleId, string? reason) =>
        session.PostAsync($"/api/sales/{saleId}/cancel", new { reason });

    public static Task<PagedResponse<SaleListItemResponse>> SearchAsync(ApiSession session, string query = "") =>
        session.GetJsonAsync<PagedResponse<SaleListItemResponse>>($"/api/sales{query}");

    public static async Task<CustomerResponse> CreateCustomerAsync(ApiSession session, string name = "Ana Souza")
    {
        var response = await session.PostAsync("/api/customers", new
        {
            name,
            phone = (string?)null,
            email = (string?)null,
            preferredChannel = (string?)null,
            acceptsCommercialContact = false
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(ApiSession.JsonOptions))!;
    }
}
