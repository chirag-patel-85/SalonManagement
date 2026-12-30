using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static class ExpenseEndpoints
{
    public static void MapExpenses(this WebApplication app)
    {
        var routes = app.MapGroup("/api/expenses").RequireAuthorization(p => p.RequireRole(Roles.Owner)).AddEndpointFilter(Filter);
        routes.MapGet("", List);
        routes.MapGet("/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(View(await Find<Expense>(db, Branch(c).Id, id))));
        routes.MapPost("", (ExpenseInput input, HttpContext c, SalonDbContext db) => Save(null, input, c, db));
        routes.MapPut("/{id:guid}", (Guid id, ExpenseInput input, HttpContext c, SalonDbContext db) => Save(id, input, c, db));
        routes.MapGet("/types", async (string? q, HttpContext c, SalonDbContext db) =>
        {
            var query = db.Expenses.Where(x => x.BranchId == Branch(c).Id);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Type.ToUpper().Contains(q.Trim().ToUpper()));
            return Results.Ok(await query.Select(x => x.Type).Distinct().OrderBy(x => x).Take(20).ToListAsync());
        });
        routes.MapGet("/export", Export);
        routes.MapPost("/imports/preview", Preview);
        routes.MapPost("/imports/{id:guid}/commit", Commit);
    }

    private static object View(Expense x) => new { x.Id, x.Version, x.RequestId, x.SpentOn, x.Type, amount = x.AmountMinor / 100m, x.PaymentMode, x.Recipient,
        x.PaidBy, x.Description, x.CurrencyCode, x.RecordedByUserId, x.CreatedAtUtc, x.UpdatedAtUtc, x.SourceSystem, x.SourceRecordId,
        x.SourceFileName, x.SourceRow, x.SourceCreatedAtUtc, x.ImportBatchId };
    private static IQueryable<Expense> Query(DateOnly? from, DateOnly? to, string? type, string? paymentMode, string? q, Guid branch, SalonDbContext db)
    {
        Check(from is null || from.Value.Year is >= 1900 and <= 2100, "From date must be between 1900 and 2100.");
        Check(to is null || to.Value.Year is >= 1900 and <= 2100, "To date must be between 1900 and 2100.");
        Check(from is null || to is null || from <= to, "From date must not follow the to date.");
        var query = db.Expenses.Where(x => x.BranchId == branch);
        if (from is not null) query = query.Where(x => x.SpentOn >= from);
        if (to is not null) query = query.Where(x => x.SpentOn <= to);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Type.ToUpper() == type.Trim().ToUpper());
        if (!string.IsNullOrWhiteSpace(paymentMode)) query = query.Where(x => x.PaymentMode.ToUpper() == paymentMode.Trim().ToUpper());
        if (!string.IsNullOrWhiteSpace(q)) { var term = q.Trim().ToUpper(); query = query.Where(x => x.Type.ToUpper().Contains(term) || x.Recipient.ToUpper().Contains(term) || x.PaidBy.ToUpper().Contains(term) || x.Description.ToUpper().Contains(term) || x.PaymentMode.ToUpper().Contains(term)); }
        return query;
    }
    private static async Task<IResult> List(DateOnly? from, DateOnly? to, string? type, string? paymentMode, string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = Query(from, to, type, paymentMode, q, Branch(c).Id, db); var (number, size) = Paging(page, pageSize);
        var total = await query.CountAsync(); var amount = await query.SumAsync(x => (long?)x.AmountMinor) ?? 0;
        var items = await query.OrderByDescending(x => x.SpentOn).ThenByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new { items = items.Select(View), total, page = number, pageSize = size, totalAmount = amount / 100m, Branch(c).CurrencyCode });
    }
    private static void Fingerprints(Expense item)
    {
        item.MatchFingerprint = ExpenseFiles.Fingerprint(item.SpentOn, item.Type, item.AmountMinor, item.PaymentMode, item.Recipient, item.PaidBy, item.CurrencyCode);
        item.ContentFingerprint = ExpenseFiles.Fingerprint(item.SpentOn, item.Type, item.AmountMinor, item.PaymentMode, item.Recipient, item.PaidBy, item.CurrencyCode, item.Description);
    }
    private static async Task<IResult> Save(Guid? id, ExpenseInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(input.RequestId != Guid.Empty, "A request ID is required.");
        Check(input.SpentOn.Year is >= 1900 and <= 2100, "Choose an expense date between 1900 and 2100.");
        Check(decimal.Round(input.Amount, 2) == input.Amount, "Amount must have at most two decimal places.");
        Check(Clean(input.Type).Length > 0 && Clean(input.Recipient).Length > 0 && Clean(input.PaymentMode).Length > 0, "Type, payment mode and recipient are required.");
        var branch = Branch(c); var payload = JsonSerializer.Serialize(input with { Version = null });
        await using var tx = await LockSchedule(db, branch.Id);
        if (id is null)
        {
            var prior = await db.Expenses.SingleOrDefaultAsync(x => x.BranchId == branch.Id && x.RequestId == input.RequestId);
            if (prior is not null) { Check(prior.CreatePayload == payload, "This request ID belongs to another expense.", 409); return Results.Ok(View(prior)); }
        }
        var item = id is null ? new Expense { BranchId = branch.Id, RequestId = input.RequestId, CreatePayload = payload } : await Find<Expense>(db, branch.Id, id.Value);
        if (id is not null) { Version(item, input.Version); Check(item.RequestId == input.RequestId, "Keep the original expense request ID.", 409); }
        Check(Clean(input.Description).Length > 0 || item.ImportBatchId is not null, "Description is required for new and manually entered expenses.");
        item.SpentOn = input.SpentOn; item.Type = Clean(input.Type); item.AmountMinor = (long)(input.Amount * 100); item.PaymentMode = Clean(input.PaymentMode);
        item.Recipient = Clean(input.Recipient); item.Description = Clean(input.Description);
        if (id is null)
        {
            item.PaidBy = await db.Users.Where(x => x.Id == c.User.FindFirstValue(ClaimTypes.NameIdentifier)).Select(x => x.DisplayName).SingleAsync();
            item.RecordedByUserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!; item.CurrencyCode = branch.CurrencyCode; item.SourceRecordId = item.Id.ToString(); db.Expenses.Add(item);
        }
        Touch(item); Fingerprints(item); Audit(db, c, id is null ? "expenses.created" : "expenses.edited");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return id is null ? Results.Created($"/api/expenses/{item.Id}", View(item)) : Results.Ok(View(item));
    }

    private static Dictionary<string, string> ExportRecord(Expense x, Branch branch) => new()
    {
        ["Date"] = x.SpentOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["Type"] = x.Type, ["Amount"] = (x.AmountMinor / 100m).ToString("0.00", CultureInfo.InvariantCulture),
        ["Payment mode"] = x.PaymentMode, ["Recipient"] = x.Recipient, ["Paid by"] = x.PaidBy, ["Description"] = x.Description,
        ["Expense ID"] = x.Id.ToString(), ["Branch"] = branch.Code, ["Currency"] = x.CurrencyCode, ["Source system"] = x.SourceSystem, ["Source ID"] = x.SourceRecordId,
        ["Source file"] = x.SourceFileName, ["Source row"] = x.SourceRow?.ToString(CultureInfo.InvariantCulture) ?? "", ["Source created at"] = x.SourceCreatedAtUtc?.ToString("O") ?? "",
        ["Created at"] = x.CreatedAtUtc.ToString("O"), ["Updated at"] = x.UpdatedAtUtc.ToString("O"), ["Recorded by user ID"] = x.RecordedByUserId,
        ["Import batch ID"] = x.ImportBatchId?.ToString() ?? "", ["Source metadata"] = x.SourceMetadataJson, ["Schema version"] = ExpenseFiles.Schema
    };
    private static async Task<IResult> Export(DateOnly? from, DateOnly? to, string? type, string? paymentMode, string? q, string? format, HttpContext c, SalonDbContext db)
    {
        format ??= "csv"; Choice(format, "csv", "xls", "json"); var branch = Branch(c);
        var query = Query(from, to, type, paymentMode, q, branch.Id, db);
        Check(await query.CountAsync() <= 50000, "Export at most 50,000 rows at once. Narrow the date range and export additional batches.");
        var records = (await query.AsNoTracking().OrderBy(x => x.SpentOn).ThenBy(x => x.Id).ToListAsync()).Select(x => ExportRecord(x, branch)).ToList();
        string content; string contentType;
        if (format == "json") { content = JsonSerializer.Serialize(new { schema = ExpenseFiles.Schema, exportedAtUtc = DateTime.UtcNow, branch = branch.Code, currency = branch.CurrencyCode, records }); contentType = "application/json; charset=utf-8"; }
        else
        {
            var table = new[] { ExpenseFiles.Headers }.Concat(records.Select(record => ExpenseFiles.Headers.Select(header => header == "Amount" ? record[header] : ExpenseFiles.SpreadsheetText(record[header])).ToArray()));
            content = format == "csv" ? ExpenseFiles.Csv(table) : ExpenseFiles.Html(table); contentType = format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.ms-excel; charset=utf-8";
        }
        Audit(db, c, "expenses.exported"); await db.SaveChangesAsync();
        return Results.File(Encoding.UTF8.GetBytes(content), contentType, $"Expenses_{branch.Code}_{from?.ToString("yyyy-MM-dd") ?? "all"}_to_{to?.ToString("yyyy-MM-dd") ?? "all"}.{format}");
    }

    private sealed record Existing(Guid Id, string SourceSystem, string SourceRecordId, string MatchFingerprint, string ContentFingerprint);
    private static async Task<List<Existing>> ExistingRows(List<ExpenseImportRow> rows, Guid branch, SalonDbContext db)
    {
        var ids = rows.Select(x => x.SourceId).Distinct().ToArray(); var matches = rows.Select(x => x.MatchFingerprint).Distinct().ToArray();
        return await db.Expenses.Where(x => x.BranchId == branch && (ids.Contains(x.SourceRecordId) || matches.Contains(x.MatchFingerprint)))
            .Select(x => new Existing(x.Id, x.SourceSystem, x.SourceRecordId, x.MatchFingerprint, x.ContentFingerprint)).ToListAsync();
    }
    private static string Status(ExpenseImportRow row, List<Existing> existing)
    {
        if (row.Errors.Count > 0) return "Invalid";
        var exact = existing.FirstOrDefault(x => x.SourceSystem == row.SourceSystem && x.SourceRecordId == row.SourceId);
        return exact is not null ? exact.ContentFingerprint == row.ContentFingerprint ? "AlreadyImported" : "Conflict"
            : existing.Any(x => x.MatchFingerprint == row.MatchFingerprint) ? "PossibleDuplicate" : "Ready";
    }
    private static async Task<IResult> Preview(ExpenseFileInput input, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c); var (rows, warnings) = ExpenseFiles.Parse(input, branch.CurrencyCode, branch.Code);
        var batch = new ExpenseImportBatch { BranchId = branch.Id, FileName = Path.GetFileName(input.FileName.Replace('\\', '/')), FileFingerprint = ExpenseFiles.Hash(input.Content),
            SourceSystem = input.SourceSystem, PreviewedByUserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, RowsJson = JsonSerializer.Serialize(rows), WarningsJson = JsonSerializer.Serialize(warnings) };
        var existing = await ExistingRows(rows, branch.Id, db); var seen = new HashSet<string>();
        var preview = rows.Select(row =>
        {
            var status = Status(row, existing); var sameFileMatch = !seen.Add(row.MatchFingerprint);
            if (sameFileMatch && status == "Ready") status = "PossibleDuplicate";
            return new { row.Row, row.SpentOn, row.Type, amount = row.AmountMinor / 100m, row.PaymentMode, row.Recipient, row.PaidBy, row.Description,
                row.SourceSystem, row.SourceId, row.Errors, warnings = row.Warnings.Concat(sameFileMatch ? ["An identical expense appears earlier in this file. Review whether both are genuine."] : Array.Empty<string>()), status };
        }).ToList();
        if (rows.Any(x => x.SourceId.StartsWith("file-", StringComparison.Ordinal))) warnings.Add("Some source rows have no stable ID. Repeated identical files are detected; review possible duplicates in overlapping exports. Select duplicate rows only when they represent separate real expenses.");
        batch.WarningsJson = JsonSerializer.Serialize(warnings); db.ExpenseImportBatches.Add(batch); Audit(db, c, "expenses.import-previewed"); await db.SaveChangesAsync();
        return Results.Ok(new { previewId = batch.Id, fileName = batch.FileName, branch.Name, branch.CurrencyCode, warnings, rows = preview,
            readyCount = preview.Count(x => x.status == "Ready"), errorCount = preview.Count(x => x.status is "Invalid" or "Conflict"), total = rows.Count });
    }
    private static async Task<IResult> Commit(Guid id, ExpenseCommitInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(input.RequestId != Guid.Empty, "A request ID is required.");
        Check(input.SelectedRows.Count > 0 && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Select at least one row, with no duplicate selections.");
        var branch = Branch(c); await using var tx = await LockSchedule(db, branch.Id);
        var batch = await Find<ExpenseImportBatch>(db, branch.Id, id);
        Check(batch.PreviewedByUserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the user who previewed this file can commit it.", 403);
        var selection = JsonSerializer.Serialize(input.SelectedRows.Order().ToArray());
        if (batch.CommittedAtUtc is not null) { Check(batch.SelectedRowsJson == selection, "This preview was already committed with a different selection.", 409); return Results.Ok(new { imported = batch.ImportedCount, skipped = input.SelectedRows.Count - batch.ImportedCount, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "This preview expired. Preview the file again.", 409);
        Check(!await db.ExpenseImportBatches.AnyAsync(x => x.BranchId == branch.Id && x.CommitRequestId == input.RequestId && x.Id != id), "This request ID belongs to another import.", 409);
        var all = JsonSerializer.Deserialize<List<ExpenseImportRow>>(batch.RowsJson)!;
        var selected = all.Where(x => input.SelectedRows.Contains(x.Row)).ToList(); Check(selected.Count == input.SelectedRows.Count, "The selected row numbers do not match this preview.");
        var existing = await ExistingRows(selected, branch.Id, db); var imported = 0; var skipped = 0;
        foreach (var row in selected)
        {
            var status = Status(row, existing);
            Check(status is not "Invalid" and not "Conflict", $"Row {row.Row} has validation errors or its source ID conflicts with an existing expense. Nothing was imported.", 409);
            if (status == "AlreadyImported") { skipped++; continue; }
            var item = new Expense { BranchId = branch.Id, RequestId = Guid.NewGuid(), SpentOn = row.SpentOn, Type = row.Type, AmountMinor = row.AmountMinor,
                PaymentMode = row.PaymentMode, Recipient = row.Recipient, PaidBy = row.PaidBy, Description = row.Description, CurrencyCode = row.Currency,
                RecordedByUserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, SourceSystem = row.SourceSystem, SourceRecordId = row.SourceId,
                SourceFileName = batch.FileName, SourceRow = row.Row, SourceMetadataJson = row.SourceMetadataJson, SourceCreatedAtUtc = row.SourceCreatedAtUtc,
                MatchFingerprint = row.MatchFingerprint, ContentFingerprint = row.ContentFingerprint, ImportBatchId = batch.Id };
            db.Expenses.Add(item); imported++;
        }
        batch.ImportedCount = imported; batch.CommittedAtUtc = DateTime.UtcNow; batch.CommitRequestId = input.RequestId; batch.SelectedRowsJson = selection; Touch(batch);
        Audit(db, c, "expenses.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { imported, skipped, alreadyCommitted = false });
    }
}
