using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static class PackageEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/packages", List);
        routes.MapGet("/packages/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(View(await FindPackage(db, Branch(c).Id, id), Today(c))));
        routes.MapPost("/packages", (PackageInput input, HttpContext c, SalonDbContext db) => Save(null, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPut("/packages/{id:guid}", (Guid id, PackageInput input, HttpContext c, SalonDbContext db) => Save(id, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/packages/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => SetActive(id, input, false, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/packages/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => SetActive(id, input, true, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }

    private static DateOnly Today(HttpContext c) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId)));
    private static async Task<ServicePackage> FindPackage(SalonDbContext db, Guid branch, Guid id) => await db.ServicePackages.Include(x => x.Items).FirstOrDefaultAsync(x => x.BranchId == branch && x.Id == id) ?? throw new OperationFailure(404, "Package not found in this branch.");

    private static async Task<IResult> List(string? q, bool? active, string? validity, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = db.ServicePackages.AsNoTracking().Where(x => x.BranchId == Branch(c).Id);
        if (active is not null) query = query.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.NormalizedName.Contains(text)); }
        var today = Today(c); validity ??= "all"; Choice(validity, "all", "current", "expired");
        if (validity == "current") query = query.Where(x => x.ValidUntil >= today);
        if (validity == "expired") query = query.Where(x => x.ValidUntil < today);
        sort ??= "name"; Choice(sort, "name", "durationDays", "validUntil", "price");
        var (number, size) = Paging(page, pageSize);
        var total = await query.CountAsync();
        // SQLite does not natively order decimals. A double sort key is precise enough for
        // the validated 0..1,000,000 prices with four decimal places; stored totals stay decimal.
        var ordered = (sort, descending == true) switch
        {
            ("durationDays", true) => query.OrderByDescending(x => x.DurationDays),
            ("durationDays", false) => query.OrderBy(x => x.DurationDays),
            ("validUntil", true) => query.OrderByDescending(x => x.ValidUntil),
            ("validUntil", false) => query.OrderBy(x => x.ValidUntil),
            ("price", true) => query.OrderByDescending(x => (double)x.Price),
            ("price", false) => query.OrderBy(x => (double)x.Price),
            (_, true) => query.OrderByDescending(x => x.NormalizedName),
            _ => query.OrderBy(x => x.NormalizedName)
        };
        var records = await ordered.ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).Include(x => x.Items).ToListAsync();
        return Results.Ok(new PageResult<object>(records.Select(x => View(x, today)).ToList(), total, number, size));
    }

    private static async Task<IResult> Save(Guid? id, PackageInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Name).Length > 0, "Enter a package name.");
        Check(input.ValidUntil != default, "Choose the package's valid-until date.");
        Check(decimal.Round(input.Price, 4) == input.Price, "Package prices support at most four decimal places.");
        foreach (var line in input.Items) { Check(line is not null, "Each package row must contain a service."); Validate(line!); Check(decimal.Round(line!.UnitPrice, 4) == line.UnitPrice, "Service prices support at most four decimal places."); }
        Check(input.Items.Select(x => x.ServiceId).Distinct().Count() == input.Items.Count, "Each service may appear once. Increase its quantity instead.");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var package = id is null ? new ServicePackage { BranchId = Branch(c).Id } : await FindPackage(db, Branch(c).Id, id.Value);
        if (id is not null) { Version(package, input.Version); Check(package.IsActive, "Restore this package before editing it.", 409); }
        var serviceIds = input.Items.Select(x => x.ServiceId).ToList();
        var services = await db.Services.Include(x => x.Category).Where(x => x.BranchId == package.BranchId && serviceIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        foreach (var line in input.Items) Check(services.TryGetValue(line.ServiceId, out var service) && service.IsActive && service.Category.IsActive, "Select active services and categories from this branch.");
        package.Name = Clean(input.Name); package.NormalizedName = package.Name.ToUpperInvariant(); package.DurationDays = input.DurationDays; package.ValidUntil = input.ValidUntil; package.Price = input.Price;
        // Delete old definitions before reusing their positions; all changes stay in this transaction.
        if (id is not null) { db.PackageItems.RemoveRange(package.Items); package.Items.Clear(); await db.SaveChangesAsync(); }
        for (var position = 0; position < input.Items.Count; position++)
        {
            var line = input.Items[position]; var service = services[line.ServiceId];
            package.Items.Add(new PackageItem { BranchId = package.BranchId, PackageId = package.Id, ServiceId = service.Id, Position = position, ServiceName = service.Name, CategoryId = service.CategoryId, CategoryName = service.Category.Name, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
        }
        Touch(package); if (id is null) db.ServicePackages.Add(package);
        Audit(db, c, id is null ? "package.created" : "package.updated"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/packages/{package.Id}", View(package, Today(c))) : Results.Ok(View(package, Today(c)));
    }

    private static async Task<IResult> SetActive(Guid id, VersionInput input, bool active, HttpContext c, SalonDbContext db)
    {
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var package = await FindPackage(db, Branch(c).Id, id); Version(package, input.Version);
        if (active)
        {
            var ids = package.Items.Select(x => x.ServiceId).ToList();
            Check(await db.Services.CountAsync(x => x.BranchId == package.BranchId && ids.Contains(x.Id) && x.IsActive && x.Category.IsActive) == ids.Count, "Restore the package's services and categories first.", 409);
        }
        package.IsActive = active; Touch(package); Audit(db, c, active ? "package.restored" : "package.deleted");
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return Results.Ok(View(package, Today(c)));
    }

    internal static object View(ServicePackage package, DateOnly today)
    {
        var worth = package.Items.Sum(x => x.Quantity * x.UnitPrice); var savings = worth - package.Price;
        return new { package.Id, package.Version, package.Name, package.DurationDays, package.ValidUntil, package.Price, package.IsActive,
            isExpired = package.ValidUntil < today, worth, savings, savingsPercent = worth == 0 ? 0 : decimal.Round(savings / worth * 100, 2, MidpointRounding.AwayFromZero),
            items = package.Items.OrderBy(x => x.Position).Select(x => new { x.ServiceId, x.ServiceName, x.CategoryId, x.CategoryName, x.Quantity, x.UnitPrice, lineTotal = x.Quantity * x.UnitPrice }) };
    }
}
