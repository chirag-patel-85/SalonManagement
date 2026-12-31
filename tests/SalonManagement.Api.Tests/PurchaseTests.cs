using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class PurchaseTests : IAsyncLifetime
{
    readonly SalonFactory factory = new(); HttpClient client = null!; JsonElement product;
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); product = await Body(await Send("/api/products/", new { name = "Synthetic purchase product", mrp = 150, volume = 100, unit = "ML", salePrice = 100 })); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    async Task<HttpResponseMessage> Send(string path, object body) { var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); using var r = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
    static async Task<JsonElement> Body(HttpResponseMessage r) { var s = await r.Content.ReadAsStringAsync(); Assert.True(r.IsSuccessStatusCode, $"{r.StatusCode}: {s}"); return JsonDocument.Parse(s).RootElement.Clone(); }
    async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" })); async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    static Guid Id(JsonElement p) => p.GetProperty("id").GetGuid(); static Guid V(JsonElement p) => p.GetProperty("version").GetGuid();
    static string Day(int offset = 0) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"))).AddDays(offset).ToString("yyyy-MM-dd");
    object Input(Guid? request = null, string invoice = "SYN-001", decimal qty = 2, decimal price = 80, decimal sale = 120, string discountKind = "Percent", decimal discount = 0, decimal tax = 0, decimal shipping = 0, decimal paid = 0, Guid? vendorId = null, Guid? vendorVersion = null, bool updatePrices = false, string? expiry = null, string method = "Cash", string reference = "", Guid? productVersion = null, string? purchasedOn = null) => new {
        requestId = request ?? Guid.NewGuid(), invoiceNumber = invoice, purchasedOn = purchasedOn ?? Day(), vendorId, vendorVersion, vendorName = "Synthetic supplier", vendorPhone = "9000000888", vendorGstNumber = "TEST-GST", discountKind, discountValue = discount, taxPercent = tax, shipping, amountPaid = paid, paymentMethod = method, paymentReference = reference, notes = "Synthetic purchase", updateProductPrices = updatePrices,
        lines = new[] { new { productId = Id(product), productVersion = productVersion ?? V(product), quantity = qty, unitPrice = price, salePrice = sale, mrp = 150, expiresOn = expiry, lotNumber = "TEST-LOT" } }
    };
    [Fact]
    public async Task Quote_has_no_side_effects_and_post_is_atomic_with_authoritative_totals()
    {
        var input = Input(discount: 10, tax: 18, shipping: 20, paid: 50); var quote = await Body(await Send("/api/purchases/quote", input)); Assert.Equal(160m, quote.GetProperty("subtotal").GetDecimal()); Assert.Equal(16m, quote.GetProperty("discount").GetDecimal()); Assert.Equal(25.92m, quote.GetProperty("tax").GetDecimal()); Assert.Equal(189.92m, quote.GetProperty("total").GetDecimal()); Assert.Equal(139.92m, quote.GetProperty("due").GetDecimal());
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(0, await db.ProductVendors.CountAsync()); Assert.Equal(0, await db.StockLots.CountAsync()); }
        var saved = await Body(await Send("/api/purchases/", input)); Assert.Equal(189.92m, saved.GetProperty("total").GetDecimal()); var stock = (await Get("/api/stock/")).GetProperty("items")[0]; Assert.Equal(2m, stock.GetProperty("quantity").GetDecimal()); Assert.Equal(100m, stock.GetProperty("salePrice").GetDecimal());
        var history = (await Get($"/api/stock/products/{Id(product)}/history")).GetProperty("items")[0]; Assert.Equal("Inventory purchase", history.GetProperty("kind").GetString()); Assert.Equal(Id(saved), history.GetProperty("purchaseId").GetGuid()); Assert.Equal(2m, history.GetProperty("credit").GetDecimal()); Assert.Equal(Day(), history.GetProperty("purchasedOn").GetString());
        Assert.Equal("Synthetic supplier", (await Get($"/api/purchases/{Id(saved)}")).GetProperty("vendorName").GetString());
    }
    [Fact]
    public async Task Request_replay_and_duplicate_vendor_invoice_cannot_duplicate_stock()
    {
        var request = Guid.NewGuid(); var input = Input(request); var saved = await Body(await Send("/api/purchases/", input)); var again = await Body(await Send("/api/purchases/", input)); Assert.Equal(Id(saved), Id(again)); Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/purchases/", Input(request, qty: 3))).StatusCode);
        var vendor = (await Get("/api/purchases/vendors")).GetProperty("items")[0]; Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/purchases/", Input(vendorId: Id(vendor), vendorVersion: V(vendor)))).StatusCode); Assert.Equal(2m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
    }
    [Fact]
    public async Task Existing_vendor_autocomplete_snapshots_contact_and_new_vendor_duplicates_are_rejected()
    {
        await Body(await Send("/api/purchases/", Input())); Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/purchases/", Input(invoice: "SYN-002"))).StatusCode); var vendor = (await Get("/api/purchases/vendors?q=0888")).GetProperty("items")[0]; var saved = await Body(await Send("/api/purchases/", Input(invoice: "SYN-002", vendorId: Id(vendor), vendorVersion: V(vendor)))); Assert.Equal("9000000888", saved.GetProperty("vendorPhone").GetString()); Assert.Equal("TEST-GST", saved.GetProperty("vendorGstNumber").GetString()); Assert.Equal(2, (await Get("/api/purchases/?q=SYN")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/purchases/", Input(invoice: "SYN-003", vendorId: Id(vendor), vendorVersion: Guid.NewGuid()))).StatusCode);
    }
    [Fact]
    public async Task Overpayment_is_credit_and_noncash_reference_validation_prevents_partial_writes()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", Input(paid: 200, method: "UPI"))).StatusCode); Assert.Equal(0, (await Get("/api/purchases/")).GetProperty("total").GetInt32()); var p = await Body(await Send("/api/purchases/", Input(paid: 200, method: "UPI", reference: "SYN-UPI"))); Assert.Equal(40m, p.GetProperty("credit").GetDecimal()); Assert.Equal(0m, p.GetProperty("due").GetDecimal()); Assert.Equal(200m, p.GetProperty("amountPaid").GetDecimal());
    }
    [Fact]
    public async Task Catalogue_price_updates_are_explicit_and_lot_sale_price_survives_expired_export()
    {
        var p = await Body(await Send("/api/purchases/", Input(updatePrices: true, sale: 135, purchasedOn: Day(-5), expiry: Day(-1)))); var master = await Get($"/api/products/{Id(product)}"); Assert.Equal(135m, master.GetProperty("salePrice").GetDecimal());
        var expired = (await Get("/api/stock/?tab=expired")).GetProperty("items")[0]; Assert.Equal(135m, expired.GetProperty("salePrice").GetDecimal()); Assert.Equal(80m, expired.GetProperty("purchasePrice").GetDecimal()); var backup = await client.GetStringAsync("/api/stock/export?tab=expired&scope=migration&format=json"); Assert.Contains("Lot sale price", backup); Assert.Contains("135", backup); Assert.Equal(Id(p), (await Get($"/api/stock/products/{Id(product)}/history")).GetProperty("items")[0].GetProperty("purchaseId").GetGuid());
    }
    [Fact]
    public async Task Fractional_quantities_and_line_rounding_are_preserved()
    {
        var p = await Body(await Send("/api/purchases/", Input(qty: 1.234567890123m, price: 10.05m, discountKind: "Fixed", discount: 1, shipping: 2))); Assert.Equal(12.41m, p.GetProperty("subtotal").GetDecimal()); Assert.Equal(13.41m, p.GetProperty("total").GetDecimal()); Assert.Equal(1.234567890123m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
    }
    [Fact]
    public async Task Invalid_dates_stale_products_and_oversized_amounts_roll_back_everything()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", Input(purchasedOn: Day(1)))).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", Input(expiry: Day(-1)))).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", Input(qty: 1000000000, price: 1000000000))).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", Input(discount: 101))).StatusCode); Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/purchases/", Input(productVersion: Guid.NewGuid()))).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(0, await db.StockPurchases.CountAsync()); Assert.Equal(0, await db.ProductVendors.CountAsync()); Assert.Equal(0, await db.StockMovements.CountAsync());
    }
    [Fact]
    public async Task Concurrent_duplicate_purchase_request_posts_only_once()
    {
        var payload = Input(); var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); async Task<HttpResponseMessage> Post() { using var r = new HttpRequestMessage(HttpMethod.Post, "/api/purchases/") { Content = JsonContent.Create(payload) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
        var results = await Task.WhenAll(Post(), Post()); Assert.Contains(results, x => x.IsSuccessStatusCode); Assert.All(results, r => Assert.True(r.IsSuccessStatusCode || r.StatusCode == HttpStatusCode.Conflict)); using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(1, await db.StockPurchases.CountAsync()); Assert.Equal(1, await db.StockLots.CountAsync()); Assert.Equal(1, await db.StockMovements.CountAsync());
    }
    [Fact]
    public async Task Branch_role_and_csrf_boundaries_are_enforced()
    {
        var p = await Body(await Send("/api/purchases/", Input())); var vendorId = p.GetProperty("vendorId").GetGuid(); Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/purchases/", Input())).StatusCode); await Select(DevelopmentSeed.RiversideId); Assert.Equal(0, (await Get("/api/purchases/")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/purchases/{Id(p)}")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/purchases/vendors/{vendorId}")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await Send("/api/purchases/", Input())).StatusCode);
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/purchases/")).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/purchases/quote", Input())).StatusCode);
    }
    [Fact]
    public async Task Issued_product_bills_consume_received_stock_and_void_restores_purchase_lot()
    {
        await Body(await Send("/api/purchases/", Input())); var cid = Id((await Get("/api/operations/clients")).GetProperty("items")[0]); var draft = await Body(await Send("/api/billing/invoices", new { requestId = Guid.NewGuid(), clientId = cid, lines = new[] { new { productId = Id(product), quantity = 1 } } })); var issued = await Body(await Send($"/api/billing/invoices/{Id(draft)}/issue", new { version = V(draft) })); Assert.Equal(1m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal()); await Body(await Send($"/api/billing/invoices/{Id(issued)}/void", new { version = V(issued), reason = "Synthetic correction" })); Assert.Equal(2m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal()); Assert.Equal(3, (await Get($"/api/stock/products/{Id(product)}/history")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Multiple_product_rows_keep_independent_lots_and_inconsistent_master_updates_are_rejected()
    {
        var body = new { requestId = Guid.NewGuid(), invoiceNumber = "MULTI-001", purchasedOn = Day(), vendorName = "Multiple lot supplier", vendorPhone = "9000000777", lines = new[] {
            new { productId = Id(product), productVersion = V(product), quantity = 2m, unitPrice = 80m, salePrice = 120m, expiresOn = Day(2) },
            new { productId = Id(product), productVersion = V(product), quantity = 1m, unitPrice = 60m, salePrice = 115m, expiresOn = Day(3) }
        } };
        var saved = await Body(await Send("/api/purchases/", body)); Assert.Equal(220m, saved.GetProperty("total").GetDecimal()); Assert.Equal(2, saved.GetProperty("lines").GetArrayLength()); Assert.All(saved.GetProperty("lines").EnumerateArray(), l => Assert.StartsWith("PUR-", l.GetProperty("lotNumber").GetString()));
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); var lots = await db.StockLots.OrderBy(x => x.ExpiresOn).ToListAsync(); Assert.Equal(2, lots.Count); Assert.Equal(12000, lots[0].SalePriceMinor); Assert.Equal(11500, lots[1].SalePriceMinor); }
        var bad = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(body))!; bad["requestId"] = Guid.NewGuid().ToString(); bad["invoiceNumber"] = "MULTI-002"; bad["vendorPhone"] = "9000000766"; bad["updateProductPrices"] = true;
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/purchases/", bad)).StatusCode); Assert.Equal(1, (await Get("/api/purchases/")).GetProperty("total").GetInt32());
    }

}
