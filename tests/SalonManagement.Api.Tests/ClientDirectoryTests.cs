using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class ClientDirectoryTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new(); private HttpClient client = null!;
    private const string Root = "/api/operations/clients";
    private static readonly string[] Headers = ["", "Id", "Name", "Contact number", "Your Invite Code", "First visit", "Last visit", "Last service", "Last service provider", "Last bill amount", "Gender", "Points"];
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    private async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null)
    {
        var token = (await Get("/api/auth/csrf")).GetProperty("token").GetString(); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) }; request.Headers.Add("X-CSRF-TOKEN", token); return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Body(HttpResponseMessage response) { var text = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {text}"); return JsonDocument.Parse(text).RootElement.Clone(); }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    private static Guid Id(JsonElement value) => value.GetProperty("id").GetGuid();
    private static Guid Version(JsonElement value) => value.GetProperty("version").GetGuid();
    private static string[] Row(string id = "100", string phone = "9000000001", string name = "Synthetic client", string first = "01-12-2026", string last = "01-12-2026", string amount = "200.50", string points = "7011") => ["", id, name, phone, "INV-" + id, first, last, "Service labels, with commas", "Original provider label", amount, "Male", points];
    private static byte[] Workbook(params string[][] rows)
    {
        using var output = new MemoryStream(); using (var file = SpreadsheetDocument.Create(output, SpreadsheetDocumentType.Workbook))
        {
            var wb = file.AddWorkbookPart(); wb.Workbook = new Workbook(); var sheet = wb.AddNewPart<WorksheetPart>(); var data = new SheetData(); sheet.Worksheet = new Worksheet(data); wb.Workbook.Append(new Sheets(new Sheet { Id = wb.GetIdOfPart(sheet), SheetId = 1, Name = "Sheet1" }));
            foreach (var values in new[] { Headers }.Concat(rows)) data.Append(new Row(values.Select(value => new Cell { DataType = CellValues.InlineString, InlineString = new InlineString(new Text(value)) })));
            sheet.Worksheet!.Save(); wb.Workbook!.Save();
        } return output.ToArray();
    }
    private async Task<JsonElement> Preview(byte[] file) => await Preview(Convert.ToBase64String(file), "clients.xlsx");
    private async Task<JsonElement> Preview(string content, string name = "clients.csv", bool remap = false, bool unmapped = false) => await Body(await Send(Root + "/imports/preview", new { fileName = name, content, sourceSystem = "legacy-salon", allowBranchRemap = remap, allowUnmappedAssignments = unmapped }));
    private async Task<JsonElement> Commit(JsonElement preview, params int[] rows) => await Body(await Send(Root + $"/imports/{preview.GetProperty("previewId").GetGuid()}/commit", new { requestId = Guid.NewGuid(), selectedRows = rows }));
    private async Task<JsonElement> Create(string name = "Local person", string phone = "9000000099", Guid? assigned = null) => await Body(await Send(Root, new { name, phone, gender = "Female", source = "Website", assignedEmployeeId = assigned }));

    [Fact]
    public async Task Legacy_workbook_preserves_all_summary_fields_without_fabricating_transactions()
    {
        var preview = await Preview(Workbook(Row())); Assert.Equal(1, preview.GetProperty("total").GetInt32()); Assert.Equal("Ready", preview.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.NotEmpty(preview.GetProperty("warnings").EnumerateArray());
        Assert.Equal(1, (await Commit(preview, 2)).GetProperty("imported").GetInt32());
        var rows = await Get(Root + "?includeSummary=true&clientId=100"); var row = rows.GetProperty("items")[0]; Assert.Equal("100", row.GetProperty("displayId").GetString()); Assert.Equal("INV-100", row.GetProperty("inviteCode").GetString()); Assert.Equal("2026-12-01", row.GetProperty("firstVisit").GetString()); Assert.Equal(200.50m, row.GetProperty("lastBillAmount").GetDecimal()); Assert.Equal(7011, row.GetProperty("points").GetInt32()); Assert.Equal("Legacy import", row.GetProperty("source").GetString()); Assert.Equal("", row.GetProperty("email").GetString());
        var profile = await Get(Root + $"/{Id(row)}/profile"); Assert.Contains("commas", profile.GetProperty("lastServices").GetString());
        Assert.Empty((await Get(Root + $"/{Id(row)}/history")).GetProperty("appointments").EnumerateArray()); Assert.Equal(0, (await Get("/api/billing/invoices")).GetProperty("total").GetInt32());
        Assert.Equal("AlreadyImported", (await Preview(Workbook(Row()))).GetProperty("rows")[0].GetProperty("status").GetString());
    }
    [Fact]
    public async Task Segmentation_uses_agreed_boundaries_and_keeps_never_visited_separate()
    {
        var file = Workbook(Row("201", "9000000201", last: "01-11-2026", first: "01-11-2026"), Row("202", "9000000202", last: "02-09-2026", first: "02-09-2026"), Row("203", "9000000203", last: "01-09-2026", first: "01-09-2026"), Row("204", "9000000204", first: "", last: ""));
        await Commit(await Preview(file), 2, 3, 4, 5); var segments = await Get(Root + "/segments?asOf=2026-12-31");
        Assert.Equal(5, segments.GetProperty("existing").GetInt32()); Assert.Equal(1, segments.GetProperty("active").GetInt32()); Assert.Equal(1, segments.GetProperty("churnPrediction").GetInt32()); Assert.Equal(1, segments.GetProperty("defected").GetInt32()); Assert.Equal(2, segments.GetProperty("neverVisited").GetInt32());
        Assert.Equal(1, (await Get(Root + "?includeSummary=true&segment=Churn&asOf=2026-12-31")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Detailed_filters_assignment_and_numeric_sorts_are_branch_aware()
    {
        var employee = (await Get("/api/operations/employees")).GetProperty("items")[0]; var person = await Create(assigned: Id(employee));
        var result = await Get(Root + $"?includeSummary=true&name=Local&phone=0099&email=&source=Website&gender=Female&assignedEmployeeId={Id(employee)}"); Assert.Equal(1, result.GetProperty("total").GetInt32()); Assert.Equal(employee.GetProperty("name").GetString(), result.GetProperty("items")[0].GetProperty("assignedEmployeeName").GetString());
        await Commit(await Preview(Workbook(Row("2", "9000000002", amount: "9"), Row("10", "9000000010", amount: "1000"))), 2, 3);
        var sorted = await Get(Root + "?includeSummary=true&source=Legacy%20import&sort=clientId&pageSize=1"); Assert.Equal("2", sorted.GetProperty("items")[0].GetProperty("displayId").GetString());
        Assert.Equal(1000, (await Get(Root + "?includeSummary=true&source=Legacy%20import&sort=lastBillAmount&descending=true&pageSize=1")).GetProperty("items")[0].GetProperty("lastBillAmount").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Root + "?includeSummary=true&sort=bad")).StatusCode); await Select(DevelopmentSeed.RiversideId); Assert.Equal(0, (await Get(Root + "?includeSummary=true&source=Legacy%20import")).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Root + $"/{Id(person)}/profile")).StatusCode);
    }
    [Fact]
    public async Task Invalid_and_duplicate_rows_are_blocked_atomically_while_selection_is_replay_safe()
    {
        var preview = await Preview(Workbook(Row(), Row("101", "123", name: ""))); var previewId = preview.GetProperty("previewId").GetGuid();
        Assert.Equal("Invalid", preview.GetProperty("rows")[1].GetProperty("status").GetString()); Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/imports/{previewId}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 2, 3 } })).StatusCode);
        Assert.Equal(0, (await Get(Root + "?includeSummary=true&source=Legacy%20import")).GetProperty("total").GetInt32());
        var request = Guid.NewGuid(); var payload = new { requestId = request, selectedRows = new[] { 2 } }; await Body(await Send(Root + $"/imports/{previewId}/commit", payload)); Assert.True((await Body(await Send(Root + $"/imports/{previewId}/commit", payload))).GetProperty("alreadyCommitted").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/imports/{previewId}/commit", new { requestId = Guid.NewGuid(), selectedRows = new[] { 3 } })).StatusCode);
        var duplicates = await Preview(Workbook(Row("301", "9000000301"), Row("302", "9000000301"))); Assert.Equal("Invalid", duplicates.GetProperty("rows")[1].GetProperty("status").GetString());
    }
    [Fact]
    public async Task Existing_phones_and_changed_source_ids_require_review_without_overwrites()
    {
        await Create(phone: "9000000001"); Assert.Equal("Conflict", (await Preview(Workbook(Row()))).GetProperty("rows")[0].GetProperty("status").GetString());
        await Commit(await Preview(Workbook(Row("401", "9000000401"))), 2); var changed = await Preview(Workbook(Row("401", "9000000401", amount: "999"))); Assert.Equal("Conflict", changed.GetProperty("rows")[0].GetProperty("status").GetString());
        Assert.Equal(200.50m, (await Get(Root + "?includeSummary=true&clientId=401")).GetProperty("items")[0].GetProperty("lastBillAmount").GetDecimal());
    }
    [Fact]
    public async Task Native_xlsx_csv_json_round_trips_preserve_literal_text_and_original_snapshots()
    {
        await Commit(await Preview(Workbook(Row(name: "=literal, 'text"))), 2);
        foreach (var format in new[] { "xlsx", "csv", "json" })
        {
            var response = await client.GetAsync(Root + $"/export?format={format}&includeSummary=true&source=Legacy%20import"); Assert.True(response.IsSuccessStatusCode); var bytes = await response.Content.ReadAsByteArrayAsync();
            if (format == "xlsx") { using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), false); Assert.Empty(new OpenXmlValidator().Validate(doc)); }
            var preview = await Preview(format == "xlsx" ? Convert.ToBase64String(bytes) : System.Text.Encoding.UTF8.GetString(bytes), $"clients.{format}"); Assert.Equal("AlreadyImported", preview.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal("=literal, 'text", preview.GetProperty("rows")[0].GetProperty("name").GetString());
        }
    }
    [Fact]
    public async Task Export_ignores_pagination_and_supports_authorized_selection()
    {
        var a = await Create("A", "9000000501"); var b = await Create("B", "9000000502");
        var all = await Get(Root + "/export?format=json&pageSize=1"); Assert.Equal(3, all.GetProperty("records").GetArrayLength());
        var selected = await Get(Root + $"/export?format=json&selectedIds={Id(a)},{Id(b)}"); Assert.Equal(2, selected.GetProperty("records").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Root + $"/export?format=json&selectedIds={Guid.NewGuid()}")).StatusCode);
        Assert.True((await client.GetAsync(Root + "/import-template")).IsSuccessStatusCode);
    }
    [Fact]
    public async Task Branch_remapping_and_unresolved_assignments_require_explicit_decisions()
    {
        var employee = (await Get("/api/operations/employees")).GetProperty("items")[0]; await Create(assigned: Id(employee)); var export = await (await client.GetAsync(Root + "/export?format=json&q=Local%20person")).Content.ReadAsStringAsync();
        await Select(DevelopmentSeed.RiversideId); var blocked = await Preview(export, "clients.json"); Assert.Equal("Invalid", blocked.GetProperty("rows")[0].GetProperty("status").GetString());
        var stillBlocked = await Preview(export, "clients.json", true); Assert.Equal("Conflict", stillBlocked.GetProperty("rows")[0].GetProperty("status").GetString());
        var resolved = await Preview(export, "clients.json", true, true); Assert.Equal("Ready", resolved.GetProperty("rows")[0].GetProperty("status").GetString()); await Commit(resolved, 2); Assert.Equal(JsonValueKind.Null, (await Get(Root + "?includeSummary=true&q=Local%20person")).GetProperty("items")[0].GetProperty("assignedEmployeeId").ValueKind);
    }
    [Fact]
    public async Task Role_checks_keep_import_export_archive_owner_only_and_public_dtos_private()
    {
        var employee = (await Get("/api/operations/employees")).GetProperty("items")[0]; var person = await Create(assigned: Id(employee));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Root + "/imports/preview", new { fileName = "a.csv", content = "Name,Phone" })).StatusCode);
        var employeeInput = JsonNode.Parse(employee.GetRawText())!.AsObject(); employeeInput["isActive"] = false; await Body(await Send($"/api/operations/employees/{Id(employee)}", employeeInput, HttpMethod.Put));
        await Body(await Send(Root + $"/{Id(person)}/delete", new { version = Version(person) }));
        Assert.Equal(HttpStatusCode.NoContent, (await Send("/api/auth/logout", new { })).StatusCode); await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        var basic = await Get(Root + $"/{Id(person)}"); Assert.False(basic.TryGetProperty("assignedEmployee", out _)); Assert.False(basic.TryGetProperty("importBatch", out _));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Root + "/export?format=json")).StatusCode); Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root + $"/{Id(person)}/delete", new { version = Version(person) })).StatusCode);
        var edited = JsonNode.Parse(basic.GetRawText())!.AsObject(); edited["name"] = "Reception edit"; var response = await Body(await Send(Root + $"/{Id(person)}", edited, HttpMethod.Put)); Assert.False(response.TryGetProperty("assignedEmployee", out _));
    }
    [Fact]
    public async Task Archiving_is_recoverable_versioned_and_protects_future_bookings()
    {
        var person = await Create(); var deleted = await Body(await Send(Root + $"/{Id(person)}/delete", new { version = Version(person) })); Assert.False(deleted.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/{Id(person)}/restore", new { version = Version(person) })).StatusCode); var restored = await Body(await Send(Root + $"/{Id(person)}/restore", new { version = Version(deleted) }));
        var service = (await Get("/api/operations/services")).GetProperty("items")[0]; var provider = (await Get("/api/operations/employees?kind=Provider")).GetProperty("items")[0];
        await Body(await Send("/api/operations/appointments", new { clientId = Id(person), requestId = Guid.NewGuid(), source = "Phone", items = new[] { new { serviceId = Id(service), providerId = Id(provider), startsAt = "2035-01-08T10:00:00+05:30" } } }));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/{Id(person)}/delete", new { version = Version(restored) })).StatusCode);
    }
    [Fact]
    public async Task Completed_visits_populate_summary_and_service_filters_without_counting_pending_visits()
    {
        var person = await Create(); var service = (await Get("/api/operations/services")).GetProperty("items")[0]; var provider = (await Get("/api/operations/employees?kind=Provider")).GetProperty("items")[0];
        var booking = await Body(await Send("/api/operations/appointments", new { clientId = Id(person), requestId = Guid.NewGuid(), source = "Phone", items = new[] { new { serviceId = Id(service), providerId = Id(provider), startsAt = "2026-12-28T10:00:00+05:30" } } }));
        Assert.Equal(0, (await Get(Root + $"?includeSummary=true&serviceId={Id(service)}")).GetProperty("total").GetInt32());
        var checkedIn = await Body(await Send($"/api/operations/appointments/{Id(booking)}/status", new { version = Version(booking), status = "CheckedIn" })); await Body(await Send($"/api/operations/appointments/{Id(booking)}/status", new { version = Version(checkedIn), status = "Completed" }));
        var directory = await Get(Root + $"?includeSummary=true&serviceId={Id(service)}"); Assert.Equal(1, directory.GetProperty("total").GetInt32()); Assert.Equal("2026-12-28", directory.GetProperty("items")[0].GetProperty("lastVisit").GetString()); Assert.Equal(service.GetProperty("name").GetString(), directory.GetProperty("items")[0].GetProperty("lastServices").GetString());
    }
    [Fact]
    public async Task Walk_in_invoice_summary_requires_issue_and_excludes_voided_invoices()
    {
        var person = await Create(); var service = (await Get("/api/operations/services")).GetProperty("items")[0];
        var draft = await Body(await Send("/api/billing/invoices", new { clientId = Id(person), requestId = Guid.NewGuid(), lines = new[] { new { serviceId = Id(service), quantity = 2 } } }));
        Assert.Equal(JsonValueKind.Null, (await Get(Root + $"/{Id(person)}/profile")).GetProperty("lastVisit").ValueKind);
        var issued = await Body(await Send($"/api/billing/invoices/{Id(draft)}/issue", new { version = Version(draft) }));
        var profile = await Get(Root + $"/{Id(person)}/profile"); Assert.Equal(issued.GetProperty("total").GetDecimal(), profile.GetProperty("lastBillAmount").GetDecimal()); Assert.Equal(service.GetProperty("name").GetString(), profile.GetProperty("lastServices").GetString()); Assert.Equal(1, (await Get(Root + $"?includeSummary=true&serviceId={Id(service)}")).GetProperty("total").GetInt32());
        await Body(await Send($"/api/billing/invoices/{Id(issued)}/void", new { version = Version(issued), reason = "Synthetic correction" })); Assert.Equal(JsonValueKind.Null, (await Get(Root + $"/{Id(person)}/profile")).GetProperty("lastVisit").ValueKind);
    }
    [Fact]
    public async Task Legacy_client_rows_upgrade_with_unique_codes_and_keep_existing_data()
    {
        var path = Path.Combine(Path.GetTempPath(), $"salon-client-upgrade-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new SalonDbContext(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite($"Data Source={path};Pooling=False", x => x.MigrationsAssembly("SalonManagement.SqliteMigrations")).Options);
            await db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().Single(x => x.EndsWith("_ManagementBranchDefaults")));
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Branches (Id,Code,Name,Address,TimeZoneId,CurrencyCode,IsActive,CreatedAtUtc,ScheduleRevision,InvoiceSequence,ReceiptSequence,ProfileVersion,SalonName,Phone,Email,Website,GstNumber,StartMinute,EndMinute,LogoContentType) VALUES ('33333333-3333-4333-8333-333333333333','OLD','Existing','Local','Asia/Kolkata','INR',1,'2026-01-01',0,0,0,'00000000-0000-0000-0000-000000000000','Existing','','','','',480,1200,'');");
            foreach (var suffix in new[] { "44444444-4444-4444-8444-444444444444", "55555555-5555-4555-8555-555555555555" })
                await db.Database.ExecuteSqlAsync($"INSERT INTO Clients (Id,BranchId,Version,IsActive,CreatedAtUtc,UpdatedAtUtc,Name,Phone,NormalizedPhone,Email,Address,Gender,Source,Notes) VALUES ({suffix},'33333333-3333-4333-8333-333333333333',{suffix},1,'2026-01-01','2026-01-01','Existing',{suffix},{suffix},'','','Unspecified','Walk-in','kept');");
            await db.Database.MigrateAsync(); var people = await db.Clients.ToListAsync(); Assert.Equal(2, people.Count); Assert.Equal(2, people.Select(x => x.ClientCode).Distinct().Count()); Assert.All(people, x => { Assert.StartsWith("CL-", x.ClientCode); Assert.StartsWith("IN-", x.InviteCode); Assert.Equal("kept", x.Notes); Assert.Equal("salon-workspace", x.SourceSystem); });
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
    [Fact]
    public async Task Styled_excel_dates_support_both_date_systems_and_formulas_are_rejected()
    {
        foreach (var date1904 in new[] { false, true })
        {
            using var stream = new MemoryStream(); stream.Write(Workbook(Row(date1904 ? "704" : "700", date1904 ? "9000000704" : "9000000700"))); stream.Position = 0;
            using (var doc = SpreadsheetDocument.Open(stream, true))
            {
                var wb = doc.WorkbookPart!; wb.Workbook!.WorkbookProperties = new WorkbookProperties { Date1904 = date1904 }; var styles = wb.AddNewPart<WorkbookStylesPart>(); styles.Stylesheet = new Stylesheet(new CellFormats(new CellFormat { NumberFormatId = 0 }, new CellFormat { NumberFormatId = 14 }));
                var cells = wb.WorksheetParts.Single().Worksheet!.Descendants<Row>().Last().Elements<Cell>().ToArray(); var date = new DateTime(2026, 12, 1); var serial = date1904 ? (date - new DateTime(1904, 1, 1)).TotalDays : date.ToOADate();
                foreach (var index in new[] { 5, 6 }) { cells[index].InlineString = null; cells[index].DataType = CellValues.Number; cells[index].StyleIndex = 1; cells[index].CellValue = new CellValue(serial.ToString(System.Globalization.CultureInfo.InvariantCulture)); } wb.Workbook!.Save(); wb.WorksheetParts.Single().Worksheet!.Save(); styles.Stylesheet!.Save();
            }
            var preview = await Preview(stream.ToArray()); Assert.Equal("Ready", preview.GetProperty("rows")[0].GetProperty("status").GetString()); Assert.Equal("2026-12-01", preview.GetProperty("rows")[0].GetProperty("firstVisit").GetString());
        }
        using var formula = new MemoryStream(); formula.Write(Workbook(Row())); formula.Position = 0;
        using (var doc = SpreadsheetDocument.Open(formula, true)) { doc.WorkbookPart!.WorksheetParts.Single().Worksheet!.Descendants<Row>().Last().Elements<Cell>().ElementAt(2).CellFormula = new CellFormula("1+1"); doc.WorkbookPart!.WorksheetParts.Single().Worksheet!.Save(); }
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/imports/preview", new { fileName = "bad.xlsx", content = Convert.ToBase64String(formula.ToArray()) })).StatusCode);
    }
}
