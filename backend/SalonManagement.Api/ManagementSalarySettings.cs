using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal static partial class ManagementEndpoints
{
    private static void MapSalaries(RouteGroupBuilder owner)
    {
        owner.MapGet("/salaries", Salaries);
        owner.MapGet("/salaries/export", SalaryExport);
        owner.MapPost("/salaries", SaveSalary);
        owner.MapPost("/salaries/{id:guid}/{action}", (Guid id, string action, VersionInput input, HttpContext c, SalonDbContext db) => State<SalaryEntry>(id, action, input, c, db));
    }
    private static IQueryable<SalaryEntry> SalaryQuery(string? q, bool? active, Guid? employeeId, string? kind, string? salaryType, DateOnly? from, DateOnly? to, HttpContext c, SalonDbContext db)
    {
        Check(from is null || to is null || from <= to, "The start date must be before the end date."); var query = db.SalaryEntries.AsNoTracking().Where(x => x.BranchId == Branch(c).Id);
        if (active is not null) query = query.Where(x => x.IsActive == active);
        if (employeeId is not null) query = query.Where(x => x.EmployeeId == employeeId);
        if (!string.IsNullOrEmpty(kind)) { Choice(kind, "Provider", "Staff"); query = query.Where(x => x.EmployeeKind == kind); }
        if (!string.IsNullOrEmpty(salaryType)) { Choice(salaryType, "Salary", "Advance", "Bonus", "Deduction"); query = query.Where(x => x.SalaryType == salaryType); }
        if (from is not null) query = query.Where(x => x.PaidOn >= from); if (to is not null) query = query.Where(x => x.PaidOn <= to);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.EmployeeName.ToUpper().Contains(text) || x.Comments.ToUpper().Contains(text)); } return query;
    }
    private static async Task<IResult> Salaries(string? q, bool? active, Guid? employeeId, string? kind, string? salaryType, DateOnly? from, DateOnly? to, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = SalaryQuery(q, active, employeeId, kind, salaryType, from, to, c, db); Check(await query.CountAsync() <= 10000, "Narrow the filters to at most 10,000 salary records."); var rows = await query.ToListAsync();
        sort ??= "PaidOn"; Choice(sort, "PaidOn", "EmployeeName", "EmployeeKind", "SalaryType", "Amount", "Comments"); var property = typeof(SalaryEntry).GetProperty(sort)!; var (number, size) = Paging(page, pageSize);
        var ordered = descending == true ? rows.OrderByDescending(x => property.GetValue(x)).ThenBy(x => x.Id) : rows.OrderBy(x => property.GetValue(x)).ThenBy(x => x.Id);
        return Results.Ok(new { items = ordered.Skip((number - 1) * size).Take(size).Select(SalaryView), total = rows.Count, page = number, pageSize = size, totalAmount = rows.Sum(x => x.SalaryType == "Deduction" ? -x.Amount : x.Amount), totalsByType = rows.GroupBy(x => x.SalaryType).ToDictionary(x => x.Key, x => x.Sum(y => y.Amount)) });
    }
    private static object SalaryView(SalaryEntry x) => new { x.Id, x.Version, x.IsActive, x.EmployeeId, x.EmployeeName, x.EmployeeKind, x.PaidOn, x.SalaryType, x.Amount, x.Comments, x.RequestId };
    private static async Task<IResult> SaveSalary(SalaryInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Precision(input.Amount, 2); Check(input.PaidOn.Year is >= 1900 and <= 2100 && input.RequestId != Guid.Empty, "Choose a date from 1900–2100 and supply a request ID."); Choice(input.SalaryType, "Salary", "Advance", "Bonus", "Deduction");
        await using var tx = await LockSchedule(db, Branch(c).Id); var prior = await db.SalaryEntries.FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.RequestId == input.RequestId);
        if (prior is not null)
        {
            Check(prior.EmployeeId == input.EmployeeId && prior.PaidOn == input.PaidOn && prior.SalaryType == input.SalaryType && prior.Amount == input.Amount && prior.Comments == Clean(input.Comments), "This salary request was already used with different values.", 409);
            return Results.Ok(SalaryView(prior));
        }
        var employee = await Find<Employee>(db, Branch(c).Id, input.EmployeeId); Check(employee.IsActive, "Choose an active employee.");
        var entry = new SalaryEntry { BranchId = Branch(c).Id, EmployeeId = employee.Id, EmployeeName = employee.Name, EmployeeKind = employee.Kind, PaidOn = input.PaidOn, SalaryType = input.SalaryType, Amount = input.Amount, Comments = Clean(input.Comments), RequestId = input.RequestId };
        db.SalaryEntries.Add(entry); Audit(db, c, "salary.recorded"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Created($"/api/operations/manage/salaries/{entry.Id}", SalaryView(entry));
    }
    private static async Task<IResult> SalaryExport(string? q, bool? active, Guid? employeeId, string? kind, string? salaryType, DateOnly? from, DateOnly? to, string? format, HttpContext c, SalonDbContext db)
    {
        var query = SalaryQuery(q, active, employeeId, kind, salaryType, from, to, c, db); Check(await query.CountAsync() <= 5000, "Narrow the export to at most 5,000 rows."); var rows = await query.OrderBy(x => x.PaidOn).ThenBy(x => x.Id).ToListAsync();
        if (format == "json") return Results.File(JsonSerializer.SerializeToUtf8Bytes(new { schema = "salon.salaries.v1", branch = Branch(c).Code, currency = Branch(c).CurrencyCode, items = rows.Select(SalaryView) }, new JsonSerializerOptions(JsonSerializerDefaults.Web)), "application/json", "Salaries.json");
        Check(format is null or "xlsx", "Choose xlsx or json.");
        return Results.File(SpreadsheetTables.Write(["Date", "Employee type", "Employee name", "Salary type", "Amount", "Comment", "Active", "Source ID"], rows.Select(x => new[] { x.PaidOn.ToString("yyyy-MM-dd"), x.EmployeeKind, x.EmployeeName, x.SalaryType, x.Amount.ToString(CultureInfo.InvariantCulture), x.Comments, x.IsActive.ToString(), x.Id.ToString() }), "Salaries"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Salaries.xlsx");
    }
    private static void MapSettings(RouteGroupBuilder owner)
    {
        owner.MapGet("/settings", async (HttpContext c, SalonDbContext db) => Results.Ok(await SettingsView(c, db)));
        owner.MapPut("/settings/reminders", async (ReminderSettingsInput input, HttpContext c, SalonDbContext db) =>
        {
            await using var tx = await LockSchedule(db, Branch(c).Id); var settings = await SettingsForSave(input.Version, c, db); CopyFields(input, settings); Touch(settings); Audit(db, c, "settings.reminders-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(await SettingsView(c, db));
        });
        owner.MapPut("/settings/rewards", async (RewardSettingsInput input, HttpContext c, SalonDbContext db) =>
        {
            Validate(input); Precision(input.RedeemPrice); await using var tx = await LockSchedule(db, Branch(c).Id); var settings = await SettingsForSave(input.Version, c, db); CopyFields(input, settings); Touch(settings); Audit(db, c, "settings.rewards-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(await SettingsView(c, db));
        });
        owner.MapPut("/settings/holidays", SaveHolidays);
        owner.MapGet("/branches", async (HttpContext c, SalonDbContext db) =>
        {
            var user = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var branches = await db.UserBranches.Where(x => x.UserId == user).Select(x => x.Branch).OrderBy(x => x.Name).ToListAsync(); return Results.Ok(branches.Select(x => BranchView(x, Branch(c).Id)));
        });
        owner.MapPut("/branch", SaveBranch);
        owner.MapPost("/branch/logo", async (LocalFileInput input, HttpContext c, SalonDbContext db) =>
        {
            var bytes = ReadFile(input, false); await using var tx = await LockSchedule(db, Branch(c).Id); var branch = Branch(c); Check(branch.ProfileVersion == input.Version, "Branch details changed. Reload before saving.", 409); branch.Logo = bytes; branch.LogoContentType = input.ContentType; branch.ProfileVersion = Guid.NewGuid(); Audit(db, c, "branch.logo-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(BranchView(branch, branch.Id));
        });
        owner.MapGet("/branch/logo", (HttpContext c) => Branch(c).Logo is null ? Results.NotFound() : Results.File(Branch(c).Logo!, Branch(c).LogoContentType, "branch-logo"));
    }
    private static async Task<object> SettingsView(HttpContext c, SalonDbContext db) => new { settings = await db.BranchSettings.AsNoTracking().FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id) ?? new BranchSettings { Id = Guid.Empty, BranchId = Branch(c).Id, Version = Guid.Empty }, holidays = await db.BranchHolidays.AsNoTracking().Where(x => x.BranchId == Branch(c).Id).OrderBy(x => x.Date).Select(x => new { x.Date, x.Description }).ToListAsync(), deliveryConfigured = false };
    private static async Task<BranchSettings> SettingsForSave(Guid version, HttpContext c, SalonDbContext db)
    {
        var item = await db.BranchSettings.FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id);
        if (item is null) { Check(version == Guid.Empty, "Settings changed. Reload before saving.", 409); item = new BranchSettings { BranchId = Branch(c).Id }; db.BranchSettings.Add(item); }
        else Version(item, version); return item;
    }
    private static async Task<IResult> SaveHolidays(HolidaysInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); foreach (var row in input.Holidays) { Check(row is not null, "Choose a holiday date and description."); Validate(row!); Check(row!.Date.Year is >= 1900 and <= 2100 && Clean(row.Description).Length > 0, "Choose holiday dates from 1900–2100 with descriptions."); }
        Check(input.Holidays.Select(x => x.Date).Distinct().Count() == input.Holidays.Count, "Holiday dates must be unique.");
        await using var tx = await LockSchedule(db, Branch(c).Id); var settings = await SettingsForSave(input.Version, c, db); var zone = TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId);
        var upcoming = await db.Appointments.Where(x => x.BranchId == Branch(c).Id && x.EndsAtUtc > DateTime.UtcNow && x.Status != "Cancelled" && x.Status != "Completed").ToListAsync();
        Check(!upcoming.Any(x => input.Holidays.Any(h => h.Date == DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(x.StartsAtUtc, DateTimeKind.Utc), zone)))), "Reschedule or cancel future appointments before adding their dates as holidays.", 409);
        await db.BranchHolidays.Where(x => x.BranchId == Branch(c).Id).ExecuteDeleteAsync();
        db.BranchHolidays.AddRange(input.Holidays.Select(x => new BranchHoliday { BranchId = Branch(c).Id, Date = x.Date, Description = Clean(x.Description) })); Touch(settings); Audit(db, c, "settings.holidays-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(await SettingsView(c, db));
    }
    private static object BranchView(Branch x, Guid selected) => new { x.Id, version = x.ProfileVersion, x.Code, x.Name, x.SalonName, x.Address, x.Phone, x.Email, x.Website, x.GstNumber, x.StartMinute, x.EndMinute, x.IsActive, x.TimeZoneId, x.CurrencyCode, selected = x.Id == selected, hasLogo = x.Logo is not null };
    private static async Task<IResult> SaveBranch(BranchProfileInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Name).Length > 0 && Clean(input.SalonName).Length > 0, "Enter branch and salon names."); Email(input.Email); if (!string.IsNullOrWhiteSpace(input.Phone)) Phone(input.Phone);
        Check(string.IsNullOrWhiteSpace(input.Website) || Uri.TryCreate(input.Website, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http", "Enter an http/https website address or leave it empty.");
        Check(input.StartMinute >= 0 && input.EndMinute <= 1440 && input.StartMinute < input.EndMinute, "Choose opening hours within the same day.");
        await using var tx = await LockSchedule(db, Branch(c).Id); var branch = Branch(c); Check(branch.ProfileVersion == input.Version, "Branch details changed. Reload before saving.", 409); CopyFields(input, branch);
        var bookings = await db.AppointmentItems.Include(x => x.Provider).Where(x => x.BranchId == branch.Id && x.EndsAtUtc > DateTime.UtcNow && x.Appointment.Status != "Cancelled" && x.Appointment.Status != "Completed").ToListAsync();
        Check(bookings.All(x => BookingEndpoints.InWorkingHours(x.Provider, branch, x.StartsAtUtc, x.EndsAtUtc)), "Reschedule future appointments before reducing branch working hours.", 409);
        branch.ProfileVersion = Guid.NewGuid(); Audit(db, c, "branch.profile-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(BranchView(branch, branch.Id));
    }
}
