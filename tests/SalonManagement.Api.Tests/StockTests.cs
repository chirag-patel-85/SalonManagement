using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class StockTests : IAsyncLifetime
{
    readonly SalonFactory factory = new(); HttpClient client = null!;
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    async Task<HttpResponseMessage> Send(string path, object body) { var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); using var r = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
    static async Task<JsonElement> Body(HttpResponseMessage r) { var s = await r.Content.ReadAsStringAsync(); Assert.True(r.IsSuccessStatusCode, $"{r.StatusCode}: {s}"); return JsonDocument.Parse(s).RootElement.Clone(); }
    async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    static Guid Id(JsonElement x) => x.GetProperty("id").GetGuid();
    static Guid V(JsonElement x) => x.GetProperty("version").GetGuid();
    const string Header = "Product name,Quantity,Pack size,Unit,Sale price,Purchase price,Lot no,Expiry date,Source ID\n";
    static string Line(string id = "one", string name = "Synthetic shampoo", decimal qty = 3, string expiry = "", string lot = "LOT-A", string price = "100.50") => $"{name},{qty.ToString(System.Globalization.CultureInfo.InvariantCulture)},120,ML,{price},80,{lot},{expiry},{id}";
    async Task<JsonElement> Preview(string content, string fileName = "stock.csv") => await Body(await Send("/api/stock/imports/preview", new { fileName, content }));
    async Task<JsonElement> Commit(JsonElement p, Guid? requestId = null, int[]? rows = null) => await Body(await Send($"/api/stock/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = requestId ?? Guid.NewGuid(), selectedRows = rows ?? p.GetProperty("rows").EnumerateArray().Where(x => x.GetProperty("status").GetString() == "Ready").Select(x => x.GetProperty("row").GetInt32()).ToArray() }));
    async Task<Guid> Import(string content) { var p = await Preview(content); await Commit(p); return (await Get("/api/stock/products")).GetProperty("items")[0].GetProperty("id").GetGuid(); }
    async Task<JsonElement> Draft(Guid productId, int qty = 1) { var cid = (await Get("/api/operations/clients")).GetProperty("items")[0].GetProperty("id").GetGuid(); return await Body(await Send("/api/billing/invoices", new { clientId = cid, requestId = Guid.NewGuid(), lines = new[] { new { productId, quantity = qty } } })); }
    async Task<JsonElement> Issue(JsonElement d) => await Body(await Send($"/api/billing/invoices/{Id(d)}/issue", new { version = V(d) }));
    static string Day(int shift) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"))).AddDays(shift).ToString("yyyy-MM-dd");

    [Fact]
    public async Task Legacy_workbook_layout_parses_packs_and_never_fabricates_history()
    {
        using var stream = new MemoryStream(); using (var d = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook)) {
            var w = d.AddWorkbookPart(); w.Workbook = new Workbook(); var p = w.AddNewPart<WorksheetPart>(); var data = new SheetData(); p.Worksheet = new Worksheet(data); w.Workbook.Append(new Sheets(new Sheet { Name = "Sheet1", SheetId = 1, Id = w.GetIdOfPart(p) }));
            foreach (var values in new[] { new[] { "Sr no.", "Product name", "Available in stock", "Sale price" }, new[] { "1", "Synthetic cream (350 ML)", "12 (4,200 ML)", "1,440.00" }, new[] { "2", "Synthetic litre (1 L)", "1 (1.000 L)", "100.00" } }) data.Append(new Row(values.Select(v => new Cell { DataType = CellValues.InlineString, InlineString = new InlineString(new Text(v)) })));
            p.Worksheet.Save(); w.Workbook.Save();
        }
        var preview = await Preview(Convert.ToBase64String(stream.ToArray()), "legacy.xlsx"); Assert.All(preview.GetProperty("rows").EnumerateArray(), x => Assert.Equal("Ready", x.GetProperty("status").GetString())); await Commit(preview);
        var stocks = (await Get("/api/stock/")).GetProperty("items").EnumerateArray().ToList(); var cream = stocks.Single(x => x.GetProperty("name").GetString()!.Contains("cream")); Assert.Equal(350m, cream.GetProperty("packSize").GetDecimal()); Assert.Equal(4200m, cream.GetProperty("totalSize").GetDecimal()); Assert.True(cream.GetProperty("unknownExpiry").GetBoolean());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(2, await db.StockMovements.CountAsync()); Assert.All(await db.StockMovements.ToListAsync(), x => Assert.Null(x.InvoiceId)); Assert.Equal(0, await db.Invoices.CountAsync());
    }
    [Fact]
    public async Task Expiry_tabs_filters_sort_and_pagination_use_branch_date()
    {
        await Import(Header + string.Join('\n', new[] { Line("old", expiry: Day(-1), lot: "OLD"), Line("today", expiry: Day(0), lot: "TODAY"), Line("new", expiry: Day(1), lot: "NEW"), Line("unknown", lot: "UNKNOWN"), Line("zero", name: "Zero balance", qty: 0) }));
        var available = await Get("/api/stock/?pageSize=1&sort=quantity&descending=true"); Assert.Equal(1, available.GetProperty("total").GetInt32()); Assert.Equal(9m, available.GetProperty("items")[0].GetProperty("quantity").GetDecimal());
        var expired = await Get("/api/stock/?tab=expired&q=OLD&sort=expiresOn"); Assert.Equal(1, expired.GetProperty("total").GetInt32()); Assert.Equal("OLD", expired.GetProperty("items")[0].GetProperty("lotNumber").GetString());
        Assert.Equal(1, (await Get($"/api/stock/?expiresFrom={Day(0)}&expiresTo={Day(0)}")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/stock/?expiresFrom={Day(2)}&expiresTo={Day(-2)}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/stock/?sort=bad")).StatusCode);
    }
    [Fact]
    public async Task Issuing_uses_FEFO_excludes_expired_and_void_restores_same_lots_once()
    {
        var product = await Import(Header + Line("expired", qty: 8, expiry: Day(-1), lot: "OLD") + "\n" + Line("soon", qty: 2, expiry: Day(1), lot: "SOON") + "\n" + Line("unknown", qty: 4, lot: "UNDATED"));
        var draft = await Draft(product, 3); Assert.Equal(6m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal()); var issued = await Issue(draft); await Issue(issued);
        Assert.Equal(301.5m, issued.GetProperty("total").GetDecimal()); Assert.Equal(JsonValueKind.Null, issued.GetProperty("lines")[0].GetProperty("serviceId").ValueKind);
        var history = await Get($"/api/stock/products/{product}/history"); var sales = history.GetProperty("items").EnumerateArray().Where(x => x.GetProperty("kind").GetString() == "Bill").ToList(); Assert.Equal(2, sales.Count); Assert.All(sales, x => Assert.Equal(Id(issued), x.GetProperty("invoiceId").GetGuid())); Assert.DoesNotContain(sales, x => x.GetProperty("lotNumber").GetString() == "OLD");
        var voided = await Body(await Send($"/api/billing/invoices/{Id(issued)}/void", new { version = V(issued), reason = "Synthetic correction" })); await Body(await Send($"/api/billing/invoices/{Id(issued)}/void", new { version = V(voided), reason = "Synthetic correction" }));
        Assert.Equal(6m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal()); using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(2, await db.StockMovements.CountAsync(x => x.Kind == "Bill void")); Assert.Equal(2m, (await db.StockLots.SingleAsync(x => x.LotNumber == "SOON")).RemainingQuantity);
    }
    [Fact]
    public async Task Insufficient_stock_rolls_back_issue_and_retries_do_not_add_opening_stock()
    {
        var content = Header + Line(qty: 2); var p = await Preview(content); var request = Guid.NewGuid(); await Commit(p, request); await Commit(p, request); var product = Id((await Get("/api/stock/products")).GetProperty("items")[0]);
        var bad = await Draft(product, 3); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/billing/invoices/{Id(bad)}/issue", new { version = V(bad) })).StatusCode); Assert.Equal("Draft", (await Get($"/api/billing/invoices/{Id(bad)}")).GetProperty("status").GetString());
        await Issue(await Draft(product)); var again = await Preview(content); Assert.Equal("AlreadyImported", again.GetProperty("rows")[0].GetProperty("status").GetString()); await Commit(again, rows: [2]); Assert.Equal(1m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
        var changed = await Preview(Header + Line(qty: 7)); Assert.Equal("Conflict", changed.GetProperty("rows")[0].GetProperty("status").GetString());
    }
    [Fact]
    public async Task Concurrent_invoice_issues_cannot_oversell()
    {
        var product = await Import(Header + Line(qty: 1)); var a = await Draft(product); var b = await Draft(product); var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString();
        async Task<HttpResponseMessage> IssueRaw(JsonElement d) { using var r = new HttpRequestMessage(HttpMethod.Post, $"/api/billing/invoices/{Id(d)}/issue") { Content = JsonContent.Create(new { version = V(d) }) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
        var responses = await Task.WhenAll(IssueRaw(a), IssueRaw(b)); Assert.Single(responses, x => x.IsSuccessStatusCode); Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict); Assert.Equal(0, (await Get("/api/stock/")).GetProperty("total").GetInt32());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(0, (await db.StockLots.SingleAsync()).RemainingQuantity); Assert.Equal(1, await db.StockMovements.CountAsync(x => x.Kind == "Bill"));
    }
    [Fact]
    public async Task Duplicate_product_lines_recheck_running_lot_balance_and_rollback_atomically()
    {
        var product = await Import(Header + Line(qty: 1)); var cid = Id((await Get("/api/operations/clients")).GetProperty("items")[0]); var d = await Body(await Send("/api/billing/invoices", new { clientId = cid, requestId = Guid.NewGuid(), lines = new[] { new { productId = product, quantity = 1 }, new { productId = product, quantity = 1 } } })); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/billing/invoices/{Id(d)}/issue", new { version = V(d) })).StatusCode); Assert.Equal(1m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
    }
    [Fact]
    public async Task Invalid_rows_duplicates_and_conflicting_product_definitions_block_atomic_commit()
    {
        var p = await Preview(Header + Line() + "\n" + Line("two", name: "Other", qty: -1)); Assert.Equal("Invalid", p.GetProperty("rows")[1].GetProperty("status").GetString());
        var response = await Send($"/api/stock/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } }); Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(0, (await Get("/api/stock/")).GetProperty("total").GetInt32());
        var dup = await Preview(Header + Line() + "\n" + Line()); Assert.Equal("Invalid", dup.GetProperty("rows")[1].GetProperty("status").GetString());
        var inconsistent = await Preview(Header + Line() + "\n" + Line("two", price: "20")); Assert.All(inconsistent.GetProperty("rows").EnumerateArray(), x => Assert.Equal("Invalid", x.GetProperty("status").GetString()));
        var precision = await Preview(Header + Line(price: "12.345")); Assert.Equal("Invalid", precision.GetProperty("rows")[0].GetProperty("status").GetString());
    }
    [Fact]
    public async Task Native_exports_roundtrip_all_lots_and_preserve_literal_text()
    {
        await Import(Header + Line(name: "=Synthetic formula text", qty: 1));
        foreach (var format in new[] { "xlsx", "csv", "json" }) {
            var response = await client.GetAsync($"/api/stock/export?scope=migration&format={format}&pageSize=1"); Assert.True(response.IsSuccessStatusCode); var bytes = await response.Content.ReadAsByteArrayAsync();
            if (format == "xlsx") { using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), false); Assert.Empty(new OpenXmlValidator().Validate(doc)); }
            var preview = await Preview(format == "xlsx" ? Convert.ToBase64String(bytes) : System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), "backup." + format); Assert.Equal("AlreadyImported", preview.GetProperty("rows")[0].GetProperty("status").GetString());
        }
        var template = await client.GetByteArrayAsync("/api/stock/import-template"); using var workbook = SpreadsheetDocument.Open(new MemoryStream(template), false); Assert.Empty(new OpenXmlValidator().Validate(workbook));
    }
    [Fact]
    public async Task Branch_role_csrf_and_preview_owner_controls_are_enforced()
    {
        var p = await Preview(Header + Line()); var product = await Import(Header + Line("two", name: "Another"));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/stock/imports/preview", new { fileName = "stock.csv", content = Header + Line() })).StatusCode);
        await Select(DevelopmentSeed.RiversideId); Assert.Equal(0, (await Get("/api/stock/")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/stock/products/{product}/history")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await Send($"/api/stock/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId); Assert.Equal(1, (await Get("/api/stock/")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/stock/export")).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/stock/imports/preview", new { fileName = "stock.csv", content = Header + Line() })).StatusCode);
    }
    [Fact]
    public async Task Export_ignores_pagination_and_dated_lot_history_is_scoped()
    {
        await Import(Header + Line("one", name: "Product A", expiry: Day(-1)) + "\n" + Line("two", name: "Product B", expiry: Day(-1)));
        var response = await client.GetAsync("/api/stock/export?tab=expired&format=csv&pageSize=1"); var csv = await response.Content.ReadAsStringAsync(); Assert.Contains("Product A", csv); Assert.Contains("Product B", csv);
        var expired = (await Get("/api/stock/?tab=expired")).GetProperty("items"); var a = expired[0]; var b = expired[1]; Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/stock/products/{a.GetProperty("productId").GetGuid()}/history?lotId={Id(b)}")).StatusCode); var history = await Get($"/api/stock/products/{a.GetProperty("productId").GetGuid()}/history?lotId={Id(a)}"); Assert.Equal(1, history.GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Fractional_source_quantities_are_preserved_to_twelve_decimals()
    {
        var preview = await Preview("Product name,Available in stock,Sale price\nSynthetic partial pack,107.49166666667 (6450 ML),400\nOther partial pack,4.99985 (1000 ML),1370");
        Assert.All(preview.GetProperty("rows").EnumerateArray(), r => Assert.Equal("Ready", r.GetProperty("status").GetString()));
        Assert.Equal(107.49166666667m, preview.GetProperty("rows")[0].GetProperty("quantity").GetDecimal()); await Commit(preview);
        var current = (await Get("/api/stock/")).GetProperty("items").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "Synthetic partial pack"); Assert.Equal(107.49166666667m, current.GetProperty("quantity").GetDecimal());
        var exported = await client.GetStringAsync("/api/stock/export?scope=migration&format=json"); var again = await Preview(exported, "precise.json"); Assert.All(again.GetProperty("rows").EnumerateArray(), r => Assert.Equal("AlreadyImported", r.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Precision_upgrade_converts_existing_milliunits_without_losing_balances()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new SalonDbContext(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite(connection, x => x.MigrationsAssembly("SalonManagement.SqliteMigrations")).Options);
        var migrator = db.GetService<IMigrator>(); await migrator.MigrateAsync("20261231104216_StockInventory");
        var branch = new Branch { Id = Guid.NewGuid(), Name = "Precision test", Code = "PRECISION", Address = "Synthetic" }; db.Branches.Add(branch);
        var product = new StockProduct { BranchId = branch.Id, Name = "Synthetic", NormalizedName = "SYNTHETIC", PackSize = 60, Unit = "ML", SalePriceMinor = 10000 }; await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"INSERT INTO StockProducts (Id,BranchId,Version,IsActive,CreatedAtUtc,UpdatedAtUtc,Name,NormalizedName,PackSize,Unit,SalePriceMinor) VALUES ({product.Id},{branch.Id},{product.Version},1,{product.CreatedAtUtc},{product.UpdatedAtUtc},{product.Name},{product.NormalizedName},{product.PackSize},{product.Unit},{product.SalePriceMinor})");
        var lot = Guid.NewGuid(); var movement = Guid.NewGuid(); var version = Guid.NewGuid(); var now = DateTime.UtcNow;
        await db.Database.ExecuteSqlAsync($"INSERT INTO StockLots (Id,BranchId,Version,IsActive,CreatedAtUtc,UpdatedAtUtc,ProductId,LotNumber,OpeningMilliunits,RemainingMilliunits,SourceSystem,SourceId,ImportFingerprint,SourceMetadataJson) VALUES ({lot},{branch.Id},{version},1,{now},{now},{product.Id},'PRECISE',3500,2250,'test','test','fingerprint','{{}}')");
        await db.Database.ExecuteSqlAsync($"INSERT INTO StockMovements (Id,BranchId,Version,IsActive,CreatedAtUtc,UpdatedAtUtc,LotId,DeltaMilliunits,Kind,Reference,Party) VALUES ({movement},{branch.Id},{version},1,{now},{now},{lot},-1250,'Bill','synthetic','synthetic')");
        await migrator.MigrateAsync(); var saved = await db.StockLots.SingleAsync(); Assert.Equal(3.5m, saved.OpeningQuantity); Assert.Equal(2.25m, saved.RemainingQuantity); Assert.Equal(-1.25m, (await db.StockMovements.SingleAsync()).DeltaQuantity);
    }

}
