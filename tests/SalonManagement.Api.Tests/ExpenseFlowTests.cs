using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using SalonManagement.Infrastructure;

namespace SalonManagement.Api.Tests;

public sealed class ExpenseFlowTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new(); private HttpClient client = null!;
    public async Task InitializeAsync()
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId);
    }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(path);
    private async Task<HttpResponseMessage> Send(string path, object input, HttpMethod? method = null)
    {
        var token = await Get("/api/auth/csrf"); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(input) };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}"); return JsonDocument.Parse(content).RootElement.Clone();
    }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    private object Input(Guid? request = null, Guid? version = null, decimal amount = 1250.25m, string date = "2026-12-30", string type = "AC Repairing") => new {
        requestId = request ?? Guid.NewGuid(), version, spentOn = date, type, amount, paymentMode = "Cash", recipient = "Local repair team", description = "Scheduled maintenance" };
    private const string Header = "Date,Type,Amount,Payment mode,Recipient,Paid by,Description,Source ID\r\n";
    private Task<JsonElement> Preview(string content, string name = "expenses.csv", bool remap = false, string dateFormat = "DayFirst") => PreviewCore(content, name, remap, dateFormat);
    private async Task<JsonElement> PreviewCore(string content, string name, bool remap, string dateFormat) => await Body(await Send("/api/expenses/imports/preview", new { fileName = name, content, sourceSystem = "legacy-salon", dateFormat, allowBranchRemap = remap }));
    private async Task<JsonElement> Commit(JsonElement preview, params int[] rows) => await Body(await Send($"/api/expenses/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = rows }));

    [Fact]
    public async Task Create_edit_filter_and_totals_are_persistent_and_versioned()
    {
        var request = Guid.NewGuid(); var expense = await Body(await Send("/api/expenses", Input(request)));
        Assert.Equal("Alex Morgan", expense.GetProperty("paidBy").GetString());
        Assert.Equal(expense.GetProperty("id").GetGuid(), (await Body(await Send("/api/expenses", Input(request)))).GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/expenses", Input(request, amount: 10))).StatusCode);
        await Body(await Send("/api/expenses", Input(date: "2026-12-29", type: "Rent", amount: 200)));
        var list = await Get("/api/expenses?from=2026-12-30&to=2026-12-30&q=repair&pageSize=1");
        Assert.Equal(1, list.GetProperty("total").GetInt32()); Assert.Equal(1250.25m, list.GetProperty("totalAmount").GetDecimal());
        var id = expense.GetProperty("id").GetGuid(); var edit = Input(request, expense.GetProperty("version").GetGuid(), amount: 1500);
        await Body(await Send($"/api/expenses/{id}", edit, HttpMethod.Put));
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/expenses/{id}", edit, HttpMethod.Put)).StatusCode);
        Assert.Equal(1700m, (await Get("/api/expenses")).GetProperty("totalAmount").GetDecimal());
        Assert.Equal(0m, (await Get("/api/billing/summary")).GetProperty("collected").GetDecimal());
    }

    [Fact]
    public async Task Expenses_enforce_branch_owner_permissions_and_csrf()
    {
        var expense = await Body(await Send("/api/expenses", Input())); var id = expense.GetProperty("id").GetGuid();
        await Select(DevelopmentSeed.RiversideId); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/expenses/{id}")).StatusCode);
        Assert.Equal(0, (await Get("/api/expenses")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/expenses", Input())).StatusCode);
        await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/expenses")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/expenses/export?format=json")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/expenses", Input())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/expenses/imports/preview", new { fileName = "x.csv", content = Header })).StatusCode);
    }

    [Fact]
    public async Task Attached_header_only_html_report_is_recognized_without_fabricating_rows()
    {
        var sample = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy-expenses-empty.xls"));
        var preview = await Preview(sample, "ExpenseReport.xls"); Assert.Equal(0, preview.GetProperty("total").GetInt32());
        Assert.Contains(preview.GetProperty("warnings").EnumerateArray(), x => x.GetString()!.Contains("no expense records"));
        Assert.Equal(HttpStatusCode.BadRequest, (await Send($"/api/expenses/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = Array.Empty<int>() })).StatusCode);
    }

    [Fact]
    public async Task Legacy_html_preserves_original_payer_mode_and_missing_description()
    {
        const string html = "<table><thead><tr><th>Date</th><th>Type</th><th>Amount</th><th>Payment mode</th><th>Recipient</th><th>Paid by</th></tr><thead><tbody><tr><td>30-12-2026</td><td>AC &amp; Repairs</td><td>1,250.50</td><td>Online bank</td><td>Service &amp; Co</td><td>Legacy Admin</td></tr></tbody></table>";
        var preview = await Preview(html, "legacy.xls"); Assert.Equal("Ready", preview.GetProperty("rows")[0].GetProperty("status").GetString());
        await Commit(preview, 2); var item = (await Get("/api/expenses")).GetProperty("items")[0];
        Assert.Equal("Legacy Admin", item.GetProperty("paidBy").GetString()); Assert.Equal("Online bank", item.GetProperty("paymentMode").GetString()); Assert.Equal("", item.GetProperty("description").GetString());
        Assert.Equal("Service & Co", item.GetProperty("recipient").GetString()); Assert.Equal(1250.50m, item.GetProperty("amount").GetDecimal());
        Assert.Equal(2, item.GetProperty("sourceRow").GetInt32());
        await Body(await Send($"/api/expenses/{item.GetProperty("id").GetGuid()}", new { requestId = item.GetProperty("requestId").GetGuid(), version = item.GetProperty("version").GetGuid(), spentOn = "2026-12-30", type = "AC & Repairs", amount = 1250.50, paymentMode = "Online bank", recipient = "Service & Co", description = "" }, HttpMethod.Put));
    }

    [Fact]
    public async Task Invalid_rows_are_flagged_and_selected_import_is_atomic()
    {
        var preview = await Preview(Header + "2026-12-30,Rent,100,Cash,Owner,Legacy Admin,Monthly rent,A1\r\n2026-12-30,Power,-20,Cash,Utility,Legacy Admin,Invalid amount,A2\r\n");
        Assert.Equal("Invalid", preview.GetProperty("rows")[1].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/expenses/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } })).StatusCode);
        Assert.Equal(0, (await Get("/api/expenses")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Commit(preview, 2)).GetProperty("imported").GetInt32());
    }

    [Fact]
    public async Task Repeated_files_and_commits_are_idempotent_and_changed_source_ids_conflict()
    {
        var content = Header + "2026-12-30,Rent,100,Cash,Owner,Legacy Admin,Monthly rent,A1\r\n";
        var preview = await Preview(content); await Commit(preview, 2);
        Assert.True((await Commit(preview, 2)).GetProperty("alreadyCommitted").GetBoolean());
        var repeat = await Preview(content); Assert.Equal("AlreadyImported", repeat.GetProperty("rows")[0].GetProperty("status").GetString());
        Assert.Equal(0, (await Commit(repeat, 2)).GetProperty("imported").GetInt32());
        var changed = await Preview(content.Replace("Monthly rent", "Changed source")); Assert.Equal("Conflict", changed.GetProperty("rows")[0].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/expenses/imports/{changed.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })).StatusCode);
        Assert.Equal(1, (await Get("/api/expenses")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task No_id_overlapping_exports_require_duplicate_review_but_can_keep_real_repeated_expenses()
    {
        const string headers = "Date,Type,Amount,Payment mode,Recipient,Paid by\r\n";
        var first = await Preview(headers + "2026-12-30,Tea,100,Cash,Shop,Admin\r\n"); await Commit(first, 2);
        var second = await Preview(headers + "2026-12-30,Tea,100,Cash,Shop,Admin\r\n\r\n");
        Assert.Equal("PossibleDuplicate", second.GetProperty("rows")[0].GetProperty("status").GetString());
        await Commit(second, 2); Assert.Equal(2, (await Get("/api/expenses")).GetProperty("total").GetInt32());
        var again = await Preview(headers + "2026-12-30,Tea,100,Cash,Shop,Admin\r\n"); Assert.Equal("AlreadyImported", again.GetProperty("rows")[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task All_export_formats_roundtrip_full_fields_and_spreadsheet_formula_text_safely()
    {
        await Body(await Send("/api/expenses", new { spentOn = "2026-12-30", type = "=2+2", amount = 10.25, paymentMode = "Cash", recipient = "+Service team", description = "Unicode 🙂, quote \"value\"\nsecond line", requestId = Guid.NewGuid() }));
        await Body(await Send("/api/expenses", Input(amount: 20, type: "'=literal text")));
        var json = await client.GetStringAsync("/api/expenses/export?format=json&pageSize=1"); using var full = JsonDocument.Parse(json); Assert.Equal(2, full.RootElement.GetProperty("records").GetArrayLength());
        var csv = await client.GetStringAsync("/api/expenses/export?format=csv"); Assert.Contains("'=2+2", csv); Assert.Contains("Description", csv);
        var html = await client.GetStringAsync("/api/expenses/export?format=xls"); Assert.Contains("<table>", html); Assert.Contains("Source metadata", html);
        await Select(DevelopmentSeed.RiversideId);
        var blocked = await Preview(csv); Assert.Equal("Invalid", blocked.GetProperty("rows")[0].GetProperty("status").GetString());
        var preview = await Preview(csv, remap: true); await Commit(preview, 2, 3);
        var rows = (await Get("/api/expenses")).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(rows, x => x.GetProperty("type").GetString() == "=2+2" && x.GetProperty("recipient").GetString() == "+Service team" && x.GetProperty("description").GetString()!.Contains("🙂"));
        Assert.Contains(rows, x => x.GetProperty("type").GetString() == "'=literal text");
        foreach (var (content, name) in new[] { (json, "backup.json"), (html, "report.xls") })
        {
            var duplicate = await Preview(content, name, true); Assert.All(duplicate.GetProperty("rows").EnumerateArray(), row => Assert.Equal("AlreadyImported", row.GetProperty("status").GetString()));
        }
    }

    [Fact]
    public async Task Date_formats_currency_and_unmapped_source_fields_are_explicit()
    {
        var content = Header.TrimEnd('\r', '\n') + ",Currency,Extra field\r\n01/02/2026,Rent,100,Cash,Owner,Legacy Admin,Notes,A1,INR,Preserved\r\n";
        var dayFirst = await Preview(content); Assert.Equal("2026-02-01", dayFirst.GetProperty("rows")[0].GetProperty("spentOn").GetString());
        var monthFirst = await Preview(content, dateFormat: "MonthFirst"); Assert.Equal("2026-01-02", monthFirst.GetProperty("rows")[0].GetProperty("spentOn").GetString());
        await Commit(dayFirst, 2); var backup = await client.GetStringAsync("/api/expenses/export?format=json"); Assert.Contains("Extra field", backup); Assert.Contains("Preserved", backup);
        var wrongCurrency = await Preview(content.Replace(",INR,", ",USD,")); Assert.Equal("Invalid", wrongCurrency.GetProperty("rows")[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Simultaneous_imports_cannot_duplicate_source_records()
    {
        var content = Header + "2026-12-30,Rent,100,Cash,Owner,Legacy Admin,Monthly rent,A1\r\n";
        var first = await Preview(content); var second = await Preview(content);
        var results = await Task.WhenAll(new[] { first, second }.Select(preview => Send($"/api/expenses/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2 } })));
        Assert.All(results, response => Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, (await Get("/api/expenses")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Malformed_files_and_invalid_manual_inputs_are_rejected()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/expenses", Input(amount: 0))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/expenses", Input(amount: 0.001m))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/expenses?from=2026-12-31&to=2026-12-01")).StatusCode);
        foreach (var input in new[] { new { fileName = "bad.csv", content = "Date,Type,Type\n" }, new { fileName = "binary.xlsx", content = "unsupported" }, new { fileName = "missing.csv", content = "Date,Type,Amount\n" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/expenses/imports/preview", input)).StatusCode);
    }
}
