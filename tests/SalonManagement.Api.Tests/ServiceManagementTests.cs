using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using Microsoft.AspNetCore.Mvc.Testing;
using SalonManagement.Infrastructure;
using Xunit;

namespace SalonManagement.Api.Tests;

public sealed class ServiceManagementTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new(); private HttpClient client = null!;
    private const string Root = "/api/operations";
    private static readonly string[] Headers = ["Name", "Service for", "Category", "Duration", "Price", "Membership price", "Reward point"];
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(path);
    private async Task<HttpResponseMessage> Send(string path, object input, HttpMethod? method = null)
    {
        var csrf = await Get("/api/auth/csrf"); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(input) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}"); return JsonDocument.Parse(content).RootElement.Clone();
    }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    private async Task<JsonElement> Preview(string content, string file = "services.csv", bool remap = false) => await Body(await Send(Root + "/services/imports/preview", new { fileName = file, content, sourceSystem = "legacy-salon", allowBranchRemap = remap }));
    private async Task<JsonElement> Commit(JsonElement preview, params int[] selected) => await Body(await Send(Root + $"/services/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = selected }));
    private static string Csv(params string[] rows) => string.Join(',', Headers) + "\n" + string.Join('\n', rows) + "\n";
    private async Task<Guid> Category() => (await Get(Root + "/categories"))[0].GetProperty("id").GetGuid();
    private async Task<JsonElement> Service(string name = "Test service", string code = "TEST", int duration = 1, decimal price = 10) => await Body(await Send(Root + "/services", new { name, code, categoryId = await Category(), durationMinutes = duration, price, membershipPrice = price, rewardPoints = 5, audience = "Women", hideOnWebsite = true }));
    // Mirrors the source workbook's inline-string, no-cell-reference layout.
    private static byte[] Workbook(params string[][] rows)
    {
        using var output = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(output, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
        {
            var wb = document.AddWorkbookPart(); wb.Workbook = new Workbook(); var sheet = wb.AddNewPart<WorksheetPart>(); var data = new SheetData(); sheet.Worksheet = new Worksheet(data);
            wb.Workbook.Append(new Sheets(new Sheet { Id = wb.GetIdOfPart(sheet), SheetId = 1, Name = "Sheet1" }));
            foreach (var values in new[] { Headers }.Concat(rows)) data.Append(new Row(values.Select(value => new Cell { DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString, InlineString = new InlineString(new Text(value)) })));
            sheet.Worksheet.Save(); wb.Workbook.Save();
        }
        return output.ToArray();
    }

    [Fact]
    public async Task Native_workbook_import_preserves_repeated_names_short_and_zero_durations()
    {
        var file = Workbook(["FACE", "Men & Women", "Skin", "1 Min", "100", "90", "10"], ["FACE", "Women", "Waxing", "3 Min", "200", "180", "20"], ["Consultation", "Everyone", "Skin", "0 Min", "0", "0", "0"]);
        var preview = await Preview(Convert.ToBase64String(file), "source.xlsx"); Assert.Equal(3, preview.GetProperty("services").GetInt32()); Assert.Equal(2, preview.GetProperty("newCategories").GetArrayLength());
        Assert.All(preview.GetProperty("rows").EnumerateArray(), row => Assert.Equal("Ready", row.GetProperty("status").GetString()));
        Assert.NotEmpty(preview.GetProperty("rows")[2].GetProperty("warnings").EnumerateArray());
        var result = await Commit(preview, 2, 3, 4); Assert.Equal(3, result.GetProperty("imported").GetInt32()); Assert.Equal(2, result.GetProperty("categoriesCreated").GetInt32());
        var list = await Get(Root + "/services?q=FACE"); Assert.Equal(2, list.GetProperty("total").GetInt32()); Assert.Equal(2, list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("code").GetString()).Distinct().Count());
        Assert.All((await Preview(Convert.ToBase64String(file), "source.xlsx")).GetProperty("rows").EnumerateArray(), row => Assert.Equal("AlreadyImported", row.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task List_filters_and_numeric_sorting_work_with_stable_pagination()
    {
        await Service("Sort small", "SMALL", price: 0.25m); await Service("Sort large", "LARGE", price: 1000.50m);
        var list = await Get(Root + "/services?q=Sort&sort=price&descending=true&pageSize=1&audience=Women");
        Assert.Equal(2, list.GetProperty("total").GetInt32()); Assert.Equal("Sort large", list.GetProperty("items")[0].GetProperty("name").GetString());
        Assert.Equal("Sort small", (await Get(Root + "/services?q=Sort&sort=price&descending=true&pageSize=1&page=2")).GetProperty("items")[0].GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Root + "/services?sort=unsupported")).StatusCode);
    }

    [Fact]
    public async Task Category_modal_queries_create_rename_and_recoverable_deletion_are_supported()
    {
        var category = await Body(await Send(Root + "/categories", new { name = "Unused category" })); var id = category.GetProperty("id").GetGuid();
        var renamed = await Body(await Send(Root + $"/categories/{id}", new { name = "Renamed category", version = category.GetProperty("version").GetGuid() }, HttpMethod.Put));
        Assert.Equal(1, (await Get(Root + "/categories/search?q=Renamed&pageSize=10")).GetProperty("total").GetInt32());
        var deleted = await Body(await Send(Root + $"/categories/{id}/delete", new { version = renamed.GetProperty("version").GetGuid() })); Assert.False(deleted.GetProperty("isActive").GetBoolean());
        var restored = await Body(await Send(Root + $"/categories/{id}/restore", new { version = deleted.GetProperty("version").GetGuid() })); Assert.True(restored.GetProperty("isActive").GetBoolean());
        var hair = (await Get(Root + "/categories" )).EnumerateArray().Single(x => x.GetProperty("name").GetString() == "Hair");
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/categories/{hair.GetProperty("id").GetGuid()}/delete", new { version = hair.GetProperty("version").GetGuid() })).StatusCode);
    }

    [Fact]
    public async Task Service_delete_is_recoverable_and_stale_versions_are_rejected()
    {
        var service = await Service(); var id = service.GetProperty("id").GetGuid();
        var deleted = await Body(await Send(Root + $"/services/{id}/delete", new { version = service.GetProperty("version").GetGuid() }));
        Assert.False(deleted.GetProperty("isActive").GetBoolean()); Assert.Equal(1, (await Get(Root + "/services?active=false")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/services/{id}/restore", new { version = service.GetProperty("version").GetGuid() })).StatusCode);
        Assert.True((await Body(await Send(Root + $"/services/{id}/restore", new { version = deleted.GetProperty("version").GetGuid() }))).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Zero_duration_can_be_billed_but_cannot_be_scheduled()
    {
        var service = await Service(duration: 0, price: 100); var lookup = await Get(Root + "/lookups");
        var provider = lookup.GetProperty("employees").EnumerateArray().Single(x => x.GetProperty("kind").GetString() == "Provider").GetProperty("id").GetGuid();
        var clientId = (await Get(Root + "/clients")).GetProperty("items")[0].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/appointments/check", new { requestId = Guid.NewGuid(), clientId, items = new[] { new { serviceId = service.GetProperty("id").GetGuid(), providerId = provider, startsAt = "2030-01-07T10:00:00+05:30" } } })).StatusCode);
        var invoice = await Body(await Send("/api/billing/invoices", new { requestId = Guid.NewGuid(), clientId, lines = new[] { new { serviceId = service.GetProperty("id").GetGuid(), quantity = 1 } } }));
        Assert.Equal(100m, invoice.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task XLSX_CSV_JSON_roundtrip_full_fields_and_literal_formula_text()
    {
        await Service("=Roundtrip", "ROUND1", price: 0.1234m); await Service("'=Roundtrip", "ROUND2", price: 100);
        var files = new List<(string Content, string Name)>();
        foreach (var format in new[] { "xlsx", "csv", "json" })
        {
            var response = await client.GetAsync(Root + $"/services/export?format={format}&q=Roundtrip&pageSize=1"); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var bytes = await response.Content.ReadAsByteArrayAsync();
            if (format == "xlsx")
            {
                using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), false); Assert.Empty(new OpenXmlValidator().Validate(doc));
                Assert.DoesNotContain(doc.WorkbookPart!.WorksheetParts.First().Worksheet!.Descendants<Cell>(), cell => cell.CellFormula is not null);
                files.Add((Convert.ToBase64String(bytes), "export.xlsx"));
            }
            else files.Add((System.Text.Encoding.UTF8.GetString(bytes), "export." + format));
        }
        await Select(DevelopmentSeed.RiversideId);
        var blocked = await Preview(files[0].Content, files[0].Name); Assert.All(blocked.GetProperty("rows").EnumerateArray(), row => Assert.Equal("Invalid", row.GetProperty("status").GetString()));
        await Commit(await Preview(files[0].Content, files[0].Name, true), 2, 3);
        var list = await Get(Root + "/services?q=Roundtrip"); Assert.Equal(2, list.GetProperty("total").GetInt32());
        Assert.Contains(list.GetProperty("items").EnumerateArray(), x => x.GetProperty("name").GetString() == "'=Roundtrip");
        Assert.Contains(list.GetProperty("items").EnumerateArray(), x => x.GetProperty("price").GetDecimal() == 0.1234m && x.GetProperty("hideOnWebsite").GetBoolean());
        foreach (var file in files.Skip(1)) Assert.All((await Preview(file.Content, file.Name, true)).GetProperty("rows").EnumerateArray(), row => Assert.Equal("AlreadyImported", row.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Canonical_JSON_includes_and_restores_categories_without_services()
    {
        await Body(await Send(Root + "/categories", new { name = "Only unused" })); var json = await client.GetStringAsync(Root + "/services/export?format=json");
        using var document = JsonDocument.Parse(json); Assert.Contains(document.RootElement.GetProperty("categories").EnumerateArray(), x => x.GetProperty("name").GetString() == "Only unused");
        // A category-only backup is valid and requires explicit selection just like service rows.
        var backup = JsonSerializer.Serialize(new { schema = "salon.services.v1", records = Array.Empty<object>(), categories = new[] { new { name = "Only unused", isActive = true } } });
        await Select(DevelopmentSeed.RiversideId); var preview = await Preview(backup, "categories.json"); Assert.True(preview.GetProperty("rows")[0].GetProperty("categoryOnly").GetBoolean());
        Assert.Equal(1, (await Commit(preview, 2)).GetProperty("categoriesCreated").GetInt32());
    }

    [Fact]
    public async Task Invalid_selected_rows_roll_back_categories_and_services()
    {
        var preview = await Preview(Csv("Valid,Men & Women,New category,1 Min,100,100,1", "Invalid,Women,Other category,5 Min,-5,0,0"));
        Assert.Equal("Invalid", preview.GetProperty("rows")[1].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/services/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } })).StatusCode);
        Assert.Equal(0, (await Get(Root + "/categories/search?q=New category")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Commit(preview, 2)).GetProperty("imported").GetInt32());
        Assert.True((await Commit(preview, 2)).GetProperty("alreadyCommitted").GetBoolean());
    }

    [Fact]
    public async Task Source_id_conflicts_duplicate_codes_and_role_branch_boundaries_are_enforced()
    {
        var csv = string.Join(',', Headers) + ",Code,Source ID\nExternal,Men & Women,Hair,5 Min,100,90,10,EXTERNAL,source-1\n";
        await Commit(await Preview(csv), 2); var conflict = await Preview(csv.Replace(",100,", ",101,")); Assert.Equal("Conflict", conflict.GetProperty("rows")[0].GetProperty("status").GetString());
        var duplicate = await Preview(csv + "Different,Women,Hair,5 Min,20,20,1,EXTERNAL,source-2\n"); Assert.Equal("Invalid", duplicate.GetProperty("rows")[1].GetProperty("status").GetString());
        var service = await Service(); await Select(DevelopmentSeed.RiversideId); Assert.Equal(HttpStatusCode.NotFound, (await Send(Root + $"/services/{service.GetProperty("id").GetGuid()}/delete", new { version = service.GetProperty("version").GetGuid() })).StatusCode);
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Root + "/services")).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Root + "/services/export")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root + "/services/imports/preview", new { fileName = "test.csv", content = csv })).StatusCode);
    }

    [Fact]
    public async Task Workbook_formulas_and_unknown_formats_are_rejected_without_execution()
    {
        var bytes = Workbook(["Formula", "Women", "Hair", "5 Min", "100", "100", "0"]);
        using var stream = new MemoryStream(); await stream.WriteAsync(bytes); stream.Position = 0;
        using (var doc = SpreadsheetDocument.Open(stream, true)) { var cell = doc.WorkbookPart!.WorksheetParts.First().Worksheet!.Descendants<Row>().Last().Elements<Cell>().First(); cell.CellFormula = new CellFormula("1+1"); doc.WorkbookPart.WorksheetParts.First().Worksheet!.Save(); }
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/services/imports/preview", new { fileName = "formula.xlsx", content = Convert.ToBase64String(stream.ToArray()) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/services/imports/preview", new { fileName = "bad.csv", content = "Name,Price\nMissing fields,10" })).StatusCode);
    }
}
