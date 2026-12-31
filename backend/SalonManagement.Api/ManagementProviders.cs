using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal static partial class ManagementEndpoints
{
    public static void ApplyProfile(Employee item, ProviderProfileInput input, HttpContext c)
    {
        Validate(input); Precision(input.ServiceCommission); Precision(input.ProductCommission); Precision(input.MonthlySalary, 2); Choice(input.Gender, "Unspecified", "Male", "Female", "Other");
        if (!string.IsNullOrWhiteSpace(input.EmergencyPhone)) Phone(input.EmergencyPhone);
        Check(input.DateOfBirth is null || input.DateOfBirth <= Today(c), "Date of birth cannot be in the future."); CopyFields(input, item);
    }
    private static object ProviderView(Employee x) => new { x.Id, x.Version, x.IsActive, x.Name, x.Code, x.Kind, x.Phone, x.Email, x.Department, x.Speciality, x.StartMinute, x.EndMinute, x.WorkingDays, x.JoinedOn,
        profile = new { x.ServiceCommission, x.ProductCommission, x.MonthlySalary, x.DateOfBirth, x.ProviderType, x.EmergencyPhone, x.EmergencyPerson, x.Address, x.Gender, x.AttendanceId }, hasAccount = x.AccountUserId != null };
    private static async Task<Employee> Provider(Guid id, HttpContext c, SalonDbContext db)
    { var x = await Find<Employee>(db, Branch(c).Id, id); Check(x.Kind == "Provider", "This record is not a service provider.", 404); return x; }
    private static void MapProviders(RouteGroupBuilder owner)
    {
        owner.MapGet("/providers", Providers);
        owner.MapGet("/providers/export", ProviderExport);
        owner.MapGet("/providers/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(ProviderView(await Provider(id, c, db))));
        owner.MapGet("/providers/{id:guid}/commissions", async (Guid id, HttpContext c, SalonDbContext db) =>
        {
            var employee = await Provider(id, c, db); var rows = await db.ProviderCommissions.Include(x => x.Service).Where(x => x.BranchId == Branch(c).Id && x.EmployeeId == id).OrderBy(x => x.Service.Name).Select(x => new { x.ServiceId, serviceName = x.Service.Name, x.Percent }).ToListAsync(); return Results.Ok(new { employee.Version, defaultPercent = employee.ServiceCommission, items = rows });
        });
        owner.MapPut("/providers/{id:guid}/commissions", async (Guid id, CommissionInput input, HttpContext c, SalonDbContext db) =>
        {
            Validate(input); Precision(input.Percent); await using var tx = await LockSchedule(db, Branch(c).Id); var employee = await Provider(id, c, db); Version(employee, input.Version); var service = await Find<SalonService>(db, Branch(c).Id, input.ServiceId); Check(service.IsActive, "Choose an active service.");
            var row = await db.ProviderCommissions.FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.EmployeeId == id && x.ServiceId == input.ServiceId);
            if (row is null) { row = new ProviderCommission { BranchId = Branch(c).Id, EmployeeId = id, ServiceId = input.ServiceId }; db.ProviderCommissions.Add(row); } row.Percent = input.Percent; Touch(employee); Audit(db, c, "provider.commission-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { employee.Version });
        });
        owner.MapPost("/providers/{id:guid}/commissions/{serviceId:guid}/remove", async (Guid id, Guid serviceId, VersionInput input, HttpContext c, SalonDbContext db) =>
        {
            await using var tx = await LockSchedule(db, Branch(c).Id); var employee = await Provider(id, c, db); Version(employee, input.Version); await db.ProviderCommissions.Where(x => x.BranchId == Branch(c).Id && x.EmployeeId == id && x.ServiceId == serviceId).ExecuteDeleteAsync(); Touch(employee); Audit(db, c, "provider.commission-removed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { employee.Version });
        });
        owner.MapGet("/providers/{id:guid}/documents", async (Guid id, HttpContext c, SalonDbContext db) => { await Provider(id, c, db); return Results.Ok(await db.ProviderDocuments.Where(x => x.BranchId == Branch(c).Id && x.EmployeeId == id).Select(x => new { x.Kind, x.FileName, x.ContentType }).ToListAsync()); });
        owner.MapPost("/providers/{id:guid}/documents/{kind}", SaveDocument);
        owner.MapGet("/providers/{id:guid}/documents/{kind}", async (Guid id, string kind, HttpContext c, SalonDbContext db) =>
        {
            await Provider(id, c, db); Choice(kind, "Photo", "Id"); var row = await db.ProviderDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.EmployeeId == id && x.Kind == kind); return row is null ? Results.NotFound() : Results.File(row.Content, row.ContentType, row.FileName);
        });
        owner.MapPost("/providers/{id:guid}/account", CreateAccount);
    }
    private static async Task<IResult> Providers(string? q, bool? active, string? sort, bool? descending, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = ProviderQuery(q, active, c, db); var (number, size) = Paging(page, pageSize); sort ??= "Name"; Choice(sort, "Name", "Phone", "EmergencyPhone", "EmergencyPerson", "AttendanceId");
        var total = await query.CountAsync(); var ordered = descending == true ? query.OrderByDescending(x => EF.Property<string>(x, sort)) : query.OrderBy(x => EF.Property<string>(x, sort));
        var rows = await ordered.ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync(); return Results.Ok(new { items = rows.Select(ProviderView), total, page = number, pageSize = size });
    }
    private static IQueryable<Employee> ProviderQuery(string? q, bool? active, HttpContext c, SalonDbContext db)
    {
        var query = db.Employees.AsNoTracking().Where(x => x.BranchId == Branch(c).Id && x.Kind == "Provider"); if (active is not null) query = query.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Name.ToUpper().Contains(text) || x.Phone.Contains(text) || x.AttendanceId.ToUpper().Contains(text)); } return query;
    }
    private static async Task<IResult> ProviderExport(string? q, bool? active, string? format, HttpContext c, SalonDbContext db)
    {
        var query = ProviderQuery(q, active, c, db); Check(await query.CountAsync() <= 5000, "Narrow the export to at most 5,000 providers."); var rows = await query.OrderBy(x => x.Name).ToListAsync();
        if (format == "json") return Results.File(JsonSerializer.SerializeToUtf8Bytes(new { schema = "salon.providers.v1", branch = Branch(c).Code, currency = Branch(c).CurrencyCode, items = rows.Select(ProviderView), commissions = await db.ProviderCommissions.Where(x => x.BranchId == Branch(c).Id && rows.Select(y => y.Id).Contains(x.EmployeeId)).Select(x => new { x.EmployeeId, x.ServiceId, x.Percent }).ToListAsync() }, new JsonSerializerOptions(JsonSerializerDefaults.Web)), "application/json", "Providers.json");
        Check(format is null or "xlsx", "Choose xlsx or json.");
        return Results.File(SpreadsheetTables.Write(["Name", "Code", "Contact number", "Email", "Service commission", "Product commission", "Monthly salary", "Date of birth", "Provider type", "Working start minute", "Working end minute", "Working days", "Emergency contact", "Emergency person", "Address", "Gender", "Joining date", "Attendance ID", "Active", "Source ID"], rows.Select(x => new[] { x.Name, x.Code, x.Phone, x.Email, x.ServiceCommission.ToString(CultureInfo.InvariantCulture), x.ProductCommission.ToString(CultureInfo.InvariantCulture), x.MonthlySalary.ToString(CultureInfo.InvariantCulture), x.DateOfBirth?.ToString("yyyy-MM-dd") ?? "", x.ProviderType, x.StartMinute.ToString(), x.EndMinute.ToString(), x.WorkingDays, x.EmergencyPhone, x.EmergencyPerson, x.Address, x.Gender, x.JoinedOn?.ToString("yyyy-MM-dd") ?? "", x.AttendanceId, x.IsActive.ToString(), x.Id.ToString() }), "Providers"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Providers.xlsx");
    }
    private static byte[] ReadFile(LocalFileInput input, bool allowPdf)
    {
        Validate(input); byte[] bytes; try { bytes = Convert.FromBase64String(input.Content); } catch (FormatException) { throw new OperationFailure(400, "The file content is invalid."); }
        Check(bytes.Length is > 0 && bytes.Length <= (allowPdf ? 5000000 : 2000000), allowPdf ? "ID documents must be at most 5 MB." : "Images must be at most 2 MB.");
        var valid = input.ContentType switch { "image/png" => bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "image/jpeg" => bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }), "application/pdf" => allowPdf && bytes.AsSpan().StartsWith("%PDF-"u8), _ => false };
        Check(valid, allowPdf ? "Choose a PNG, JPEG or PDF matching its file type." : "Choose a PNG or JPEG matching its file type."); return bytes;
    }
    private static async Task<IResult> SaveDocument(Guid id, string kind, LocalFileInput input, HttpContext c, SalonDbContext db)
    {
        Choice(kind, "Photo", "Id"); var bytes = ReadFile(input, kind == "Id"); await using var tx = await LockSchedule(db, Branch(c).Id); var employee = await Provider(id, c, db); Version(employee, input.Version);
        var row = await db.ProviderDocuments.FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.EmployeeId == id && x.Kind == kind);
        if (row is null) { row = new ProviderDocument { BranchId = Branch(c).Id, EmployeeId = id, Kind = kind }; db.ProviderDocuments.Add(row); }
        row.Content = bytes; row.ContentType = input.ContentType; row.FileName = Path.GetFileName(input.FileName); Touch(row); Touch(employee); Audit(db, c, "provider.document-saved"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { employee.Version, row.Kind, row.FileName });
    }
    private static async Task<IResult> CreateAccount(Guid id, ProviderAccountInput input, HttpContext c, SalonDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
    {
        Validate(input); Check(input.Password == input.ConfirmPassword, "The passwords must match.");
        await using var tx = await LockSchedule(db, Branch(c).Id); var employee = await Provider(id, c, db); Version(employee, input.Version); Check(employee.IsActive && employee.AccountUserId is null, "Choose an active provider without an existing account.", 409);
        if (!await roles.RoleExistsAsync(Roles.ServiceProvider)) { var roleResult = await roles.CreateAsync(new IdentityRole(Roles.ServiceProvider)); Check(roleResult.Succeeded, "Provider account role could not be prepared.", 409); }
        var user = new ApplicationUser { UserName = Clean(input.Username), Email = Clean(input.Email), DisplayName = employee.Name, IsActive = true };
        var result = await users.CreateAsync(user, input.Password); Check(result.Succeeded, string.Join(" ", result.Errors.Select(x => x.Description)));
        var assigned = await users.AddToRoleAsync(user, Roles.ServiceProvider); Check(assigned.Succeeded, "The provider role could not be assigned.", 409);
        db.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = employee.BranchId }); employee.AccountUserId = user.Id; Touch(employee); Audit(db, c, "provider.account-created"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { employee.Version, hasAccount = true, role = Roles.ServiceProvider, signInEmail = user.Email });
    }
    private static async Task<IResult> MySchedule(DateOnly? from, DateOnly? to, HttpContext c, SalonDbContext db)
    {
        var user = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!; var employee = await db.Employees.FirstOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.AccountUserId == user && x.Kind == "Provider" && x.IsActive); Check(employee is not null, "No active provider profile is linked to this account.", 403);
        var first = from ?? Today(c); var last = to ?? first.AddDays(7); Check(last >= first && last.DayNumber - first.DayNumber <= 93, "Choose a range of at most 93 days."); var zone = TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId); var start = TimeZoneInfo.ConvertTimeToUtc(first.ToDateTime(TimeOnly.MinValue), zone); var end = TimeZoneInfo.ConvertTimeToUtc(last.AddDays(1).ToDateTime(TimeOnly.MinValue), zone);
        var rows = await db.AppointmentItems.Where(x => x.BranchId == Branch(c).Id && x.ProviderId == employee!.Id && x.StartsAtUtc >= start && x.StartsAtUtc < end).OrderBy(x => x.StartsAtUtc).Select(x => new { x.ServiceName, clientName = x.Appointment.Client.Name, x.StartsAtUtc, x.EndsAtUtc, x.Appointment.Status }).Take(1001).ToListAsync(); Check(rows.Count <= 1000, "Narrow the date range."); return Results.Ok(new { items = rows });
    }
}
