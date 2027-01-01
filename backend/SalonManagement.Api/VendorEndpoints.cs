using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record VendorQuery(string? Q = null, bool? Active = null, string? Sort = null, bool Descending = false, int? Page = null, int? PageSize = null);
internal static class VendorEndpoints
{
    public static void ValidateProfile(VendorInput input) { Validate(input); Check(Clean(input.Name).Length > 0, "Vendor name is required."); Phone(input.Phone); Email(input.Email); }
    public static object View(ProductVendor v) => new { v.Id, v.Version, v.Name, v.Phone, v.Email, v.Address, v.GstNumber, v.CompanyDetails, v.IsActive, v.SourceSystem, v.SourceRecordId };
    public static void MapVendors(this WebApplication app) {
        var r = app.MapGroup("/api/vendors").RequireAuthorization(p => p.RequireRole(Roles.Owner)).AddEndpointFilter(Filter);
        r.MapGet("/", List); r.MapGet("/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(View(await Find<ProductVendor>(db, Branch(c).Id, id))));
        r.MapPost("/", (VendorInput input, HttpContext c, SalonDbContext db) => Save(null, input, c, db));
        r.MapPut("/{id:guid}", (Guid id, VendorInput input, HttpContext c, SalonDbContext db) => Save(id, input, c, db));
        r.MapPost("/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => Archive(id, input, false, c, db));
        r.MapPost("/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => Archive(id, input, true, c, db));
        r.MapGet("/{id:guid}/profile", Profile);
        r.MapGet("/{id:guid}/purchases", async (Guid id, string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db) => { await Find<ProductVendor>(db, Branch(c).Id, id); return await PurchaseEndpoints.List(q, id, page, pageSize, c, db); });
        r.MapGet("/export", Export);
        r.MapGet("/import-template", () => Results.File(SpreadsheetTables.Write(VendorFiles.TemplateHeaders, [], "Vendors"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "vendors-template.xlsx"));
        r.MapPost("/imports/preview", Preview); r.MapPost("/imports/{id:guid}/commit", Commit);
    }
    static async Task<List<ProductVendor>> Read(SalonDbContext db, Guid branch, VendorQuery q) {
        Check(await db.ProductVendors.CountAsync(x => x.BranchId == branch) <= 50000, "This branch exceeds the interactive vendor limit. Use a batched report.");
        var query = db.ProductVendors.AsNoTracking().Where(x => x.BranchId == branch); if (q.Active != null) query = query.Where(x => x.IsActive == q.Active);
        var rows = await query.ToListAsync(); if (!string.IsNullOrWhiteSpace(q.Q)) rows = rows.Where(x => string.Join(' ', x.Name, x.Phone, x.NormalizedPhone, x.Email, x.Address, x.GstNumber, x.CompanyDetails).Contains(q.Q.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        Func<ProductVendor, string> key = (q.Sort ?? "name") switch { "name" => x => x.Name.ToUpperInvariant(), "phone" => x => x.NormalizedPhone, "email" => x => x.Email.ToUpperInvariant(), "address" => x => x.Address.ToUpperInvariant(), "gstNumber" => x => x.GstNumber, _ => throw new OperationFailure(400, "Choose a supported vendor sort column.") };
        return (q.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy(x => x.Id).ToList();
    }
    static async Task<IResult> List([AsParameters] VendorQuery q, HttpContext c, SalonDbContext db) { var rows = await Read(db, Branch(c).Id, q); var (page, size) = Paging(q.Page, q.PageSize); return Results.Ok(new { items = rows.Skip((page - 1) * size).Take(size).Select(View), total = rows.Count, page, pageSize = size }); }
    static void Apply(ProductVendor v, VendorInput input) { v.Name = Clean(input.Name); v.Phone = Clean(input.Phone); v.NormalizedPhone = Phone(input.Phone); v.Email = Clean(input.Email); v.Address = Clean(input.Address); v.GstNumber = Clean(input.GstNumber); v.CompanyDetails = Clean(input.CompanyDetails); v.IsActive = input.IsActive; Touch(v); }
    static async Task<IResult> Save(Guid? id, VendorInput input, HttpContext c, SalonDbContext db) {
        ValidateProfile(input); var b = Branch(c).Id; await using var tx = await LockSchedule(db, b); var v = id == null ? new ProductVendor { BranchId = b } : await Find<ProductVendor>(db, b, id.Value); if (id != null) Version(v, input.Version);
        var phone = Phone(input.Phone); Check(!await db.ProductVendors.AnyAsync(x => x.BranchId == b && x.Id != v.Id && x.NormalizedPhone == phone), "A vendor with this contact already exists, including archived vendors.", 409);
        Apply(v, input); if (id == null) db.ProductVendors.Add(v); Audit(db, c, id == null ? "vendors.created" : "vendors.updated"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(View(v));
    }
    static async Task<IResult> Archive(Guid id, VersionInput input, bool active, HttpContext c, SalonDbContext db) { await using var tx = await LockSchedule(db, Branch(c).Id); var v = await Find<ProductVendor>(db, Branch(c).Id, id); Version(v, input.Version); v.IsActive = active; Touch(v); Audit(db, c, active ? "vendors.restored" : "vendors.archived"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(View(v)); }
    static async Task<IResult> Profile(Guid id, HttpContext c, SalonDbContext db) {
        var b = Branch(c).Id; await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable); var v = await Find<ProductVendor>(db, b, id);
        var purchases = await db.StockPurchases.AsNoTracking().Where(x => x.BranchId == b && x.VendorId == id).Select(x => new { x.CurrencyCode, x.TotalMinor, x.PaidMinor }).ToListAsync();
        var totals = purchases.GroupBy(x => x.CurrencyCode).Select(g => new { currencyCode = g.Key, purchaseCount = g.Count(), purchased = g.Sum(x => (decimal)x.TotalMinor) / 100m, paid = g.Sum(x => (decimal)x.PaidMinor) / 100m, due = g.Sum(x => (decimal)Math.Max(0, x.TotalMinor - x.PaidMinor)) / 100m, credit = g.Sum(x => (decimal)Math.Max(0, x.PaidMinor - x.TotalMinor)) / 100m, netBalance = g.Sum(x => (decimal)x.TotalMinor - x.PaidMinor) / 100m }).ToList();
        await tx.CommitAsync(); return Results.Ok(new { vendor = View(v), purchaseCount = purchases.Count, totalsByCurrency = totals });
    }
    static async Task<IResult> Export([AsParameters] VendorQuery q, string? format, HttpContext c, SalonDbContext db) {
        Choice(format ?? "xlsx", "xlsx", "csv", "json"); var records = await Read(db, Branch(c).Id, q); Check(records.Count <= 5000, "Export at most 5,000 matching vendors; narrow the filters.");
        var rows = records.Select(v => new[] { v.Name, v.Phone, v.Email, v.Address, v.GstNumber, v.CompanyDetails, v.IsActive.ToString(), v.SourceSystem, v.SourceRecordId ?? v.Id.ToString(), v.BranchId.ToString(), v.SourceMetadataJson, VendorFiles.Schema }).ToList();
        var bytes = format == "json" ? Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { schema = VendorFiles.Schema, records = rows.Select(row => VendorFiles.Headers.Zip(row).ToDictionary(x => x.First, x => x.Second)) })) : format == "csv" ? Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(VendorFiles.Headers, rows))).ToArray() : SpreadsheetTables.Write(VendorFiles.Headers, rows, "Vendors");
        Check(bytes.Length <= 5000000, "Export exceeds 5 MB; narrow the filters."); Audit(db, c, "vendors.exported"); await db.SaveChangesAsync(); return Results.File(bytes, format == "json" ? "application/json" : format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "vendors." + (format ?? "xlsx"));
    }
    static ProductVendor? Match(VendorRow r, List<ProductVendor> vendors) => vendors.FirstOrDefault(v => v.SourceSystem == r.SourceSystem && (v.SourceRecordId == r.SourceId || v.SourceRecordId == null && v.Id.ToString().Equals(r.SourceId, StringComparison.OrdinalIgnoreCase))) ?? vendors.FirstOrDefault(v => v.NormalizedPhone == Phone(r.Input.Phone));
    static VendorInput Desired(VendorRow r, ProductVendor? v) => r.Input with { Email = r.HasEmail ? r.Input.Email : v?.Email ?? "", Address = r.HasAddress ? r.Input.Address : v?.Address ?? "", GstNumber = r.HasGst ? r.Input.GstNumber : v?.GstNumber ?? "", CompanyDetails = r.HasCompany ? r.Input.CompanyDetails : v?.CompanyDetails ?? "", IsActive = r.HasActive ? r.Input.IsActive : v?.IsActive ?? true };
    static bool Same(ProductVendor v, VendorInput input) => v.Name == input.Name && v.Phone == input.Phone && v.Email == input.Email && v.Address == input.Address && v.GstNumber == input.GstNumber && v.CompanyDetails == input.CompanyDetails && v.IsActive == input.IsActive;
    static string Status(VendorRow r, List<ProductVendor> vendors) {
        if (r.Errors.Count > 0) return "Invalid"; var v = Match(r, vendors); var input = Desired(r, v);
        if (vendors.Any(x => x.Id != v?.Id && x.NormalizedPhone == Phone(r.Input.Phone))) return "Conflict";
        if (v == null) return r.TargetId != null ? "Conflict" : vendors.Any(x => x.Name.Equals(input.Name, StringComparison.OrdinalIgnoreCase)) ? "PossibleDuplicate" : "Ready";
        if (Same(v, input)) return "AlreadyImported";
        if (v.SourceRecordId != null && (v.SourceSystem != r.SourceSystem || v.SourceRecordId != r.SourceId)) return "Conflict";
        return r.UpdateMatched && r.TargetId == v.Id && r.TargetVersion == v.Version ? "ReadyUpdate" : "Conflict";
    }
    static async Task<IResult> Preview(VendorFileInput input, HttpContext c, SalonDbContext db) {
        var b = Branch(c).Id; var rows = VendorFiles.Parse(input, b.ToString()); var vendors = await db.ProductVendors.Where(x => x.BranchId == b).ToListAsync();
        rows = rows.Select(r => { var v = r.Errors.Count == 0 ? Match(r, vendors) : null; return r with { TargetId = v?.Id, TargetVersion = v?.Version }; }).ToList();
        foreach (var group in rows.Where(x => x.TargetId != null).GroupBy(x => x.TargetId).Where(g => g.Count() > 1)) foreach (var r in group) r.Errors.Add("Multiple rows resolve to one existing vendor.");
        var batch = new VendorImportBatch { BranchId = b, UserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, FileName = Path.GetFileName(input.FileName), RowsJson = JsonSerializer.Serialize(new { schema = "vendors.preview.v1", rows }) }; db.VendorImportBatches.Add(batch); Audit(db, c, "vendors.import-previewed"); await db.SaveChangesAsync();
        return Results.Ok(new { previewId = batch.Id, total = rows.Count, warnings = new[] { "Imports create/update vendor profiles only. Purchases, stock, payments and balances are not imported or fabricated.", "Contacts support 7–15 digits and identify vendors within a branch. Duplicate names with different contacts are allowed; Possible duplicate rows require manual selection.", "Matched updates require an explicit choice and an unchanged preview version. Missing optional columns preserve existing values; explicit blank columns clear them.", "Archived contacts remain reserved. Export All vendors to include archived profiles; purchase documents use a separate migration." }, rows = rows.Select(r => { var effective = Desired(r, r.Errors.Count == 0 ? Match(r, vendors) : null); return new { r.Row, effective.Name, effective.Phone, effective.Email, effective.Address, effective.GstNumber, effective.CompanyDetails, r.TargetId, r.Errors, status = Status(r, vendors) }; }) });
    }
    static async Task<IResult> Commit(Guid id, StockCommitInput input, HttpContext c, SalonDbContext db) {
        Validate(input); Check(input.RequestId != Guid.Empty && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Choose distinct rows and a request ID."); var b = Branch(c).Id; await using var tx = await LockSchedule(db, b); var batch = await Find<VendorImportBatch>(db, b, id); Check(batch.UserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the previewing user can commit this import.", 403); var selection = JsonSerializer.Serialize(input.SelectedRows.Order());
        if (batch.CommittedAtUtc != null) { Check(batch.RequestId == input.RequestId && batch.SelectionJson == selection, "This preview was already committed with another request or selection.", 409); return Results.Ok(new { saved = batch.SavedCount, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "Preview expired. Preview again.", 409); Check(!await db.VendorImportBatches.AnyAsync(x => x.BranchId == b && x.RequestId == input.RequestId), "Request ID belongs to another import.", 409);
        using var stored = JsonDocument.Parse(batch.RowsJson); Check(stored.RootElement.GetProperty("schema").GetString() == "vendors.preview.v1", "Preview format changed. Preview the file again.", 409); var rows = stored.RootElement.GetProperty("rows").Deserialize<List<VendorRow>>()!.Where(x => input.SelectedRows.Contains(x.Row)).ToList(); Check(rows.Count == input.SelectedRows.Count, "Selection differs from this preview.");
        var vendors = await db.ProductVendors.Where(x => x.BranchId == b).ToListAsync(); var saved = 0; var skipped = 0;
        foreach (var r in rows) { var status = Status(r, vendors); Check(status is "Ready" or "ReadyUpdate" or "PossibleDuplicate" or "AlreadyImported", $"Row {r.Row} is invalid, changed or conflicts. Nothing was imported; preview again.", 409); if (status == "AlreadyImported") { skipped++; continue; } var v = Match(r, vendors); var desired = Desired(r, v); if (v == null) { v = new ProductVendor { BranchId = b }; vendors.Add(v); db.ProductVendors.Add(v); } Apply(v, desired); v.SourceSystem = r.SourceSystem; v.SourceRecordId = r.SourceId; v.SourceMetadataJson = r.Metadata; saved++; }
        batch.SavedCount = saved; batch.SelectionJson = selection; batch.RequestId = input.RequestId; batch.CommittedAtUtc = DateTime.UtcNow; Touch(batch); Audit(db, c, "vendors.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { saved, skipped, alreadyCommitted = false });
    }
}
