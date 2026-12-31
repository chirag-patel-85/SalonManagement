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

internal sealed record ProductQuery(string? Q = null, bool? Active = null, string? Unit = null, string? Sort = null, bool Descending = false, int? Page = null, int? PageSize = null);
internal static class ProductEndpoints
{
    public static readonly string[] Units = ["ML", "L", "GRAM", "PCS", "PKT", "MG"];
    public static string Unit(string s) => Clean(s).ToUpperInvariant() switch { "GRAMS" => "GRAM", "PIECES" => "PCS", "PACKETS" => "PKT", var u => u };
    static long Minor(decimal value) => (long)(value * 100);
    static decimal? Money(long? value) => value / 100m;
    public static void ValidateProfile(ProductInput input, bool allowUnknown = false) {
        Validate(allowUnknown && string.IsNullOrWhiteSpace(input.Unit) ? input with { Unit = "UNKNOWN" } : input); Check(Clean(input.Name).Length > 0, "Product name is required."); Check(allowUnknown || input.Mrp != null, "MRP is required for a new product.");
        Check(input.Mrp is null || decimal.Round(input.Mrp.Value, 2) == input.Mrp, "MRP supports two decimal places."); Check(input.SalePrice is null || decimal.Round(input.SalePrice.Value, 2) == input.SalePrice, "Sale price supports two decimal places.");
        Check(input.Volume > 0 || allowUnknown && input.Volume == 0, "Volume must be greater than zero."); Check(decimal.Round(input.Volume, 12) == input.Volume, "Volume supports twelve decimal places.");
        Check(Units.Contains(Unit(input.Unit)) || allowUnknown && Clean(input.Unit).Length <= 20, "Choose a supported unit."); Check(!Clean(input.Barcode).Any(char.IsControl), "Barcode must not contain control characters.");
    }
    public static void MapProducts(this WebApplication app) {
        var r = app.MapGroup("/api/products").RequireAuthorization().AddEndpointFilter(Filter);
        r.MapGet("/", List); r.MapGet("/units", () => Results.Ok(Units));
        r.MapGet("/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => { var p = await Find<StockProduct>(db, Branch(c).Id, id); return Results.Ok(View(p, await Locked(db, p))); });
        r.MapPost("/", (ProductInput input, HttpContext c, SalonDbContext db) => Save(null, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPut("/{id:guid}", (Guid id, ProductInput input, HttpContext c, SalonDbContext db) => Save(id, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => Archive(id, input, false, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => Archive(id, input, true, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapGet("/export", Export).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapGet("/import-template", () => Results.File(SpreadsheetTables.Write(ProductFiles.TemplateHeaders, [], "Products"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "products-template.xlsx")).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/imports/preview", Preview).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/imports/{id:guid}/commit", Commit).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }
    static object View(StockProduct p, bool packLocked = false) => new { p.Id, p.Version, p.Name, mrp = Money(p.MrpMinor), volume = p.PackSize, p.Unit, p.Barcode, p.RewardPoints, salePrice = p.SalePriceMinor / 100m, p.IsActive, packLocked, p.SourceSystem, p.SourceRecordId };
    static async Task<bool> Locked(SalonDbContext db, StockProduct p) => await db.StockLots.AnyAsync(x => x.BranchId == p.BranchId && x.ProductId == p.Id) || await db.InvoiceLines.AnyAsync(x => x.BranchId == p.BranchId && x.ProductId == p.Id);
    static async Task<List<StockProduct>> Read(SalonDbContext db, Guid branch, ProductQuery q) {
        Check(await db.StockProducts.CountAsync(x => x.BranchId == branch) <= 50000, "This branch exceeds the interactive product limit. Use a batched report.");
        var query = db.StockProducts.AsNoTracking().Where(x => x.BranchId == branch);
        if (q.Active != null) query = query.Where(x => x.IsActive == q.Active);
        if (!string.IsNullOrWhiteSpace(q.Q)) { var term = q.Q.Trim().ToUpperInvariant(); query = query.Where(x => x.NormalizedName.Contains(term) || x.NormalizedBarcode != null && x.NormalizedBarcode.Contains(term)); }
        if (!string.IsNullOrWhiteSpace(q.Unit)) query = query.Where(x => x.Unit == Unit(q.Unit));
        var rows = await query.ToListAsync(); Func<StockProduct, object> key = (q.Sort ?? "name") switch { "name" => x => x.NormalizedName, "mrp" => x => x.MrpMinor ?? -1, "volume" => x => x.PackSize, "rewardPoints" => x => x.RewardPoints, "barcode" => x => x.Barcode, "salePrice" => x => x.SalePriceMinor, _ => throw new OperationFailure(400, "Choose a supported product sort column.") };
        return (q.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy(x => x.Id).ToList();
    }
    static async Task<IResult> List([AsParameters] ProductQuery query, HttpContext c, SalonDbContext db) { var rows = await Read(db, Branch(c).Id, query); var (page, size) = Paging(query.Page, query.PageSize); return Results.Ok(new { items = rows.Skip((page - 1) * size).Take(size).Select(p => View(p)), total = rows.Count, page, pageSize = size }); }
    static void Apply(StockProduct p, ProductInput input) { p.Name = Clean(input.Name); p.NormalizedName = p.Name.ToUpperInvariant(); p.MrpMinor = input.Mrp is null ? null : Minor(input.Mrp.Value); p.PackSize = input.Volume; p.Unit = Unit(input.Unit); p.Barcode = Clean(input.Barcode); p.NormalizedBarcode = p.Barcode.Length > 0 ? p.Barcode.ToUpperInvariant() : null; p.RewardPoints = input.RewardPoints; if (input.SalePrice != null) p.SalePriceMinor = Minor(input.SalePrice.Value); p.IsActive = input.IsActive; Touch(p); }
    static async Task<IResult> Save(Guid? id, ProductInput input, HttpContext c, SalonDbContext db) {
        ValidateProfile(input, id != null); await using var tx = await LockSchedule(db, Branch(c).Id); var p = id == null ? new StockProduct { BranchId = Branch(c).Id } : await Find<StockProduct>(db, Branch(c).Id, id.Value); var locked = id != null && await Locked(db, p);
        if (id != null) Version(p, input.Version);
        Check(!locked || p.PackSize == input.Volume && p.Unit == Unit(input.Unit), "Volume and unit are locked after stock or invoice activity. Create a separate product for a different pack.", 409);
        if (id == null) p.SalePriceMinor = Minor(input.SalePrice ?? input.Mrp!.Value); Apply(p, input); if (id == null) db.StockProducts.Add(p);
        Audit(db, c, id == null ? "products.created" : "products.updated"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(View(p, locked));
    }
    static async Task<IResult> Archive(Guid id, VersionInput input, bool active, HttpContext c, SalonDbContext db) { await using var tx = await LockSchedule(db, Branch(c).Id); var p = await Find<StockProduct>(db, Branch(c).Id, id); Version(p, input.Version); p.IsActive = active; Touch(p); Audit(db, c, active ? "products.restored" : "products.archived"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(View(p)); }
    static string N(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);
    static async Task<IResult> Export([AsParameters] ProductQuery query, string? format, HttpContext c, SalonDbContext db) {
        Choice(format ?? "xlsx", "xlsx", "csv", "json"); var items = await Read(db, Branch(c).Id, query); Check(items.Count <= 5000, "Export at most 5,000 matching products; narrow the filters.");
        var rows = items.Select(p => new[] { p.Name, p.MrpMinor == null ? "" : N(p.MrpMinor.Value / 100m), N(p.PackSize), p.Unit, p.RewardPoints.ToString(CultureInfo.InvariantCulture), p.Barcode, N(p.SalePriceMinor / 100m), p.IsActive.ToString(), p.SourceSystem, p.SourceRecordId ?? p.Id.ToString(), p.BranchId.ToString(), Branch(c).CurrencyCode, p.SourceMetadataJson, ProductFiles.Schema }).ToList();
        var bytes = format == "json" ? Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { schema = ProductFiles.Schema, records = rows.Select(row => ProductFiles.Headers.Zip(row).ToDictionary(x => x.First, x => x.Second)) })) : format == "csv" ? Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(ProductFiles.Headers, rows))).ToArray() : SpreadsheetTables.Write(ProductFiles.Headers, rows, "Products");
        Check(bytes.Length <= 5000000, "Export exceeds 5 MB; narrow the filters."); Audit(db, c, "products.exported"); await db.SaveChangesAsync(); return Results.File(bytes, format == "json" ? "application/json" : format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "products." + (format ?? "xlsx"));
    }
    static StockProduct? Match(ProductRow r, List<StockProduct> products) => products.FirstOrDefault(p => p.SourceSystem == r.SourceSystem && (p.SourceRecordId == r.SourceId || p.SourceRecordId == null && p.Id.ToString().Equals(r.SourceId, StringComparison.OrdinalIgnoreCase))) ?? products.FirstOrDefault(p => p.NormalizedName == r.Input.Name.ToUpperInvariant()) ?? products.FirstOrDefault(p => r.Input.Barcode.Length > 0 && p.NormalizedBarcode == r.Input.Barcode.ToUpperInvariant());
    static ProductInput Desired(ProductRow r, StockProduct? p) => r.Input with { Mrp = r.HasMrp ? r.Input.Mrp : Money(p?.MrpMinor), Barcode = r.HasBarcode ? r.Input.Barcode : p?.Barcode ?? "", RewardPoints = r.HasReward ? r.Input.RewardPoints : p?.RewardPoints ?? 0, SalePrice = r.Input.SalePrice ?? (p == null ? r.Input.Mrp ?? 0 : p.SalePriceMinor / 100m), IsActive = r.HasActive ? r.Input.IsActive : p?.IsActive ?? true };
    static bool Same(StockProduct p, ProductInput v) => p.Name == Clean(v.Name) && Money(p.MrpMinor) == v.Mrp && p.PackSize == v.Volume && p.Unit == Unit(v.Unit) && p.Barcode == Clean(v.Barcode) && p.RewardPoints == v.RewardPoints && p.SalePriceMinor / 100m == v.SalePrice && p.IsActive == v.IsActive;
    static string Status(ProductRow r, List<StockProduct> products, HashSet<Guid> locked) {
        if (r.Errors.Count > 0) return "Invalid"; var p = Match(r, products); var desired = Desired(r, p);
        if (products.Any(x => x.Id != p?.Id && (x.NormalizedName == r.Input.Name.ToUpperInvariant() || r.Input.Barcode.Length > 0 && x.NormalizedBarcode == r.Input.Barcode.ToUpperInvariant()))) return "Conflict";
        // Different names whose trailing pack labels vary need explicit reconciliation, not guessed merging.
        var stem = System.Text.RegularExpressions.Regex.Replace(r.Input.Name, @"\s*\([\d.,]+\s+[A-Za-z]+\)$", "").Trim();
        if (p == null && products.Any(x => x.PackSize == r.Input.Volume && x.Unit == Unit(r.Input.Unit) && System.Text.RegularExpressions.Regex.Replace(x.Name, @"\s*\([\d.,]+\s+[A-Za-z]+\)$", "").Trim().Equals(stem, StringComparison.OrdinalIgnoreCase))) return "Conflict";
        if (p == null) return r.TargetId == null ? "Ready" : "Conflict";
        if (Same(p, desired)) return "AlreadyImported";
        if (locked.Contains(p.Id) && (p.PackSize != desired.Volume || p.Unit != Unit(desired.Unit))) return "Conflict";
        if (p.SourceRecordId != null && (p.SourceSystem != r.SourceSystem || p.SourceRecordId != r.SourceId)) return "Conflict";
        return r.UpdateMatched && r.TargetId == p.Id && r.TargetVersion == p.Version ? "ReadyUpdate" : "Conflict";
    }
    static async Task<HashSet<Guid>> LockedIds(SalonDbContext db, Guid b) => (await db.StockLots.Where(x => x.BranchId == b).Select(x => x.ProductId).Union(db.InvoiceLines.Where(x => x.BranchId == b && x.ProductId != null).Select(x => x.ProductId!.Value)).Distinct().ToListAsync()).ToHashSet();
    static async Task<IResult> Preview(ProductFileInput input, HttpContext c, SalonDbContext db) {
        var b = Branch(c); var rows = ProductFiles.Parse(input, b.Id.ToString(), b.CurrencyCode); var products = await db.StockProducts.Where(x => x.BranchId == b.Id).ToListAsync(); var locked = await LockedIds(db, b.Id);
        rows = rows.Select(row => { var p = Match(row, products); return row with { TargetId = p?.Id, TargetVersion = p?.Version }; }).ToList();
        foreach (var g in rows.Where(x => x.TargetId != null).GroupBy(x => x.TargetId).Where(g => g.Count() > 1)) foreach (var row in g) row.Errors.Add("Multiple rows resolve to the same existing product.");
        var batch = new ProductImportBatch { BranchId = b.Id, UserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, FileName = Path.GetFileName(input.FileName), RowsJson = JsonSerializer.Serialize(new { schema = "products.preview.v2", rows }) }; db.ProductImportBatches.Add(batch); Audit(db, c, "products.import-previewed"); await db.SaveChangesAsync();
        return Results.Ok(new { previewId = batch.Id, total = rows.Count, warnings = new[] { "Catalogue imports do not add stock, create invoices or credit reward balances.", "New products default sale price to MRP when no sale price is supplied. Updating MRP leaves an existing sale price unchanged unless explicitly supplied.", "Matched updates require your explicit choice and an unchanged preview version. Pack volume/unit cannot change after stock or invoice activity. Conflicting names, barcodes or pack labels require reconciliation.", "Unknown MRP and original source metadata are retained in native backups. Import product masters before stock and map consistent names/units." }, rows = rows.Select(r => new { r.Row, r.Input.Name, mrp = Desired(r, Match(r, products)).Mrp, r.Input.Volume, r.Input.Unit, r.Input.Barcode, r.Input.RewardPoints, salePrice = Desired(r, Match(r, products)).SalePrice, r.TargetId, r.Errors, status = Status(r, products, locked) }) });
    }
    static async Task<IResult> Commit(Guid id, StockCommitInput input, HttpContext c, SalonDbContext db) {
        Validate(input); Check(input.RequestId != Guid.Empty && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Choose distinct rows and a request ID."); var b = Branch(c).Id; await using var tx = await LockSchedule(db, b); var batch = await Find<ProductImportBatch>(db, b, id); Check(batch.UserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the previewing user can commit this import.", 403); var selection = JsonSerializer.Serialize(input.SelectedRows.Order());
        if (batch.CommittedAtUtc != null) { Check(batch.RequestId == input.RequestId && batch.SelectionJson == selection, "This preview was committed with a different request or selection.", 409); return Results.Ok(new { saved = batch.SavedCount, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "Preview expired. Preview again.", 409); Check(!await db.ProductImportBatches.AnyAsync(x => x.BranchId == b && x.RequestId == input.RequestId), "Request ID belongs to another import.", 409);
        using var stored = JsonDocument.Parse(batch.RowsJson); Check(stored.RootElement.ValueKind == JsonValueKind.Object && stored.RootElement.GetProperty("schema").GetString() == "products.preview.v2", "The product preview format changed. Preview the file again.", 409);
        var rows = stored.RootElement.GetProperty("rows").Deserialize<List<ProductRow>>()!.Where(x => input.SelectedRows.Contains(x.Row)).ToList(); Check(rows.Count == input.SelectedRows.Count, "Selection differs from this preview."); var products = await db.StockProducts.Where(x => x.BranchId == b).ToListAsync(); var locked = await LockedIds(db, b); var saved = 0; var skipped = 0;
        foreach (var row in rows) { var status = Status(row, products, locked); Check(status is "Ready" or "ReadyUpdate" or "AlreadyImported", $"Row {row.Row} changed or conflicts. Nothing was imported; preview again.", 409); if (status == "AlreadyImported") { skipped++; continue; } var p = Match(row, products); var value = Desired(row, p); if (p == null) { p = new StockProduct { BranchId = b }; products.Add(p); db.StockProducts.Add(p); } Apply(p, value); p.SourceSystem = row.SourceSystem; p.SourceRecordId = row.SourceId; p.SourceMetadataJson = row.Metadata; saved++; }
        batch.SavedCount = saved; batch.RequestId = input.RequestId; batch.SelectionJson = selection; batch.CommittedAtUtc = DateTime.UtcNow; Touch(batch); Audit(db, c, "products.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { saved, skipped, alreadyCommitted = false });
    }
}
