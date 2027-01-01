using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class VendorTests : IAsyncLifetime
{
    readonly SalonFactory factory = new(); HttpClient client = null!;
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null) { var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); using var r = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) }; r.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(r); }
    static async Task<JsonElement> Body(HttpResponseMessage r) { var s = await r.Content.ReadAsStringAsync(); Assert.True(r.IsSuccessStatusCode, $"{r.StatusCode}: {s}"); return JsonDocument.Parse(s).RootElement.Clone(); }
    async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" })); async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    static Guid Id(JsonElement x) => x.GetProperty("id").GetGuid(); static Guid V(JsonElement x) => x.GetProperty("version").GetGuid();
    static object Input(string name = "Synthetic vendor", string phone = "9000000555", Guid? version = null) => new { name, phone, email = "vendor@example.test", address = "Local industrial area", gstNumber = "SYN-GST", companyDetails = "Synthetic company details", version };
    async Task<JsonElement> Add(string name = "Synthetic vendor", string phone = "9000000555") => await Body(await Send("/api/vendors/", Input(name, phone)));
    const string Header = "Vendor name,Contact number,Email,Address,GST number,Company details\n";
    async Task<JsonElement> Preview(string content, bool updateMatched = false, string filename = "vendors.csv", bool remap = false) => await Body(await Send("/api/vendors/imports/preview", new { fileName = filename, content, updateMatched, allowBranchRemap = remap }));
    async Task<JsonElement> Commit(JsonElement preview, int[]? rows = null, Guid? request = null) => await Body(await Send($"/api/vendors/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = request ?? Guid.NewGuid(), selectedRows = rows ?? preview.GetProperty("rows").EnumerateArray().Where(r => r.GetProperty("status").GetString() is "Ready" or "ReadyUpdate").Select(r => r.GetProperty("row").GetInt32()).ToArray() }));
    async Task<JsonElement> Purchase(JsonElement vendor, string number = "SYN-001", decimal paid = 50) {
        var products = await Get("/api/products/"); JsonElement product;
        if (products.GetProperty("total").GetInt32() == 0) product = await Body(await Send("/api/products/", new { name = "Synthetic vendor stock", mrp = 100, volume = 100, unit = "ML" })); else product = products.GetProperty("items")[0];
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata")));
        return await Body(await Send("/api/purchases/", new { requestId = Guid.NewGuid(), invoiceNumber = number, purchasedOn = date, vendorId = Id(vendor), vendorVersion = V(vendor), amountPaid = paid, lines = new[] { new { productId = Id(product), productVersion = V(product), quantity = 2, unitPrice = 80, salePrice = 100 } } }));
    }
    [Fact]
    public async Task Vendor_fields_persist_with_versioned_edit_and_duplicate_contact_validation()
    {
        var v = await Add(phone: "+91 90000 00555"); var saved = await Get($"/api/vendors/{Id(v)}"); Assert.Equal("vendor@example.test", saved.GetProperty("email").GetString()); Assert.Equal("Synthetic company details", saved.GetProperty("companyDetails").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/vendors/", Input("Other", "919000000555"))).StatusCode); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/vendors/{Id(v)}", Input(version: Guid.NewGuid()), HttpMethod.Put)).StatusCode);
        var changed = await Body(await Send($"/api/vendors/{Id(v)}", Input("Renamed supplier", "+91 90000 00555", V(v)), HttpMethod.Put)); Assert.Equal("Renamed supplier", changed.GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/vendors/", new { name = "Bad", phone = "123", email = "bad" })).StatusCode);
    }
    [Fact]
    public async Task Editing_vendor_preserves_posted_purchase_snapshots_and_links_future_receipts()
    {
        var v = await Add(); var original = await Purchase(v); v = await Body(await Send($"/api/vendors/{Id(v)}", Input("Updated supplier", "9000000556", V(v)), HttpMethod.Put));
        var old = await Get($"/api/purchases/{Id(original)}"); Assert.Equal("Synthetic vendor", old.GetProperty("vendorName").GetString()); Assert.Equal("9000000555", old.GetProperty("vendorPhone").GetString()); Assert.Equal(Id(v), old.GetProperty("vendorId").GetGuid());
        var current = await Purchase(v, "SYN-002", 200); Assert.Equal("Updated supplier", current.GetProperty("vendorName").GetString()); var profile = await Get($"/api/vendors/{Id(v)}/profile"); Assert.Equal(2, profile.GetProperty("purchaseCount").GetInt32()); var t = profile.GetProperty("totalsByCurrency")[0]; Assert.Equal(320m, t.GetProperty("purchased").GetDecimal()); Assert.Equal(250m, t.GetProperty("paid").GetDecimal()); Assert.Equal(110m, t.GetProperty("due").GetDecimal()); Assert.Equal(40m, t.GetProperty("credit").GetDecimal()); Assert.Equal(70m, t.GetProperty("netBalance").GetDecimal()); Assert.Equal(2, (await Get($"/api/vendors/{Id(v)}/purchases")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Archive_removes_purchase_selection_without_deleting_receipts_or_stock()
    {
        var v = await Add(); await Purchase(v); v = await Body(await Send($"/api/vendors/{Id(v)}/delete", new { version = V(v) })); Assert.Equal(0, (await Get("/api/purchases/vendors")).GetProperty("total").GetInt32()); Assert.Equal(1, (await Get($"/api/vendors/{Id(v)}/profile")).GetProperty("purchaseCount").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/vendors/", Input())).StatusCode); Assert.Equal(2m, (await Get("/api/stock/")).GetProperty("items")[0].GetProperty("quantity").GetDecimal());
        v = await Body(await Send($"/api/vendors/{Id(v)}/restore", new { version = V(v) })); Assert.True(v.GetProperty("isActive").GetBoolean()); Assert.Equal(1, (await Get("/api/purchases/vendors")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Imports_are_atomic_and_replay_safe_without_fabricating_purchases()
    {
        var p = await Preview(Header + "Imported,9000000011,import@example.test,Address,GST,Company\nInvalid,1,bad,,,\nDuplicate,9000000011,,,,"); Assert.Equal("Invalid", p.GetProperty("rows")[1].GetProperty("status").GetString()); Assert.Equal("Invalid", p.GetProperty("rows")[2].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/vendors/imports/{p.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } })).StatusCode); Assert.Equal(0, (await Get("/api/vendors/")).GetProperty("total").GetInt32()); var request = Guid.NewGuid(); await Commit(p, [2], request); await Commit(p, [2], request); var again = await Preview(Header + "Imported,9000000011,import@example.test,Address,GST,Company"); Assert.Equal("AlreadyImported", again.GetProperty("rows")[0].GetProperty("status").GetString());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); Assert.Equal(1, await db.ProductVendors.CountAsync()); Assert.Equal(0, await db.StockPurchases.CountAsync()); Assert.Equal(0, await db.StockMovements.CountAsync());
    }
    [Fact]
    public async Task Matched_import_requires_explicit_update_preserves_omitted_fields_and_rechecks_versions()
    {
        var v = await Add(); const string csv = "Name,Contact\nImported rename,9000000555"; Assert.Equal("Conflict", (await Preview(csv)).GetProperty("rows")[0].GetProperty("status").GetString()); var preview = await Preview(csv, true); Assert.Equal("ReadyUpdate", preview.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal("vendor@example.test", preview.GetProperty("rows")[0].GetProperty("email").GetString()); await Commit(preview); v = await Get($"/api/vendors/{Id(v)}"); Assert.Equal("vendor@example.test", v.GetProperty("email").GetString()); Assert.Equal("SYN-GST", v.GetProperty("gstNumber").GetString());
        var stale = await Preview(csv.Replace("Imported rename", "Second rename"), true); await Body(await Send($"/api/vendors/{Id(v)}", Input("Manual change", version: V(v)), HttpMethod.Put)); Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/vendors/imports/{stale.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
    }
    [Fact]
    public async Task Duplicate_names_with_distinct_contacts_require_review_instead_of_merging()
    {
        await Add(); var p = await Preview("Name,Contact\nSynthetic vendor,9000000666"); Assert.Equal("PossibleDuplicate", p.GetProperty("rows")[0].GetProperty("status").GetString()); await Commit(p, [2]); Assert.Equal(2, (await Get("/api/vendors/")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Native_exports_roundtrip_literal_text_formatted_contacts_and_all_optional_fields()
    {
        await Add("=Literal supplier", "+91 90000 00555"); foreach (var format in new[] { "xlsx", "csv", "json" }) { var bytes = await client.GetByteArrayAsync($"/api/vendors/export?format={format}"); if (format == "xlsx") { using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), false); Assert.Empty(new OpenXmlValidator().Validate(doc)); } var p = await Preview(format == "xlsx" ? Convert.ToBase64String(bytes) : System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), filename: "vendors." + format); Assert.Equal("AlreadyImported", p.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal("+91 90000 00555", p.GetProperty("rows")[0].GetProperty("phone").GetString()); }
        var template = await client.GetByteArrayAsync("/api/vendors/import-template"); using var workbook = SpreadsheetDocument.Open(new MemoryStream(template), false); Assert.Empty(new OpenXmlValidator().Validate(workbook));
    }
    [Fact]
    public async Task Search_sort_pagination_and_export_include_all_matching_vendors()
    {
        await Add("Alpha", "9000000001"); var b = await Add("Beta", "9000000002"); Assert.Equal("Beta", (await Get("/api/vendors/?sort=name&descending=true&pageSize=1")).GetProperty("items")[0].GetProperty("name").GetString()); Assert.Equal(2, (await Get("/api/vendors/?q=industrial")).GetProperty("total").GetInt32()); var csv = await client.GetStringAsync("/api/vendors/export?format=csv&pageSize=1"); Assert.Contains("Alpha", csv); Assert.Contains("Beta", csv); await Body(await Send($"/api/vendors/{Id(b)}/delete", new { version = V(b) })); Assert.Equal(1, (await Get("/api/vendors/?active=false")).GetProperty("total").GetInt32()); Assert.Equal(2, (await Get("/api/vendors/")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Branch_role_csrf_and_import_remapping_are_enforced()
    {
        var v = await Add(); var backup = await client.GetStringAsync("/api/vendors/export?format=json"); Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/vendors/", Input("Other", "9000000044"))).StatusCode); await Select(DevelopmentSeed.RiversideId); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/vendors/{Id(v)}/profile")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/vendors/{Id(v)}/purchases")).StatusCode); Assert.Equal("Invalid", (await Preview(backup, filename: "vendors.json")).GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal("Ready", (await Preview(backup, filename: "vendors.json", remap: true)).GetProperty("rows")[0].GetProperty("status").GetString());
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/vendors/")).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/vendors/export")).StatusCode);
    }
    [Fact]
    public async Task Linked_vendor_is_enriched_in_place_and_summary_keeps_currencies_separate()
    {
        var v = await Add(); var first = await Purchase(v, "ONE"); var second = await Purchase(v, "TWO"); using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>(); await db.StockPurchases.Where(x => x.Id == Id(second)).ExecuteUpdateAsync(x => x.SetProperty(p => p.CurrencyCode, "USD")); }
        var preview = await Preview("Name,Contact,Email\nSynthetic vendor,9000000555,new@example.test", true); await Commit(preview); var profile = await Get($"/api/vendors/{Id(v)}/profile"); Assert.Equal("new@example.test", profile.GetProperty("vendor").GetProperty("email").GetString()); Assert.Equal(2, profile.GetProperty("totalsByCurrency").GetArrayLength()); Assert.Equal(Id(v), (await Get($"/api/purchases/{Id(first)}")).GetProperty("vendorId").GetGuid()); Assert.Equal(1, (await Get("/api/vendors/")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Vendor_created_by_stock_receipt_appears_in_directory_and_can_be_enriched()
    {
        var product = await Body(await Send("/api/products/", new { name = "Receipt vendor stock", mrp = 100, volume = 50, unit = "ML" }));
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata")));
        var receipt = await Body(await Send("/api/purchases/", new { requestId = Guid.NewGuid(), invoiceNumber = "CREATED-WITH-RECEIPT", purchasedOn = date, vendorName = "Receipt-created supplier", vendorPhone = "9000000777", vendorGstNumber = "OLD-GST", lines = new[] { new { productId = Id(product), productVersion = V(product), quantity = 1, unitPrice = 80, salePrice = 100 } } }));
        var vendorId = receipt.GetProperty("vendorId").GetGuid(); var vendor = await Get($"/api/vendors/{vendorId}");
        await Body(await Send($"/api/vendors/{vendorId}", Input("Directory-enriched supplier", "9000000777", V(vendor)), HttpMethod.Put));
        Assert.Equal(1, (await Get("/api/vendors/")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Get($"/api/vendors/{vendorId}/profile")).GetProperty("purchaseCount").GetInt32());
        var saved = await Get($"/api/purchases/{Id(receipt)}"); Assert.Equal("Receipt-created supplier", saved.GetProperty("vendorName").GetString()); Assert.Equal("OLD-GST", saved.GetProperty("vendorGstNumber").GetString());
    }

}
