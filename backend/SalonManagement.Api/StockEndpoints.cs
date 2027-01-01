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

internal sealed record StockQuery(string? Tab = null, string? Q = null, string? Sort = null, bool Descending = false, int? Page = null, int? PageSize = null, Guid? ProductId = null, DateOnly? ExpiresFrom = null, DateOnly? ExpiresTo = null);
internal sealed record StockDisplay(Guid Id, Guid ProductId, string Name, decimal Quantity, decimal PackSize, string Unit, decimal TotalSize, decimal SalePrice, decimal? PurchasePrice, string LotNumber, DateOnly? ExpiresOn, bool UnknownExpiry);

internal static class StockEndpoints
{
    public static void MapStock(this WebApplication app) {
        var r = app.MapGroup("/api/stock").RequireAuthorization().AddEndpointFilter(Filter);
        r.MapGet("/", List); r.MapGet("/products", Products);
        r.MapGet("/products/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(ProductView(await Find<StockProduct>(db, Branch(c).Id, id))));
        r.MapGet("/products/{id:guid}/history", History);
        r.MapGet("/export", Export).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapGet("/import-template", () => Results.File(SpreadsheetTables.Write(StockFiles.Headers, [], "Stock"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "stock-template.xlsx")).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/imports/preview", Preview).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        r.MapPost("/imports/{id:guid}/commit", Commit).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }
    internal static DateOnly Today(Branch branch) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId)));
    static object ProductView(StockProduct p) => new { p.Id, p.Name, p.PackSize, p.Unit, salePrice = p.SalePriceMinor / 100m };
    static async Task<IResult> Products(string? q, int? page, int? pageSize, bool? availableOnly, HttpContext c, SalonDbContext db) {
        var today = Today(Branch(c)); var query = db.StockProducts.Where(x => x.BranchId == Branch(c).Id && x.IsActive && (availableOnly != true || db.StockLots.Any(l => l.BranchId == x.BranchId && l.ProductId == x.Id && l.RemainingQuantity > 0 && (l.ExpiresOn == null || l.ExpiresOn >= today))));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Name.Contains(q.Trim()));
        var (number, size) = Paging(page, pageSize); var count = await query.CountAsync(); var items = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new PageResult<object>(items.Select(ProductView).ToList(), count, number, size));
    }
    static async Task<List<StockLot>> Lots(HttpContext c, SalonDbContext db) {
        Check(await db.StockLots.CountAsync(x => x.BranchId == Branch(c).Id) <= 50000, "This branch exceeds the interactive stock limit. Use a batched migration/report.");
        return await db.StockLots.AsNoTracking().Include(x => x.Product).Where(x => x.BranchId == Branch(c).Id).ToListAsync();
    }
    static IEnumerable<StockLot> FilterLots(IEnumerable<StockLot> lots, StockQuery q, Branch branch) {
        Choice(q.Tab ?? "available", "available", "expired"); Check(q.ExpiresFrom is null || q.ExpiresTo is null || q.ExpiresFrom <= q.ExpiresTo, "Expiry start must precede expiry end.");
        var today = Today(branch); var expired = q.Tab == "expired";
        return lots.Where(x => x.RemainingQuantity > 0 && (expired ? x.ExpiresOn < today : x.ExpiresOn == null || x.ExpiresOn >= today))
            .Where(x => q.ProductId is null || x.ProductId == q.ProductId).Where(x => string.IsNullOrWhiteSpace(q.Q) || (x.Product.Name + " " + x.LotNumber).Contains(q.Q.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(x => q.ExpiresFrom is null || x.ExpiresOn >= q.ExpiresFrom).Where(x => q.ExpiresTo is null || x.ExpiresOn <= q.ExpiresTo);
    }
    static List<StockDisplay> Display(IEnumerable<StockLot> lots, StockQuery q) {
        IEnumerable<StockDisplay> rows = q.Tab == "expired"
            ? lots.Select(x => new StockDisplay(x.Id, x.ProductId, x.Product.Name, x.RemainingQuantity, x.Product.PackSize, x.Product.Unit, x.RemainingQuantity * x.Product.PackSize, (x.SalePriceMinor ?? x.Product.SalePriceMinor) / 100m, x.PurchasePriceMinor / 100m, x.LotNumber, x.ExpiresOn, false))
            : lots.GroupBy(x => x.ProductId).Select(g => { var p = g.First().Product; var qty = g.Sum(x => x.RemainingQuantity); return new StockDisplay(p.Id, p.Id, p.Name, qty, p.PackSize, p.Unit, qty * p.PackSize, p.SalePriceMinor / 100m, null, "", null, g.Any(x => x.ExpiresOn == null)); });
        Func<StockDisplay, object> key = (q.Sort ?? "name") switch { "name" => x => x.Name, "quantity" => x => x.Quantity, "salePrice" => x => x.SalePrice, "purchasePrice" => x => x.PurchasePrice ?? -1, "expiresOn" => x => x.ExpiresOn ?? DateOnly.MaxValue, "lotNumber" => x => x.LotNumber, _ => throw new OperationFailure(400, "Choose a supported stock sort column.") };
        return (q.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy(x => x.Id).ToList();
    }
    static async Task<IResult> List([AsParameters] StockQuery query, HttpContext c, SalonDbContext db) {
        var rows = Display(FilterLots(await Lots(c, db), query, Branch(c)), query); var (page, size) = Paging(query.Page, query.PageSize);
        return Results.Ok(new { items = rows.Skip((page - 1) * size).Take(size), total = rows.Count, page, pageSize = size, asOf = Today(Branch(c)) });
    }
    static async Task<IResult> History(Guid id, Guid? lotId, int? page, int? pageSize, HttpContext c, SalonDbContext db) {
        var p = await Find<StockProduct>(db, Branch(c).Id, id); var lots = await db.StockLots.Where(x => x.BranchId == p.BranchId && x.ProductId == id).ToListAsync();
        if (lotId is not null) Check(lots.Any(x => x.Id == lotId), "Lot not found for this product.", 404);
        var query = db.StockMovements.AsNoTracking().Include(x => x.Lot).Include(x => x.Purchase).Where(x => x.BranchId == p.BranchId && x.Lot.ProductId == id && (lotId == null || x.LotId == lotId));
        var (number, size) = Paging(page, pageSize); var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new { product = ProductView(p), quantity = lots.Where(x => lotId == null || x.Id == lotId).Sum(x => x.RemainingQuantity), total, page = number, pageSize = size,
            items = items.Select(x => new { x.Id, x.CreatedAtUtc, x.Kind, x.Reference, x.Party, x.InvoiceId, x.PurchaseId, x.ConsumptionId, purchasedOn = x.Purchase == null ? (DateOnly?)null : x.Purchase.PurchasedOn, x.LotId, x.Lot.LotNumber, x.Lot.ExpiresOn, credit = Math.Max(0, x.DeltaQuantity), debit = Math.Max(0, -x.DeltaQuantity) }) });
    }
    static string N(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);
    static async Task<IResult> Export([AsParameters] StockQuery query, string? format, string? scope, HttpContext c, SalonDbContext db) {
        Choice(format ?? "xlsx", "xlsx", "csv", "json"); Choice(scope ?? "report", "report", "migration");
        var lots = FilterLots(await Lots(c, db), query, Branch(c)).ToList(); var report = scope != "migration";
        var headers = report ? query.Tab == "expired" ? new[] { "Lot no", "Product name", "Pending in stock", "Purchase price", "Sale price", "Expiry date" } : new[] { "Sr no.", "Product name", "Available in stock", "Sale price" } : StockFiles.Headers;
        List<string[]> rows;
        if (report) rows = Display(lots, query).Select((x, i) => query.Tab == "expired" ? new[] { x.LotNumber, x.Name, N(x.Quantity) + (x.PackSize > 0 ? $" ({N(decimal.Round(x.TotalSize, 6))} {x.Unit})" : ""), x.PurchasePrice?.ToString("0.00", CultureInfo.InvariantCulture) ?? "", N(x.SalePrice), x.ExpiresOn?.ToString("yyyy-MM-dd") ?? "" } : new[] { (i + 1).ToString(), x.Name, N(x.Quantity) + (x.PackSize > 0 ? $" ({N(decimal.Round(x.TotalSize, 6))} {x.Unit})" : ""), N(x.SalePrice) }).ToList();
        else rows = lots.OrderBy(x => x.Product.Name).ThenBy(x => x.Id).Select(x => new[] { x.Product.Name, N(x.RemainingQuantity), N(x.Product.PackSize), x.Product.Unit, N(x.Product.SalePriceMinor / 100m), x.PurchasePriceMinor is null ? "" : N(x.PurchasePriceMinor.Value / 100m), x.LotNumber, x.ExpiresOn?.ToString("yyyy-MM-dd") ?? "", x.SourceSystem, x.SourceId, Branch(c).Id.ToString(), Branch(c).CurrencyCode, x.SourceMetadataJson, StockFiles.Schema, x.SalePriceMinor == null ? "" : N(x.SalePriceMinor.Value / 100m) }).ToList();
        Check(rows.Count <= 5000, "Export at most 5,000 rows; narrow the filters.");
        if (format == "json") { Check(!report, "Choose migration lots for JSON backups."); var json = JsonSerializer.Serialize(new { schema = StockFiles.Schema, records = rows.Select(row => headers.Zip(row).ToDictionary(x => x.First, x => x.Second)) }); Check(Encoding.UTF8.GetByteCount(json) <= 5000000, "Export exceeds 5 MB. Narrow the filters."); Audit(db, c, "stock.exported"); await db.SaveChangesAsync(); return Results.File(Encoding.UTF8.GetBytes(json), "application/json", "stock-migration.json"); }
        var bytes = format == "csv" ? Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(headers, rows))).ToArray() : SpreadsheetTables.Write(headers, rows, "Stock"); Check(bytes.Length <= 5000000, "Export exceeds 5 MB. Narrow the filters."); Audit(db, c, "stock.exported"); await db.SaveChangesAsync();
        return Results.File(bytes, format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"stock-{query.Tab ?? "available"}-{scope ?? "report"}.{format ?? "xlsx"}");
    }
    static string Status(StockRow row, List<StockLot> lots, List<StockProduct> products) {
        if (row.Errors.Count > 0) return "Invalid";
        var prior = lots.FirstOrDefault(x => x.SourceSystem == row.SourceSystem && x.SourceId == row.SourceId);
        if (prior is not null) return prior.ImportFingerprint == StockFiles.Fingerprint(row) ? "AlreadyImported" : "Conflict";
        var product = products.FirstOrDefault(x => x.NormalizedName == row.Name.ToUpperInvariant());
        return product is not null && (product.PackSize != row.PackSize || product.Unit != row.Unit || product.SalePriceMinor != row.Price) ? "Conflict" : "Ready";
    }
    static async Task<IResult> Preview(StockFileInput input, HttpContext c, SalonDbContext db) {
        var branch = Branch(c); var rows = StockFiles.Parse(input, branch.Id.ToString(), branch.CurrencyCode); var lots = await Lots(c, db); var products = await db.StockProducts.Where(x => x.BranchId == branch.Id).ToListAsync();
        foreach (var group in rows.GroupBy(x => x.Name.ToUpperInvariant())) if (group.Select(x => (x.PackSize, x.Unit, x.Price)).Distinct().Count() > 1) foreach (var row in group) row.Errors.Add("The same product has inconsistent pack size, unit or sale price within this file.");
        var batch = new StockImportBatch { BranchId = branch.Id, FileName = Path.GetFileName(input.FileName), UserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, RowsJson = JsonSerializer.Serialize(new { schema = "stock.preview.precision12", rows }) }; db.StockImportBatches.Add(batch); Audit(db, c, "stock.import-previewed"); await db.SaveChangesAsync();
        return Results.Ok(new { previewId = batch.Id, total = rows.Count, warnings = new[] { "Original fractional quantities are preserved to 12 decimal places; derived pack sizes use 12 decimals. Raw source values remain in metadata.", "Imports add opening balances only; no historical purchases or bills are created.", "Available-stock reports omit lot numbers and expiry dates. Missing expiry stays unknown; expired lots require their own dated lot records.", "Report serial numbers are not product identities. Repeated source identities never add stock again; changed quantities require reconciliation, not a second opening import.", "Migration exports contain the currently filtered tab and quantities at export time, not the transaction ledger." }, rows = rows.Select(x => new { x.Row, x.Name, quantity = x.Quantity, x.PackSize, x.Unit, salePrice = x.Price / 100m, x.Lot, x.Expiry, x.Errors, status = Status(x, lots, products) }) });
    }
    static async Task<IResult> Commit(Guid id, StockCommitInput input, HttpContext c, SalonDbContext db) {
        Validate(input); Check(input.RequestId != Guid.Empty && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Choose distinct rows and a request ID."); var branch = Branch(c).Id; await using var tx = await LockSchedule(db, branch);
        var batch = await Find<StockImportBatch>(db, branch, id); Check(batch.UserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the previewing user can commit this import.", 403); var selection = JsonSerializer.Serialize(input.SelectedRows.Order());
        if (batch.CommittedAtUtc is not null) { Check(batch.SelectionJson == selection && batch.RequestId == input.RequestId, "This preview has already been committed with a different selection/request.", 409); return Results.Ok(new { imported = batch.ImportedCount, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "Preview expired. Preview again.", 409); Check(!await db.StockImportBatches.AnyAsync(x => x.BranchId == branch && x.RequestId == input.RequestId), "Request ID belongs to another import.", 409);
        using var stored = JsonDocument.Parse(batch.RowsJson); Check(stored.RootElement.ValueKind == JsonValueKind.Object && stored.RootElement.GetProperty("schema").GetString() == "stock.preview.precision12", "The stock preview format changed. Preview the file again.", 409);
        var rows = stored.RootElement.GetProperty("rows").Deserialize<List<StockRow>>()!.Where(x => input.SelectedRows.Contains(x.Row)).ToList(); Check(rows.Count == input.SelectedRows.Count, "Selection differs from this preview.");
        var lots = await db.StockLots.Where(x => x.BranchId == branch).ToListAsync(); var products = await db.StockProducts.Where(x => x.BranchId == branch).ToListAsync(); var count = 0; var skipped = 0;
        foreach (var row in rows) {
            var status = Status(row, lots, products); Check(status is "Ready" or "AlreadyImported", $"Row {row.Row} is invalid or conflicts. No selected rows were imported.", 409); if (status == "AlreadyImported") { skipped++; continue; }
            var p = products.FirstOrDefault(x => x.NormalizedName == row.Name.ToUpperInvariant());
            if (p is null) { p = new StockProduct { BranchId = branch, Name = row.Name, NormalizedName = row.Name.ToUpperInvariant(), PackSize = row.PackSize, Unit = row.Unit, SalePriceMinor = row.Price }; products.Add(p); db.StockProducts.Add(p); }
            var lot = new StockLot { BranchId = branch, ProductId = p.Id, Product = p, LotNumber = row.Lot, ExpiresOn = row.Expiry, OpeningQuantity = row.Quantity, RemainingQuantity = row.Quantity, PurchasePriceMinor = row.PurchasePrice, SalePriceMinor = row.LotSalePrice, SourceSystem = row.SourceSystem, SourceId = row.SourceId, ImportFingerprint = StockFiles.Fingerprint(row), SourceMetadataJson = row.Metadata }; lots.Add(lot); db.StockLots.Add(lot);
            db.StockMovements.Add(new StockMovement { BranchId = branch, LotId = lot.Id, Lot = lot, DeltaQuantity = row.Quantity, Reference = "Import " + batch.Id.ToString("N"), Party = row.SourceSystem }); count++;
        }
        batch.ImportedCount = count; batch.RequestId = input.RequestId; batch.SelectionJson = selection; batch.CommittedAtUtc = DateTime.UtcNow; Touch(batch); Audit(db, c, "stock.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { imported = count, skipped, alreadyCommitted = false });
    }
    internal static async Task IssueStock(Invoice invoice, Branch branch, SalonDbContext db) {
        foreach (var line in invoice.Lines.Where(x => x.ProductId != null).OrderBy(x => x.Position)) {
            var product = await Find<StockProduct>(db, branch.Id, line.ProductId!.Value); Check(product.IsActive, "Product is inactive. Refresh the draft.", 409);
            var lots = await db.StockLots.Where(x => x.BranchId == branch.Id && x.ProductId == product.Id && x.RemainingQuantity > 0 && (x.ExpiresOn == null || x.ExpiresOn >= Today(branch))).ToListAsync();
            var need = (decimal)line.Quantity; Check(lots.Sum(x => x.RemainingQuantity) >= need, $"Insufficient unexpired stock for {product.Name}. Nothing was issued.", 409);
            foreach (var lot in lots.OrderBy(x => x.ExpiresOn ?? DateOnly.MaxValue).ThenBy(x => x.CreatedAtUtc).ThenBy(x => x.Id)) {
                var take = Math.Min(need, lot.RemainingQuantity); if (take == 0) continue; lot.RemainingQuantity -= take; need -= take; Touch(lot);
                db.StockMovements.Add(new StockMovement { BranchId = branch.Id, LotId = lot.Id, DeltaQuantity = -take, Kind = "Bill", InvoiceId = invoice.Id, Reference = invoice.Number, Party = invoice.ClientName + " (" + invoice.ClientPhone + ")" });
            }
        }
    }
    internal static async Task VoidStock(Invoice invoice, SalonDbContext db) {
        var sales = await db.StockMovements.Include(x => x.Lot).Where(x => x.BranchId == invoice.BranchId && x.InvoiceId == invoice.Id && x.Kind == "Bill").ToListAsync();
        foreach (var sale in sales) { sale.Lot.RemainingQuantity -= sale.DeltaQuantity; Touch(sale.Lot); db.StockMovements.Add(new StockMovement { BranchId = invoice.BranchId, LotId = sale.LotId, DeltaQuantity = -sale.DeltaQuantity, Kind = "Bill void", InvoiceId = invoice.Id, Reference = invoice.Number, Party = invoice.ClientName }); }
    }
}
