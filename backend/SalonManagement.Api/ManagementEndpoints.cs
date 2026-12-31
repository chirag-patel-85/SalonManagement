using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static partial class ManagementEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/my-schedule", MySchedule);
        var owner = routes.MapGroup("/manage").RequireAuthorization(p => p.RequireRole(Roles.Owner));
        owner.MapGet("/coupons", (string? q, bool? active, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db) => List<Coupon>(q, active, sort, descending, page, pageSize, "Code", ["Code", "Discount", "MinimumBillAmount", "MaximumDiscountAmount", "ValidUntil", "CouponsPerUser", "RewardPoints"], c, db));
        owner.MapPost("/coupons", (CouponInput input, HttpContext c, SalonDbContext db) => SaveCoupon(null, input, c, db));
        owner.MapPut("/coupons/{id:guid}", (Guid id, CouponInput input, HttpContext c, SalonDbContext db) => SaveCoupon(id, input, c, db));
        owner.MapPost("/coupons/{id:guid}/{action}", (Guid id, string action, VersionInput input, HttpContext c, SalonDbContext db) => State<Coupon>(id, action, input, c, db));
        owner.MapGet("/memberships", (string? q, bool? active, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db) => List<Membership>(q, active, sort, descending, page, pageSize, "Name", ["Name", "Price", "DurationDays", "MinimumRewardPoints", "MinimumBilledAmount", "RewardPointsBoost", "RewardPointsOnPurchase", "ServiceDiscount", "ProductDiscount", "PackageDiscount"], c, db));
        owner.MapPost("/memberships", (MembershipInput input, HttpContext c, SalonDbContext db) => SaveMembership(null, input, c, db));
        owner.MapPut("/memberships/{id:guid}", (Guid id, MembershipInput input, HttpContext c, SalonDbContext db) => SaveMembership(id, input, c, db));
        owner.MapPost("/memberships/{id:guid}/{action}", (Guid id, string action, VersionInput input, HttpContext c, SalonDbContext db) => State<Membership>(id, action, input, c, db));
        MapReminders(owner); MapSalaries(owner); MapSettings(owner); MapProviders(owner);
    }
    internal static DateOnly Today(HttpContext c) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId)));
    private static void Precision(decimal value, int places = 4) => Check(value == decimal.Round(value, places), $"Use at most {places} decimal places.");
    private static void Discount(decimal value, string type)
    {
        Choice(type, "Percent", "Fixed"); Check(value >= 0 && value <= (type == "Percent" ? 100 : 1000000), "Percent discounts must be 0–100; fixed discounts must be 0–1,000,000."); Precision(value);
    }
    private static void CopyFields(object input, object entity)
    {
        foreach (var property in input.GetType().GetProperties().Where(x => x.Name != "Version"))
        {
            var target = entity.GetType().GetProperty(property.Name);
            if (target is not null && target.PropertyType == property.PropertyType) target.SetValue(entity, property.PropertyType == typeof(string) ? Clean((string?)property.GetValue(input)) : property.GetValue(input));
        }
    }
    private static async Task<IResult> List<T>(string? q, bool? active, string? sort, bool? descending, int? page, int? pageSize, string name, string[] sorts, HttpContext c, SalonDbContext db) where T : BranchRecord
    {
        var query = db.Set<T>().AsNoTracking().Where(x => x.BranchId == Branch(c).Id);
        if (active is not null) query = query.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => EF.Property<string>(x, name).ToUpper().Contains(text)); }
        sort ??= name; Choice(sort, sorts); var (number, size) = Paging(page, pageSize);
        Check(await query.CountAsync() <= 10000, "Narrow the search to at most 10,000 records."); var rows = await query.ToListAsync();
        var property = typeof(T).GetProperty(sort)!; var ordered = descending == true ? rows.OrderByDescending(x => property.GetValue(x)).ThenBy(x => x.Id) : rows.OrderBy(x => property.GetValue(x)).ThenBy(x => x.Id);
        return Results.Ok(new PageResult<T>(ordered.Skip((number - 1) * size).Take(size).ToList(), rows.Count, number, size));
    }
    private static async Task<IResult> State<T>(Guid id, string action, VersionInput input, HttpContext c, SalonDbContext db) where T : BranchRecord
    {
        Choice(action, "delete", "restore", "inactive", "activate"); await using var tx = await LockSchedule(db, Branch(c).Id);
        var entity = await Find<T>(db, Branch(c).Id, id); Version(entity, input.Version); entity.IsActive = action is "restore" or "activate"; Touch(entity); Audit(db, c, $"{typeof(T).Name.ToLowerInvariant()}.{action}"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { entity.Id, entity.Version, entity.IsActive });
    }
    private static async Task<IResult> SaveCoupon(Guid? id, CouponInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Discount(input.Discount, input.DiscountType); Precision(input.MinimumBillAmount); Precision(input.MaximumDiscountAmount); Check(input.ValidUntil != default, "Choose a valid-until date.");
        await using var tx = await LockSchedule(db, Branch(c).Id); var entity = id is null ? new Coupon { BranchId = Branch(c).Id } : await Find<Coupon>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(entity, input.Version); CopyFields(input, entity); entity.Code = Clean(input.Code).ToUpperInvariant(); Touch(entity); if (id is null) db.Coupons.Add(entity);
        Audit(db, c, "coupon.saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(entity);
    }
    private static async Task<IResult> SaveMembership(Guid? id, MembershipInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Name).Length > 0, "Enter a membership name."); Discount(input.ServiceDiscount, input.ServiceDiscountType); Discount(input.ProductDiscount, input.ProductDiscountType); Discount(input.PackageDiscount, input.PackageDiscountType); Choice(input.Condition, "AND", "OR"); Precision(input.Price); Precision(input.MinimumBilledAmount); Precision(input.RewardPointsBoost);
        await using var tx = await LockSchedule(db, Branch(c).Id); var entity = id is null ? new Membership { BranchId = Branch(c).Id } : await Find<Membership>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(entity, input.Version); CopyFields(input, entity); entity.NormalizedName = entity.Name.ToUpperInvariant(); Touch(entity); if (id is null) db.Memberships.Add(entity);
        Audit(db, c, "membership.saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(entity);
    }
    private static void MapReminders(RouteGroupBuilder owner)
    {
        owner.MapGet("/reminders", async (string? q, bool? active, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db) =>
        {
            var query = db.ServiceReminders.AsNoTracking().Include(x => x.Service).Where(x => x.BranchId == Branch(c).Id); if (active is not null) query = query.Where(x => x.IsActive == active);
            if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Service.Name.ToUpper().Contains(text) || x.Message.ToUpper().Contains(text)); }
            sort ??= "ServiceName"; Choice(sort, "ServiceName", "IntervalDays", "Message"); var (number, size) = Paging(page, pageSize); var total = await query.CountAsync();
            var ordered = sort switch { "IntervalDays" => descending == true ? query.OrderByDescending(x => x.IntervalDays) : query.OrderBy(x => x.IntervalDays), "Message" => descending == true ? query.OrderByDescending(x => x.Message) : query.OrderBy(x => x.Message), _ => descending == true ? query.OrderByDescending(x => x.Service.Name) : query.OrderBy(x => x.Service.Name) };
            return Results.Ok(new PageResult<object>((await ordered.ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync()).Select(ReminderView).ToList(), total, number, size));
        });
        owner.MapPost("/reminders", (ReminderInput input, HttpContext c, SalonDbContext db) => SaveReminder(null, input, c, db));
        owner.MapPut("/reminders/{id:guid}", (Guid id, ReminderInput input, HttpContext c, SalonDbContext db) => SaveReminder(id, input, c, db));
        owner.MapPost("/reminders/{id:guid}/{action}", (Guid id, string action, VersionInput input, HttpContext c, SalonDbContext db) => State<ServiceReminder>(id, action, input, c, db));
        owner.MapGet("/reminders/due", DueReminders);
    }
    private static object ReminderView(ServiceReminder x) => new { x.Id, x.Version, x.IsActive, x.ServiceId, serviceName = x.Service.Name, x.IntervalDays, x.Message };
    private static async Task<IResult> SaveReminder(Guid? id, ReminderInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Message).Length > 0, "Enter reminder content.");
        var tokens = Regex.Matches(input.Message, @"\{[^{}]*\}").Select(x => x.Value); Check(tokens.All(x => x is "{name}" or "{salon_name}"), "Use only {name} and {salon_name} placeholders.");
        var remainder = input.Message.Replace("{name}", "").Replace("{salon_name}", ""); Check(!remainder.Contains('{') && !remainder.Contains('}'), "Check the message placeholders.");
        await using var tx = await LockSchedule(db, Branch(c).Id); var service = await Find<SalonService>(db, Branch(c).Id, input.ServiceId); Check(service.IsActive && (await Find<ServiceCategory>(db, Branch(c).Id, service.CategoryId)).IsActive, "Choose an active service.");
        var item = id is null ? new ServiceReminder { BranchId = Branch(c).Id } : await Find<ServiceReminder>(db, Branch(c).Id, id.Value); if (id is not null) Version(item, input.Version);
        item.ServiceId = service.Id; item.Service = service; item.IntervalDays = input.IntervalDays; item.Message = input.Message.Trim(); Touch(item); if (id is null) db.ServiceReminders.Add(item); Audit(db, c, "reminder.saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(ReminderView(item));
    }
    private static async Task<IResult> DueReminders(DateOnly? asOf, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c); var date = asOf ?? Today(c); Check(date.Year is >= 2000 and <= 2100, "Choose a date between 2000 and 2100.");
        var rules = await db.ServiceReminders.Include(x => x.Service).Where(x => x.BranchId == branch.Id && x.IsActive && x.Service.IsActive && x.Service.Category.IsActive).ToListAsync();
        var ids = rules.Select(x => x.ServiceId).ToList(); var visits = await db.AppointmentItems.Include(x => x.Appointment).ThenInclude(x => x.Client).Where(x => x.BranchId == branch.Id && ids.Contains(x.ServiceId) && x.Appointment.Status == "Completed" && x.Appointment.Client.IsActive).ToListAsync();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        var rows = visits.GroupBy(x => new { x.Appointment.ClientId, x.ServiceId }).Select(group => group.OrderByDescending(x => x.EndsAtUtc).First()).Select(visit =>
        {
            var rule = rules.Single(x => x.ServiceId == visit.ServiceId); var due = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(visit.EndsAtUtc, DateTimeKind.Utc), zone)).AddDays(rule.IntervalDays);
            return new { clientId = visit.Appointment.ClientId, clientName = visit.Appointment.Client.Name, serviceName = rule.Service.Name, dueOn = due, message = rule.Message.Replace("{name}", visit.Appointment.Client.Name).Replace("{salon_name}", branch.SalonName) };
        }).Where(x => x.dueOn <= date).OrderBy(x => x.dueOn).ToList();
        Check(rows.Count <= 5000, "Narrow the reminder date; at most 5,000 results are supported."); return Results.Ok(new { items = rows, deliveryConfigured = false, message = "Preview only. No SMS or email has been sent." });
    }
}
