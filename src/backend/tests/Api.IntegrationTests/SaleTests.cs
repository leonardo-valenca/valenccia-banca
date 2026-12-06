using System.Net;
using Application.Customers.Responses;
using Application.Products.Responses;
using Application.Sales.Responses;
using Domain.Customers;
using Domain.Sales;
using Domain.Stock;
using Domain.Users;

namespace Api.IntegrationTests;

public sealed class SaleTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string AttendantName = "Usuário de teste";
    private const string AdministratorName = "Administradora";

    private readonly HttpClient _client = factory.CreateClient();

    // The administrator sets up the catalog and the stock; the attendant sells, as at the counter.
    private async Task<(ApiSession Administrator, ApiSession Attendant, ProductResponse Product)> StoreAsync(params (string Size, int Stock)[] variants)
    {
        var store = await factory.ProvisionStoreAsync();
        var administrator = await ApiSession.LoginAsync(_client, store.AdministratorEmail);
        var attendant = await ApiSession.LoginAsync(_client, (await factory.CreateUserAsync(store, UserRole.Attendant)).Email);

        var category = await CatalogApi.CreateCategoryAsync(administrator);
        var product = await StockApi.CreateProductAsync(administrator, category.Id, "Camiseta Básica",
            variants.Select(v => ("Preto", v.Size, $"CAMBAS-PRE-{v.Size}", v.Stock)).ToArray());

        return (administrator, attendant, product);
    }

    private static Guid VariantOf(ProductResponse product, string size) => product.Variants.Single(v => v.Size == size).Id;

    private static Task<int> BalanceAsync(ApiSession session, ProductResponse product, string size) =>
        StockApi.BalanceAsync(session, product.Id, $"CAMBAS-PRE-{size}");

    [Fact]
    public async Task Sale_LowersOnlyTheSoldVariant_AtTheCatalogPrice_AndTheHistoryPointsToIt()
    {
        var (_, attendant, product) = await StoreAsync(("M", 3), ("P", 5));
        var customer = await SaleApi.CreateCustomerAsync(attendant);

        // A price sent by the client is not part of the contract and is ignored.
        var response = await attendant.PostAsync("/api/sales", new
        {
            customerId = customer.Id,
            paymentMethod = PaymentMethod.Pix,
            items = new[] { new { variantId = VariantOf(product, "M"), quantity = 2, unitPrice = 1.00m } }
        });
        var sale = await SaleApi.ReadSaleAsync(response);

        Assert.Equal((1, 159.80m, PaymentMethod.Pix), (sale.Number, sale.Total, sale.PaymentMethod));
        Assert.Equal((customer.Id, "Ana Souza", AttendantName), (sale.CustomerId, sale.CustomerName, sale.OperatorName));
        var item = Assert.Single(sale.Items);
        Assert.Equal(("CAMBAS-PRE-M", 2, 79.90m, 159.80m), (item.Sku, item.Quantity, item.UnitPrice, item.Subtotal));
        Assert.Null(sale.Cancellation);

        Assert.Equal((1, 5), (await BalanceAsync(attendant, product, "M"), await BalanceAsync(attendant, product, "P")));

        var movement = Assert.Single((await StockApi.MovementsAsync(attendant, "?type=Sale")).Items);
        Assert.Equal((-2, 1, sale.Id, 1), (movement.Quantity, movement.BalanceAfter, movement.SaleId!.Value, movement.SaleNumber!.Value));

        var second = await SaleApi.RegisterAsync(attendant, (VariantOf(product, "P"), 1));
        Assert.Equal(2, second.Number);
        Assert.Null(second.CustomerName);

        var all = await SaleApi.SearchAsync(attendant);
        Assert.Equal([2, 1], all.Items.Select(s => s.Number));
        Assert.Equal((2, 159.80m, false), (all.Items[1].PieceCount, all.Items[1].Total, all.Items[1].IsCancelled));
        Assert.Equal([1], (await SaleApi.SearchAsync(attendant, $"?customerId={customer.Id}")).Items.Select(s => s.Number));
        Assert.Equal([1], (await SaleApi.SearchAsync(attendant, "?search=ana")).Items.Select(s => s.Number));
        Assert.Equal([2], (await SaleApi.SearchAsync(attendant, "?search=2")).Items.Select(s => s.Number));
        Assert.Equal(sale.Total, (await attendant.GetJsonAsync<SaleResponse>($"/api/sales/{sale.Id}")).Total);
    }

    // Each sale locks its variants before reading the balances, so the requests run one after the
    // other: only one finds the last piece.
    [Fact]
    public async Task LastUnit_SoldAtTheSameTime_GoesToOnlyOneSale()
    {
        var (_, attendant, product) = await StoreAsync(("M", 1));
        var variantId = VariantOf(product, "M");

        var attempts = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(_ => SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (variantId, 1))));

        Assert.Equal(1, attempts.Count(response => response.StatusCode == HttpStatusCode.Created));
        var refused = attempts.Where(response => response.StatusCode == HttpStatusCode.BadRequest).ToList();
        Assert.Equal(5, refused.Count);
        foreach (var response in refused)
            Assert.Equal("Sale.NotEnoughStock", await CatalogApi.ReadErrorCodesAsync(response));

        Assert.Equal(0, await BalanceAsync(attendant, product, "M"));
        Assert.Equal(1, (await StockApi.MovementsAsync(attendant, "?type=Sale")).TotalCount);
        Assert.Equal(1, (await SaleApi.SearchAsync(attendant)).TotalCount);
    }

    [Fact]
    public async Task SimultaneousSales_GetDifferentNumbers()
    {
        var (_, attendant, product) = await StoreAsync(("M", 10));
        var variantId = VariantOf(product, "M");

        var sales = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(async _ => await SaleApi.ReadSaleAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (variantId, 1)))));

        Assert.Equal([1, 2, 3, 4, 5], sales.Select(sale => sale.Number).Order());
        Assert.Equal(5, await BalanceAsync(attendant, product, "M"));
    }

    [Fact]
    public async Task ItemWithoutEnoughStock_LeavesNothingBehind()
    {
        var (_, attendant, product) = await StoreAsync(("M", 3), ("P", 5));

        var response = await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (VariantOf(product, "M"), 1), (VariantOf(product, "P"), 6));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Sale.NotEnoughStock", await CatalogApi.ReadErrorCodesAsync(response));
        Assert.Equal((3, 5), (await BalanceAsync(attendant, product, "M"), await BalanceAsync(attendant, product, "P")));
        Assert.Equal(0, (await StockApi.MovementsAsync(attendant, "?type=Sale")).TotalCount);
        Assert.Equal(0, (await SaleApi.SearchAsync(attendant)).TotalCount);

        Assert.Equal(1, (await SaleApi.RegisterAsync(attendant, (VariantOf(product, "M"), 1))).Number);
    }

    [Fact]
    public async Task InvalidSales_AreRefused()
    {
        var (administrator, attendant, product) = await StoreAsync(("M", 3), ("P", 5));
        var medium = VariantOf(product, "M");

        async Task<string> RefusedAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            return await CatalogApi.ReadErrorCodesAsync(response);
        }

        Assert.Equal("Items", await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash)));
        Assert.Equal("PaymentMethod", await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, null, (medium, 1))));
        Assert.StartsWith("Items", await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (medium, 0))));
        Assert.Equal("Items", await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (medium, 1), (medium, 1))));
        Assert.Equal(SaleErrors.ItemNotFound.Code, await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (Guid.NewGuid(), 1))));
        Assert.Equal(SaleErrors.CustomerNotFound.Code, await RefusedAsync(await SaleApi.PostSaleAsync(attendant, Guid.NewGuid(), PaymentMethod.Cash, (medium, 1))));

        var customer = await SaleApi.CreateCustomerAsync(attendant);
        await attendant.PostAsync($"/api/customers/{customer.Id}/deactivate");
        Assert.Equal(SaleErrors.CustomerInactive.Code, await RefusedAsync(await SaleApi.PostSaleAsync(attendant, customer.Id, PaymentMethod.Cash, (medium, 1))));

        await administrator.PostAsync($"/api/products/{product.Id}/variants/{medium}/deactivate");
        Assert.Equal("Sale.ItemUnavailable", await RefusedAsync(await SaleApi.PostSaleAsync(attendant, null, PaymentMethod.Cash, (medium, 1))));

        Assert.Equal(3, await BalanceAsync(attendant, product, "M"));
        Assert.Equal(0, (await SaleApi.SearchAsync(attendant)).TotalCount);
    }

    [Fact]
    public async Task Administrator_CancelsASale_ReturningItsPieces_AndAnAttendantCannot()
    {
        var (administrator, attendant, product) = await StoreAsync(("M", 3), ("P", 5));
        var sale = await SaleApi.RegisterAsync(attendant, (VariantOf(product, "M"), 2), (VariantOf(product, "P"), 1));

        Assert.Equal(HttpStatusCode.Forbidden, (await SaleApi.CancelAsync(attendant, sale.Id, "Engano")).StatusCode);

        var withoutReason = await SaleApi.CancelAsync(administrator, sale.Id, "  ");
        Assert.Equal(SaleErrors.CancellationReasonEmpty.Code, await CatalogApi.ReadErrorCodesAsync(withoutReason));

        var cancelled = await SaleApi.ReadSaleAsync(await SaleApi.CancelAsync(administrator, sale.Id, "Venda lançada em dobro"), HttpStatusCode.OK);
        Assert.Equal(("Venda lançada em dobro", AdministratorName), (cancelled.Cancellation!.Reason, cancelled.Cancellation.CancelledByName));
        Assert.Equal(sale.Total, cancelled.Total);

        Assert.Equal((3, 5), (await BalanceAsync(attendant, product, "M"), await BalanceAsync(attendant, product, "P")));
        var returned = await StockApi.MovementsAsync(attendant, $"?type={StockMovementType.SaleCancellation}");
        Assert.Equal([1, 2], returned.Items.Select(m => m.Quantity).Order());
        Assert.All(returned.Items, m => Assert.Equal((sale.Id, AdministratorName), (m.SaleId!.Value, m.CreatedByName)));

        Assert.Equal(SaleErrors.AlreadyCancelled.Code, await CatalogApi.ReadErrorCodesAsync(await SaleApi.CancelAsync(administrator, sale.Id, "De novo")));
        Assert.Equal((3, 5), (await BalanceAsync(attendant, product, "M"), await BalanceAsync(attendant, product, "P")));
        Assert.True(Assert.Single((await SaleApi.SearchAsync(attendant)).Items).IsCancelled);
        Assert.Equal(HttpStatusCode.NotFound, (await SaleApi.CancelAsync(administrator, Guid.NewGuid(), "Engano")).StatusCode);
    }

    [Fact]
    public async Task CustomerWithPurchases_CannotBeDeleted_ButCanBeAnonymized()
    {
        var (administrator, attendant, product) = await StoreAsync(("M", 3));
        var customer = await SaleApi.CreateCustomerAsync(attendant);
        var sale = await SaleApi.ReadSaleAsync(await SaleApi.PostSaleAsync(attendant, customer.Id, PaymentMethod.Cash, (VariantOf(product, "M"), 1)));

        var delete = await administrator.DeleteAsync($"/api/customers/{customer.Id}");
        Assert.Equal(CustomerErrors.HasSales.Code, await CatalogApi.ReadErrorCodesAsync(delete));

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.PostAsync($"/api/customers/{customer.Id}/anonymize")).StatusCode);
        var afterwards = await attendant.GetJsonAsync<SaleResponse>($"/api/sales/{sale.Id}");
        Assert.Equal((customer.Id, Customer.AnonymizedName), (afterwards.CustomerId!.Value, afterwards.CustomerName));
        Assert.Equal(Customer.AnonymizedName, (await attendant.GetJsonAsync<CustomerResponse>($"/api/customers/{customer.Id}")).Name);
    }

    [Fact]
    public async Task SaleRoutes_RequireASessionAndTheCsrfHeader()
    {
        var anonymous = await ApiSession.StartAsync(_client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/sales")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SaleApi.PostSaleAsync(anonymous, null, PaymentMethod.Cash, (Guid.NewGuid(), 1))).StatusCode);

        var (_, attendant, product) = await StoreAsync(("M", 3));
        var withoutHeader = await attendant.PostAsync("/api/sales", new
        {
            paymentMethod = PaymentMethod.Cash,
            items = new[] { new { variantId = VariantOf(product, "M"), quantity = 1 } }
        }, withCsrfHeader: false);

        Assert.Equal(HttpStatusCode.Forbidden, withoutHeader.StatusCode);
        Assert.Equal(3, await BalanceAsync(attendant, product, "M"));
    }
}
