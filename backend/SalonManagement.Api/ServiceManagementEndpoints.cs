using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
using static SalonManagement.Api.OperationsEndpoints;

namespace SalonManagement.Api;

internal static class ServiceManagementEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/categories/search", Categories);
        routes.MapGet("/categories/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(await Find<ServiceCategory>(db, Branch(c).Id, id)));
        routes.MapPost("/services/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, false, false, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/services/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, false, true, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/categories/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, true, false, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/categories/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, true, true, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapGet("/services/export", Export).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/services/imports/preview", Preview).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/services/imports/{id:guid}/commit", Commit).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }
    private static IQueryable<SalonService> Query(Guid branch, string? q, bool? active, Guid? categoryId, string? audience, SalonDbContext db)
    {
        var query = db.Services.Include(x => x.Category).Where(x => x.BranchId == branch);
        if (active is not null) query = query.Where(x => x.IsActive == active);
        if (categoryId is not null) query = query.Where(x => x.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(audience)) { Choice(audience, "Everyone", "Men", "Women"); query = query.Where(x => x.Audience == audience); }
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Name.ToUpper().Contains(text) || x.Code.ToUpper().Contains(text) || x.Category.Name.ToUpper().Contains(text)); }
        return query;
    }
    public static async Task<IResult> List(string? q, bool? active, Guid? categoryId, string? audience, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = Query(Branch(c).Id, q, active, categoryId, audience, db); var desc = descending == true; sort ??= "name";
        Choice(sort, "name", "category", "audience", "duration", "price", "membershipPrice", "rewardPoints", "code");
        var ordered = sort switch {
            "category" => desc ? query.OrderByDescending(x => x.Category.Name) : query.OrderBy(x => x.Category.Name),
            "audience" => desc ? query.OrderByDescending(x => x.Audience) : query.OrderBy(x => x.Audience),
            "duration" => desc ? query.OrderByDescending(x => x.DurationMinutes) : query.OrderBy(x => x.DurationMinutes),
            "price" => desc ? query.OrderByDescending(x => (double)x.Price) : query.OrderBy(x => (double)x.Price),
            "membershipPrice" => desc ? query.OrderByDescending(x => (double)x.MembershipPrice) : query.OrderBy(x => (double)x.MembershipPrice),
            "rewardPoints" => desc ? query.OrderByDescending(x => x.RewardPoints) : query.OrderBy(x => x.RewardPoints),
            "code" => desc ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code),
            _ => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name)
        };
        var (number, size) = Paging(page, pageSize);
        return Results.Ok(new PageResult<object>((await ordered.ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync()).Select(ServiceView).ToList(), await query.CountAsync(), number, size));
    }
    private static async Task<IResult> Categories(string? q, bool? active, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c).Id; var query = db.ServiceCategories.Where(x => x.BranchId == branch);
        if (active is not null) query = query.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.NormalizedName.Contains(q.Trim().ToUpper()));
        var (number, size) = Paging(page, pageSize); var ordered = descending == true ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
        return Results.Ok(new { items = await ordered.ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).Select(x => new { x.Id, x.Name, x.Version, x.IsActive, serviceCount = db.Services.Count(s => s.BranchId == branch && s.CategoryId == x.Id && s.IsActive) }).ToListAsync(), total = await query.CountAsync(), page = number, pageSize = size });
    }
    private static async Task<IResult> State(Guid id, bool category, bool active, VersionInput input, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c).Id; await using var tx = await LockSchedule(db, branch);
        BranchRecord item;
        if (category)
        {
            var row = await Find<ServiceCategory>(db, branch, id); Version(row, input.Version);
            if (!active) Check(!await db.Services.AnyAsync(x => x.BranchId == branch && x.CategoryId == id && x.IsActive), "Delete or move the active services in this category first.", 409);
            item = row;
        }
        else
        {
            var row = await db.Services.Include(x => x.Category).SingleOrDefaultAsync(x => x.BranchId == branch && x.Id == id) ?? throw new OperationFailure(404, "Service not found.");
            Version(row, input.Version); Check(!active || row.Category.IsActive, "Restore the category before restoring this service.", 409); item = row;
        }
        item.IsActive = active; Touch(item); Audit(db, c, $"{(category ? "category" : "service")}.{(active ? "restored" : "deleted")}");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(category ? (object)item : ServiceView((SalonService)item));
    }
    private static ServiceImportRow FromService(SalonService x) => new(0, false, x.Name, x.Category.Name, x.DurationMinutes, x.Price, x.MembershipPrice,
        x.RewardPoints, x.Audience, x.HideOnWebsite, x.IsActive, x.Category.IsActive, x.Code, x.SourceSystem, x.SourceRecordId ?? x.Id.ToString(), x.SourceMetadataJson, [], []);
    private static Dictionary<string, string> Record(SalonService x, Branch branch) => new() {
        ["Name"] = x.Name, ["Service for"] = x.Audience == "Everyone" ? "Men & Women" : x.Audience, ["Category"] = x.Category.Name,
        ["Duration"] = x.DurationMinutes.ToString(CultureInfo.InvariantCulture) + " Min", ["Price"] = x.Price.ToString("0.00##", CultureInfo.InvariantCulture),
        ["Membership price"] = x.MembershipPrice.ToString("0.00##", CultureInfo.InvariantCulture), ["Reward point"] = x.RewardPoints.ToString(CultureInfo.InvariantCulture),
        ["Code"] = x.Code, ["Hide on website"] = x.HideOnWebsite.ToString(), ["Active"] = x.IsActive.ToString(), ["Category active"] = x.Category.IsActive.ToString(),
        ["Service ID"] = x.Id.ToString(), ["Source system"] = x.SourceSystem, ["Source ID"] = x.SourceRecordId ?? x.Id.ToString(), ["Branch"] = branch.Code,
        ["Currency"] = branch.CurrencyCode, ["Source metadata"] = x.SourceMetadataJson, ["Schema version"] = ServiceFiles.Schema };
    private static async Task<IResult> Export(string? format, string? q, bool? active, Guid? categoryId, string? audience, HttpContext c, SalonDbContext db)
    {
        format ??= "xlsx"; Choice(format, "xlsx", "csv", "json"); var branch = Branch(c);
        var query = Query(branch.Id, q, active, categoryId, audience, db); Check(await query.CountAsync() <= 5000, "Export at most 5,000 services at a time. Narrow the filters for larger catalogues.");
        var services = await query.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();
        var records = services.Select(x => Record(x, branch)).ToList(); byte[] bytes; string contentType;
        if (format == "json")
        {
            var categoryIds = services.Select(x => x.CategoryId).Distinct().ToArray();
            var all = string.IsNullOrWhiteSpace(q) && active is null && categoryId is null && string.IsNullOrWhiteSpace(audience);
            var categories = await db.ServiceCategories.Where(x => x.BranchId == branch.Id && (all || categoryIds.Contains(x.Id))).Select(x => new { id = x.Id, name = x.Name, isActive = x.IsActive, sourceMetadata = x.SourceMetadataJson }).ToListAsync();
            bytes = JsonSerializer.SerializeToUtf8Bytes(new { schema = ServiceFiles.Schema, branch = branch.Code, currency = branch.CurrencyCode, records, categories }); contentType = "application/json";
        }
        else
        {
            var table = records.Select(record => ServiceFiles.Headers.Select(header => format == "csv" ? ExpenseFiles.SpreadsheetText(record[header]) : record[header]).ToArray());
            bytes = format == "xlsx" ? SpreadsheetTables.Write(ServiceFiles.Headers, table) : Encoding.UTF8.GetBytes(ExpenseFiles.Csv(new[] { ServiceFiles.Headers }.Concat(table)));
            contentType = format == "xlsx" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "text/csv; charset=utf-8";
        }
        Check(bytes.Length <= 5_000_000, "This export exceeds 5 MB. Narrow the filters and export smaller migration batches; no rows were truncated.");
        Audit(db, c, "services.exported"); await db.SaveChangesAsync(); return Results.File(bytes, contentType, $"Services_{branch.Code}.{format}");
    }

    private static string Status(ServiceImportRow row, List<SalonService> existing, List<ServiceCategory> categories)
    {
        if (row.Errors.Count > 0) return "Invalid";
        var category = categories.FirstOrDefault(x => x.NormalizedName == row.Category.ToUpperInvariant());
        if (category is not null && category.IsActive != row.CategoryActive) return "Conflict";
        if (row.CategoryOnly) return category is null ? "Ready" : "AlreadyImported";
        var exact = existing.FirstOrDefault(x => x.SourceSystem == row.SourceSystem && (x.SourceRecordId ?? x.Id.ToString()) == row.SourceId);
        if (exact is not null) return ServiceFiles.Fingerprint(FromService(exact)) == ServiceFiles.Fingerprint(row) && exact.Code == row.Code ? "AlreadyImported" : "Conflict";
        if (existing.Any(x => x.Code == row.Code)) return "Conflict";
        return existing.Any(x => ServiceFiles.Fingerprint(FromService(x)) == ServiceFiles.Fingerprint(row)
            || x.Name.Equals(row.Name, StringComparison.OrdinalIgnoreCase) && x.Category.NormalizedName == row.Category.ToUpperInvariant()) ? "PossibleDuplicate" : "Ready";
    }
    private static async Task<IResult> Preview(ServiceFileInput input, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c); var (rows, warnings) = ServiceFiles.Parse(input, branch.Code, branch.CurrencyCode);
        var categories = await db.ServiceCategories.Where(x => x.BranchId == branch.Id).ToListAsync();
        var existing = await db.Services.Include(x => x.Category).Where(x => x.BranchId == branch.Id).ToListAsync();
        var batch = new ServiceImportBatch { BranchId = branch.Id, FileName = Path.GetFileName(input.FileName.Replace('\\', '/')), UserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, RowsJson = JsonSerializer.Serialize(rows) };
        var seen = new HashSet<string>(); var codes = new HashSet<string>();
        var preview = rows.Select(row => {
            var status = Status(row, existing, categories); var duplicate = !seen.Add(ServiceFiles.Fingerprint(row));
            if (!row.CategoryOnly && !codes.Add(row.Code)) { row.Errors.Add("Duplicate service code within this file."); status = "Invalid"; }
            if (duplicate && status == "Ready") status = "PossibleDuplicate";
            return new { row.Row, row.CategoryOnly, row.Name, row.Category, row.DurationMinutes, row.Price, row.MembershipPrice, row.RewardPoints, row.Audience, row.Code,
                row.HideOnWebsite, row.IsActive, row.Errors, row.Warnings, status };
        }).ToList();
        // Persist validation additions as well as values, so commit cannot bypass preview errors.
        batch.RowsJson = JsonSerializer.Serialize(rows); db.ServiceImportBatches.Add(batch); Audit(db, c, "services.import-previewed"); await db.SaveChangesAsync();
        var newCategories = rows.Where(x => x.Errors.Count == 0).Select(x => x.Category).Distinct(StringComparer.OrdinalIgnoreCase).Where(name => !categories.Any(x => x.NormalizedName == name.ToUpperInvariant())).ToList();
        return Results.Ok(new { previewId = batch.Id, total = rows.Count, services = rows.Count(x => !x.CategoryOnly), newCategories, warnings, rows = preview });
    }
    private static async Task<IResult> Commit(Guid id, ServiceCommitInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(input.RequestId != Guid.Empty && input.SelectedRows.Count > 0 && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Choose at least one valid row and a unique request ID.");
        var branch = Branch(c).Id; await using var tx = await LockSchedule(db, branch); var batch = await Find<ServiceImportBatch>(db, branch, id);
        Check(batch.UserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the previewing user can commit this import.", 403);
        var selection = JsonSerializer.Serialize(input.SelectedRows.Order().ToArray());
        if (batch.CommittedAtUtc is not null) { Check(batch.SelectionJson == selection, "This preview was committed with a different selection.", 409); return Results.Ok(new { imported = batch.ImportedCount, categoriesCreated = batch.CategoriesCreated, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "Preview expired. Preview the file again.", 409);
        Check(!await db.ServiceImportBatches.AnyAsync(x => x.BranchId == branch && x.CommitRequestId == input.RequestId && x.Id != id), "This request ID belongs to a different import.", 409);
        var rows = JsonSerializer.Deserialize<List<ServiceImportRow>>(batch.RowsJson)!.Where(x => input.SelectedRows.Contains(x.Row)).ToList();
        Check(rows.Count == input.SelectedRows.Count, "The selected rows do not match the preview.");
        var categories = await db.ServiceCategories.Where(x => x.BranchId == branch).ToListAsync();
        var services = await db.Services.Include(x => x.Category).Where(x => x.BranchId == branch).ToListAsync(); var imported = 0; var created = 0; var skipped = 0;
        foreach (var row in rows)
        {
            var status = Status(row, services, categories); Check(status is not "Invalid" and not "Conflict", $"Row {row.Row} is invalid or conflicts with existing service/category data. Nothing was imported.", 409);
            if (status == "AlreadyImported") { skipped++; continue; }
            var category = categories.SingleOrDefault(x => x.NormalizedName == row.Category.ToUpperInvariant());
            if (category is null)
            {
                category = new ServiceCategory { BranchId = branch, Name = row.Category, NormalizedName = row.Category.ToUpperInvariant(), IsActive = row.CategoryActive,
                    ImportBatchId = batch.Id, SourceMetadataJson = row.CategoryOnly ? row.Metadata : JsonSerializer.Serialize(new { sourceCategory = row.Category }) };
                categories.Add(category); db.ServiceCategories.Add(category); created++;
            }
            if (row.CategoryOnly) continue;
            var service = new SalonService { BranchId = branch, Name = row.Name, Code = row.Code, CategoryId = category.Id, Category = category, DurationMinutes = row.DurationMinutes,
                Price = row.Price, MembershipPrice = row.MembershipPrice, RewardPoints = row.RewardPoints, Audience = row.Audience, HideOnWebsite = row.HideOnWebsite, IsActive = row.IsActive,
                SourceSystem = row.SourceSystem, SourceRecordId = row.SourceId, SourceMetadataJson = row.Metadata, ImportBatchId = batch.Id };
            db.Services.Add(service); services.Add(service); imported++;
        }
        batch.ImportedCount = imported; batch.CategoriesCreated = created; batch.CommittedAtUtc = DateTime.UtcNow; batch.CommitRequestId = input.RequestId; batch.SelectionJson = selection; Touch(batch);
        Audit(db, c, "services.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { imported, categoriesCreated = created, skipped, alreadyCommitted = false });
    }
}
