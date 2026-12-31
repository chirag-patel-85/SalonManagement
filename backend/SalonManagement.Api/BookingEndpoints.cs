using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static class BookingEndpoints
{
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/appointments", List);
        routes.MapGet("/calendar", List);
        routes.MapGet("/appointments/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(View(await Load(db, Branch(c).Id, id))));
        routes.MapPost("/appointments", (AppointmentInput input, HttpContext c, SalonDbContext db) => Save(null, input, c, db));
        routes.MapPut("/appointments/{id:guid}", (Guid id, AppointmentInput input, HttpContext c, SalonDbContext db) => Save(id, input, c, db));
        routes.MapPost("/appointments/check", async (AppointmentInput input, Guid? excludeId, HttpContext c, SalonDbContext db) =>
        {
            if (excludeId is not null) await Load(db, Branch(c).Id, excludeId.Value);
            var items = await Prepare(input, excludeId, Branch(c), db);
            return Results.Ok(new { available = true, total = items.Sum(x => x.Price), message = "These times are available now. Availability is checked again when you save." });
        });
        routes.MapPost("/appointments/{id:guid}/status", ChangeStatus);
    }

    private static async Task<IResult> List(DateOnly? from, DateOnly? to, Guid? providerId, string? status,
        string? q, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        var first = from ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
        var last = to ?? first.AddDays(7);
        Check(last > first && last.DayNumber - first.DayNumber <= 93, "Choose a range from 1 to 93 days. The end date is exclusive.");
        var start = TimeZoneInfo.ConvertTimeToUtc(first.ToDateTime(TimeOnly.MinValue), zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(last.ToDateTime(TimeOnly.MinValue), zone);
        var query = db.Appointments.Include(x => x.Client).Include(x => x.Items).Where(x => x.BranchId == branch.Id && x.StartsAtUtc < end && x.EndsAtUtc > start);
        if (providerId is not null) query = query.Where(x => x.Items.Any(i => i.ProviderId == providerId));
        if (!string.IsNullOrWhiteSpace(status)) { Choice(status, "Pending", "CheckedIn", "Completed", "Cancelled"); query = query.Where(x => x.Status == status); }
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Client.Name.ToUpper().Contains(text) || x.Client.Phone.Contains(text)); }
        Check(await query.CountAsync() <= 2000, "Too many bookings in this range. Narrow the date or provider filter.");
        var rows = await query.AsSplitQuery().OrderBy(x => x.StartsAtUtc).ToListAsync();
        return Results.Ok(new { from = first, to = last, branch.TimeZoneId, items = rows.Select(View), total = rows.Count });
    }

    private static async Task<Appointment> Load(SalonDbContext db, Guid branchId, Guid id) =>
        await db.Appointments.Include(x => x.Client).Include(x => x.Items).SingleOrDefaultAsync(x => x.BranchId == branchId && x.Id == id)
            ?? throw new OperationFailure(404, "Appointment not found in this branch.");

    private static async Task<IResult> Save(Guid? id, AppointmentInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input);
        Check(input.RequestId != Guid.Empty, "A booking request ID is required.");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        if (id is null)
        {
            var prior = await db.Appointments.Include(x => x.Client).Include(x => x.Items).SingleOrDefaultAsync(x => x.BranchId == Branch(c).Id && x.RequestId == input.RequestId);
            if (prior is not null)
            {
                Check(prior.ClientId == input.ClientId && prior.Source == Clean(input.Source) && prior.Notes == Clean(input.Notes)
                    && prior.Items.Count == input.Items.Count && prior.Items.All(old => input.Items.Any(requested => requested is not null
                        && requested.ServiceId == old.ServiceId && requested.ProviderId == old.ProviderId && requested.StartsAt.UtcDateTime == old.StartsAtUtc)),
                    "This request ID has already been used for a different booking.", 409);
                return Results.Ok(View(prior));
            }
        }
        var item = id is null ? new Appointment { BranchId = Branch(c).Id, RequestId = input.RequestId } : await Load(db, Branch(c).Id, id.Value);
        if (id is not null)
        {
            Version(item, input.Version);
            Check(item.Status == "Pending", "Only pending appointments can be rescheduled or edited.", 409);
            Check(input.RequestId == item.RequestId, "Keep the original booking request ID when editing.");
        }
        var lines = await Prepare(input, id, Branch(c), db);
        item.ClientId = input.ClientId;
        item.Client = await Find<Client>(db, item.BranchId, input.ClientId);
        item.Source = Clean(input.Source); item.Notes = Clean(input.Notes);
        if (id is not null) db.AppointmentItems.RemoveRange(item.Items);
        item.Items = lines;
        foreach (var line in lines) { line.AppointmentId = item.Id; line.Appointment = item; }
        item.StartsAtUtc = lines.Min(x => x.StartsAtUtc); item.EndsAtUtc = lines.Max(x => x.EndsAtUtc); item.Total = lines.Sum(x => x.Price); Touch(item);
        if (id is null) db.Appointments.Add(item);
        Audit(db, c, id is null ? "appointment.created" : "appointment.rescheduled");
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/appointments/{item.Id}", View(item)) : Results.Ok(View(item));
    }

    private static async Task<List<AppointmentItem>> Prepare(AppointmentInput input, Guid? excludeId, Branch branch, SalonDbContext db)
    {
        Validate(input);
        Check((await Find<Client>(db, branch.Id, input.ClientId)).IsActive, "Choose an active client.");
        Check(input.Items is not null && input.Items.All(x => x is not null), "Choose at least one service and provider.");
        var lines = new List<AppointmentItem>();
        foreach (var requested in input.Items!)
        {
            Check(requested.StartsAt != default && requested.StartsAt.Year is >= 2000 and <= 2100, "Choose a valid appointment date and time.");
            var service = await Find<SalonService>(db, branch.Id, requested.ServiceId);
            var category = await Find<ServiceCategory>(db, branch.Id, service.CategoryId);
            var provider = await Find<Employee>(db, branch.Id, requested.ProviderId);
            Check(service.IsActive && category.IsActive, "Choose an active service and category.");
            Check(service.DurationMinutes > 0, "This service has no scheduling duration. Set a positive duration before booking it.", 409);
            Check(provider.IsActive && provider.Kind == "Provider", "Choose an active service provider.");
            var start = requested.StartsAt.UtcDateTime;
            var end = start.AddMinutes(service.DurationMinutes);
            Check(start.Ticks % TimeSpan.TicksPerMinute == 0, "Choose appointment times to the nearest minute.");
            if (lines.Count > 0)
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
                Check(TimeZoneInfo.ConvertTimeFromUtc(start, zone).Date == TimeZoneInfo.ConvertTimeFromUtc(lines[0].StartsAtUtc, zone).Date,
                    "All services in an appointment must be on the same branch-local day.");
            }
            Check(InWorkingHours(provider, branch, start, end), $"{provider.Name} is not working during the selected time.", 409);
            var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(start, TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId)));
            Check(!await db.BranchHolidays.AnyAsync(x => x.BranchId == branch.Id && x.Date == localDate), "The branch is closed for a holiday on this date.", 409);
            Check(lines.All(x => x.StartsAtUtc >= end || x.EndsAtUtc <= start), "A client cannot receive overlapping services in one booking.", 409);
            var conflicts = db.AppointmentItems.Where(x => x.BranchId == branch.Id && x.AppointmentId != excludeId && x.Appointment.Status != "Cancelled" && x.StartsAtUtc < end && x.EndsAtUtc > start);
            Check(!await conflicts.AnyAsync(x => x.ProviderId == requested.ProviderId), $"{provider.Name} already has an appointment at that time.", 409);
            Check(!await conflicts.AnyAsync(x => x.Appointment.ClientId == input.ClientId), "This client already has an appointment at that time.", 409);
            lines.Add(new AppointmentItem { BranchId = branch.Id, ServiceId = service.Id, ProviderId = provider.Id,
                ServiceName = service.Name, ProviderName = provider.Name, Price = service.Price, DurationMinutes = service.DurationMinutes, StartsAtUtc = start, EndsAtUtc = end });
        }
        return lines;
    }

    private static async Task<IResult> ChangeStatus(Guid id, StatusInput input, HttpContext c, SalonDbContext db)
    {
        Choice(input.Status, "Pending", "CheckedIn", "Completed", "Cancelled");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var item = await Load(db, Branch(c).Id, id); Version(item, input.Version);
        var allowed = item.Status switch
        {
            "Pending" => input.Status is "CheckedIn" or "Cancelled",
            "CheckedIn" => input.Status is "Completed" or "Cancelled",
            _ => false
        };
        Check(allowed, "That appointment status transition is not allowed.", 409);
        item.Status = input.Status; Touch(item); Audit(db, c, "appointment.status-changed");
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        return Results.Ok(View(item));
    }

    internal static bool InWorkingHours(Employee provider, Branch branch, DateTime start, DateTime end)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(start, DateTimeKind.Utc), zone);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(end, DateTimeKind.Utc), zone);
        var day = localStart.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)localStart.DayOfWeek;
        return localStart.Date == localEnd.Date && provider.WorkingDays.Split(',').Contains(day.ToString())
            && localStart.TimeOfDay.TotalMinutes >= Math.Max(provider.StartMinute, branch.StartMinute) && localEnd.TimeOfDay.TotalMinutes <= Math.Min(provider.EndMinute, branch.EndMinute);
    }

    internal static object View(Appointment x) => new
    {
        x.Id, x.BranchId, x.Version, x.RequestId, x.ClientId, clientName = x.Client?.Name, clientPhone = x.Client?.Phone,
        x.Status, x.Source, x.Notes, startsAtUtc = Utc(x.StartsAtUtc), endsAtUtc = Utc(x.EndsAtUtc), x.Total,
        items = x.Items.OrderBy(i => i.StartsAtUtc).Select(i => new { i.Id, i.ServiceId, i.ProviderId, i.ServiceName, i.ProviderName, i.DurationMinutes, i.Price, startsAtUtc = Utc(i.StartsAtUtc), endsAtUtc = Utc(i.EndsAtUtc) })
    };
    private static DateTime Utc(DateTime date) => DateTime.SpecifyKind(date, DateTimeKind.Utc);
}
