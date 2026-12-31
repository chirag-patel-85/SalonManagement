using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class ProductTests : IAsyncLifetime
{
    readonly SalonFactory factory = new(); HttpClient client = null!;
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null) { var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); using var r = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
    static async Task<JsonElement> Body(HttpResponseMessage r) { var s = await r.Content.ReadAsStringAsync(); Assert.True(r.IsSuccessStatusCode, $"{r.StatusCode}: {s}"); return JsonDocument.Parse(s).RootElement.Clone(); }
    async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    static Guid Id(JsonElement p) => p.GetProperty("id").GetGuid(); static Guid V(JsonElement p) => p.GetProperty("version").GetGuid();
    static object Input(string name = "Synthetic product", decimal mrp = 150, decimal volume = 120, string barcode = "000123", Guid? version = null, decimal? salePrice = null) => new { name, mrp, volume, unit = "ML", barcode, rewardPoints = 10, salePrice, version };
    async Task<JsonElement> Add(string name = "Synthetic product", string barcode = "000123") => await Body(await Send("/api/products/", Input(name, barcode: barcode)));
    const string Header = "Product name,MRP,Volume,Unit,Barcode,Reward points\n";
    async Task<JsonElement> Preview(string content, bool updateMatched = false, string fileName = "products.csv", bool allowBranchRemap = false) => await Body(await Send("/api/products/imports/preview", new { fileName, content, updateMatched, allowBranchRemap }));
    async Task<JsonElement> Commit(JsonElement p, int[]? rows = null, Guid? request = null) => await Body(await Send($"/api/products/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = request ?? Guid.NewGuid(), selectedRows = rows ?? p.GetProperty("rows").EnumerateArray().Where(r => r.GetProperty("status").GetString() is "Ready" or "ReadyUpdate").Select(r => r.GetProperty("row").GetInt32()).ToArray() }));

    [Fact]
    public async Task Create_update_archive_restore_preserves_leading_zero_barcode_and_distinct_prices()
    {
        var p = await Add(); Assert.Equal("000123", p.GetProperty("barcode").GetString()); Assert.Equal(150, p.GetProperty("salePrice").GetDecimal());
        p = await Body(await Send($"/api/products/{Id(p)}", Input(mrp: 200, version: V(p)), HttpMethod.Put)); Assert.Equal(200, p.GetProperty("mrp").GetDecimal()); Assert.Equal(150, p.GetProperty("salePrice").GetDecimal());
        p = await Body(await Send($"/api/products/{Id(p)}/delete", new { version = V(p) })); Assert.Equal(0, (await Get("/api/products/?active=true")).GetProperty("total").GetInt32()); Assert.Equal(1, (await Get("/api/products/?active=false")).GetProperty("total").GetInt32());
        await Body(await Send($"/api/products/{Id(p)}/restore", new { version = V(p) })); Assert.Equal(1, (await Get("/api/products/?active=true")).GetProperty("total").GetInt32());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(0, await db.StockLots.CountAsync()); Assert.Equal(0, await db.StockMovements.CountAsync());
    }
    [Fact]
    public async Task Duplicate_names_barcodes_stale_versions_and_invalid_precision_are_rejected()
    {
        var p = await Add(); Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/products/", Input("Other product"))).StatusCode); Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/products/", Input(barcode: "DIFFERENT"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/products/{Id(p)}", Input(version: Guid.NewGuid()), HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/products/", Input("Invalid", mrp: 1.001m, barcode: ""))).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/products/", Input("Invalid", volume: 0, barcode: ""))).StatusCode);
    }
    [Fact]
    public async Task Stock_products_keep_unknown_MRP_and_pack_definition_is_locked()
    {
        var preview = await Body(await Send("/api/stock/imports/preview", new { fileName = "stock.csv", content = "Product name,Quantity,Pack size,Unit,Sale price\nStock master,2,120,ML,100" })); await Body(await Send($"/api/stock/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } }));
        var p = (await Get("/api/products/")).GetProperty("items")[0]; Assert.Equal(JsonValueKind.Null, p.GetProperty("mrp").ValueKind); p = await Get($"/api/products/{Id(p)}"); Assert.True(p.GetProperty("packLocked").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/products/{Id(p)}", Input("Stock master", volume: 200, version: V(p)), HttpMethod.Put)).StatusCode);
        p = await Body(await Send($"/api/products/{Id(p)}", Input("Stock master", version: V(p)), HttpMethod.Put)); Assert.Equal(150, p.GetProperty("mrp").GetDecimal()); Assert.Equal(100, p.GetProperty("salePrice").GetDecimal()); Assert.Equal(2, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
    }
    [Fact]
    public async Task Product_edits_and_archive_do_not_rewrite_issued_invoice_snapshots()
    {
        var p = await Add(); var cid = Id((await Get("/api/operations/clients")).GetProperty("items")[0]); var d = await Body(await Send("/api/billing/invoices", new { clientId = cid, requestId = Guid.NewGuid(), lines = new[] { new { productId = Id(p), quantity = 1 } } }));
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); var lot = new StockLot { BranchId = DevelopmentSeed.CentralId, ProductId = Id(p), OpeningQuantity = 3, RemainingQuantity = 3, SourceSystem = "test", SourceId = "test" }; db.StockLots.Add(lot); await db.SaveChangesAsync(); }
        var issued = await Body(await Send($"/api/billing/invoices/{Id(d)}/issue", new { version = V(d) }));
        p = await Body(await Send($"/api/products/{Id(p)}", Input("Renamed product", mrp: 300, salePrice: 250, version: V(p)), HttpMethod.Put)); await Body(await Send($"/api/products/{Id(p)}/delete", new { version = V(p) })); var saved = await Get($"/api/billing/invoices/{Id(issued)}"); Assert.Equal("Synthetic product", saved.GetProperty("lines")[0].GetProperty("description").GetString()); Assert.Equal(150, saved.GetProperty("total").GetDecimal()); Assert.Equal(0, (await Get("/api/stock/products?availableOnly=true")).GetProperty("total").GetInt32()); Assert.Equal(2, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
    }
    [Fact]
    public async Task Preview_commit_is_atomic_and_replay_safe_without_creating_stock()
    {
        var p = await Preview(Header + "New product,100,50,ML,0007,5\nInvalid product,100,0,ML,0008,0"); Assert.Equal("Invalid", p.GetProperty("rows")[1].GetProperty("status").GetString()); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/products/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } })).StatusCode); Assert.Equal(0, (await Get("/api/products/")).GetProperty("total").GetInt32());
        var request = Guid.NewGuid(); await Commit(p, [2], request); await Commit(p, [2], request); var again = await Preview(Header + "New product,100,50,ML,0007,5"); Assert.Equal("AlreadyImported", again.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal(0, (await Get("/api/stock/")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Matched_updates_require_opt_in_preserve_missing_optional_fields_and_recheck_versions()
    {
        var p = await Add(); const string csv = "Product name,MRP,Volume,Unit\nSynthetic product,200,120,ML";
        Assert.Equal("Conflict", (await Preview(csv)).GetProperty("rows")[0].GetProperty("status").GetString()); var preview = await Preview(csv, true); Assert.Equal("ReadyUpdate", preview.GetProperty("rows")[0].GetProperty("status").GetString());
        await Commit(preview); p = await Get($"/api/products/{Id(p)}"); Assert.Equal("000123", p.GetProperty("barcode").GetString()); Assert.Equal(10, p.GetProperty("rewardPoints").GetInt32()); Assert.Equal(150, p.GetProperty("salePrice").GetDecimal());
        var second = await Preview(csv.Replace("200", "250"), true); await Body(await Send($"/api/products/{Id(p)}", Input(mrp: 300, version: V(p)), HttpMethod.Put)); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/products/imports/{second.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
    }
    [Fact]
    public async Task Native_workbook_csv_json_roundtrip_literal_text_unknowns_and_barcode()
    {
        await Add("=Literal product", "00123");
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); db.StockProducts.Add(new StockProduct { BranchId = DevelopmentSeed.CentralId, Name = "Unknown pack", NormalizedName = "UNKNOWN PACK", SalePriceMinor = 9000 }); await db.SaveChangesAsync(); }
        foreach (var format in new[] { "xlsx", "csv", "json" }) { var bytes = await client.GetByteArrayAsync($"/api/products/export?format={format}"); if (format == "xlsx") { using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), false); Assert.Empty(new OpenXmlValidator().Validate(doc)); } var p = await Preview(format == "xlsx" ? Convert.ToBase64String(bytes) : System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), fileName: "products." + format); Assert.All(p.GetProperty("rows").EnumerateArray(), r => Assert.Equal("AlreadyImported", r.GetProperty("status").GetString())); Assert.Equal("00123", p.GetProperty("rows")[0].GetProperty("barcode").GetString()); }
        var template = await client.GetByteArrayAsync("/api/products/import-template"); using var workbook = SpreadsheetDocument.Open(new MemoryStream(template), false); Assert.Empty(new OpenXmlValidator().Validate(workbook));
    }
    [Fact]
    public async Task Export_ignores_paging_and_list_supports_filters_sorts_and_archives()
    {
        await Add("Alpha", "01"); var b = await Add("Beta", "02"); Assert.Equal(1, (await Get("/api/products/?q=02&unit=ML")).GetProperty("total").GetInt32()); Assert.Equal("Beta", (await Get("/api/products/?sort=name&descending=true&pageSize=1")).GetProperty("items")[0].GetProperty("name").GetString());
        var csv = await client.GetStringAsync("/api/products/export?format=csv&pageSize=1"); Assert.Contains("Alpha", csv); Assert.Contains("Beta", csv); await Body(await Send($"/api/products/{Id(b)}/delete", new { version = V(b) })); Assert.Equal(2, (await Get("/api/products/")).GetProperty("total").GetInt32()); Assert.Equal(1, (await Get("/api/products/?active=true")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Duplicate_barcodes_and_pack_suffix_variants_are_flagged_before_import()
    {
        var p = await Preview(Header + "A,100,50,ML,0001,0\nB,100,50,ML,0001,0"); Assert.Equal("Invalid", p.GetProperty("rows")[1].GetProperty("status").GetString()); await Add("Synthetic product (120 ML)", "001"); var mismatch = await Preview(Header + "Synthetic product,150,120,ML,,0", true); Assert.Equal("Conflict", mismatch.GetProperty("rows")[0].GetProperty("status").GetString());
    }
    [Fact]
    public async Task Branch_role_and_CSRF_controls_protect_catalogue_and_preview()
    {
        var p = await Add(); var preview = await Preview(Header + "Imported product,100,50,ML,555,0"); Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/products/", Input("No csrf", barcode: "22"))).StatusCode); await Select(DevelopmentSeed.RiversideId); Assert.Equal(0, (await Get("/api/products/")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/products/{Id(p)}")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await Send($"/api/products/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId); Assert.Equal(1, (await Get("/api/products/")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/products/", Input())).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/products/export")).StatusCode);
    }
    [Fact]
    public async Task Legacy_report_MRP_combined_volume_and_reward_alias_are_supported()
    {
        var preview = await Preview("Product name,MRP,Volume,Reward,Barcode\nSynthetic legacy cream,1330.00,120 ML,10,0000199\nSynthetic legacy packet,100,1 Pkt,0,");
        Assert.All(preview.GetProperty("rows").EnumerateArray(), r => Assert.Equal("Ready", r.GetProperty("status").GetString()));
        await Commit(preview); var found = (await Get("/api/products/?q=0000199")).GetProperty("items")[0]; Assert.Equal(120m, found.GetProperty("volume").GetDecimal()); Assert.Equal("ML", found.GetProperty("unit").GetString()); Assert.Equal(10, found.GetProperty("rewardPoints").GetInt32()); Assert.Equal(1330m, found.GetProperty("mrp").GetDecimal());
    }
    [Fact]
    public async Task Sale_price_only_import_retains_unknown_MRP_and_preserves_existing_MRP_on_update()
    {
        var preview = await Preview("Product name,Sale price,Volume,Unit\nSale only product,220,100,ML"); Assert.Equal("Ready", preview.GetProperty("rows")[0].GetProperty("status").GetString()); await Commit(preview);
        var created = (await Get("/api/products/?q=Sale%20only")).GetProperty("items")[0]; Assert.Equal(JsonValueKind.Null, created.GetProperty("mrp").ValueKind); Assert.Equal(220m, created.GetProperty("salePrice").GetDecimal());
        var known = await Add(); var update = await Preview("Product name,Sale price,Volume,Unit\nSynthetic product,225,120,ML", true); Assert.Equal("ReadyUpdate", update.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal(150m, update.GetProperty("rows")[0].GetProperty("mrp").GetDecimal()); await Commit(update); known = await Get($"/api/products/{Id(known)}"); Assert.Equal(150m, known.GetProperty("mrp").GetDecimal()); Assert.Equal(225m, known.GetProperty("salePrice").GetDecimal());
    }
    [Fact]
    public async Task Old_preview_format_must_be_reviewed_again_after_price_mapping_changes()
    {
        var preview = await Preview(Header + "Old review,100,50,ML,,0");
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); var batch = await db.ProductImportBatches.SingleAsync(); using var data = JsonDocument.Parse(batch.RowsJson); batch.RowsJson = data.RootElement.GetProperty("rows").GetRawText(); await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/products/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
        Assert.Equal(0, (await Get("/api/products/")).GetProperty("total").GetInt32());
    }

}
