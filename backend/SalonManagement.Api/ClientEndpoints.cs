using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record ClientDisplay(Client Client, DateOnly? FirstVisit, DateOnly? LastVisit, string LastServices, string LastProviders, decimal? LastBillAmount, string Segment);
internal static partial class ClientEndpoints
{
    private static readonly string[] DefaultSources = ["Client reference", "Cold Calling", "Facebook", "Twitter", "Instagram", "Other Social Media", "Website", "Walk-in", "Flex", "Flyer", "Newspaper", "SMS", "Street Hoardings", "Event", "TV/Radio"];
    public static void Map(RouteGroupBuilder routes)
    {
        routes.MapGet("/clients", async ([AsParameters] ClientQuery query, HttpContext c, SalonDbContext db) =>
        {
            if (query.IncludeSummary != true && query.ClientId is null && query.Name is null && query.Phone is null && query.Email is null && query.Source is null && query.AssignedEmployeeId is null && query.ServiceId is null && query.Gender is null && query.Segment is null && query.Sort is null)
            {
                var clients = db.Clients.AsNoTracking().Where(x => x.BranchId == Branch(c).Id); if (query.Active is not null) clients = clients.Where(x => x.IsActive == query.Active);
                if (!string.IsNullOrWhiteSpace(query.Q)) { var term = query.Q.Trim().ToUpperInvariant(); clients = clients.Where(x => x.Name.ToUpper().Contains(term) || x.Phone.Contains(term) || x.Email.ToUpper().Contains(term)); }
                var (number, length) = Paging(query.Page, query.PageSize); return Results.Ok(new PageResult<object>((await clients.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((number - 1) * length).Take(length).ToListAsync()).Select(Basic).ToList(), await clients.CountAsync(), number, length));
            }
            var all = await Read(c, db, query.AsOf); var selected = await FilterRows(all, query, c, db); var (page, size) = Paging(query.Page, query.PageSize);
            return Results.Ok(new PageResult<object>(Sort(selected, query).Skip((page - 1) * size).Take(size).Select(View).ToList(), selected.Count, page, size));
        });
        routes.MapGet("/clients/segments", async (DateOnly? asOf, HttpContext c, SalonDbContext db) =>
        {
            var rows = (await Read(c, db, asOf)).Where(x => x.Client.IsActive).ToList();
            return Results.Ok(new { existing = rows.Count, active = rows.Count(x => x.Segment == "Active"), churnPrediction = rows.Count(x => x.Segment == "Churn"), defected = rows.Count(x => x.Segment == "Defected"), neverVisited = rows.Count(x => x.Segment == "New"), activeDays = 60, defectedAfterDays = 120, asOf = asOf ?? Today(c) });
        });
        routes.MapGet("/clients/{id:guid}/profile", async (Guid id, HttpContext c, SalonDbContext db) =>
        {
            var display = (await Read(c, db, null, id)).SingleOrDefault(); return display is null ? Results.NotFound() : Results.Ok(View(display));
        });
        routes.MapGet("/client-sources", async (string? q, HttpContext c, SalonDbContext db) =>
        {
            var names = DefaultSources.Concat(await db.Clients.Where(x => x.BranchId == Branch(c).Id).Select(x => x.Source).Distinct().ToListAsync()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).Where(x => string.IsNullOrWhiteSpace(q) || x.Contains(q, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x).ToList();
            return Results.Ok(new { items = names.Take(20).Select(SourceView), total = names.Count });
        });
        routes.MapGet("/client-sources/{key}", (string key) => { try { var name = Encoding.UTF8.GetString(Convert.FromBase64String(key.Replace('-', '+').Replace('_', '/') + new string('=', (4 - key.Length % 4) % 4))); Check(name.Length is > 0 and <= 60, "Invalid source."); return Results.Ok(SourceView(name)); } catch (FormatException) { return Results.BadRequest(); } });
        routes.MapPost("/clients/{id:guid}/delete", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, input, false, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/clients/{id:guid}/restore", (Guid id, VersionInput input, HttpContext c, SalonDbContext db) => State(id, input, true, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        MapFiles(routes);
    }
    private static object SourceView(string name) => new { id = Convert.ToBase64String(Encoding.UTF8.GetBytes(name)).TrimEnd('=').Replace('+', '-').Replace('/', '_'), name };
    private static DateOnly Today(HttpContext c) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId)));
    internal static object Basic(Client x) => new { x.Id, x.BranchId, x.Version, x.IsActive, x.Name, x.Phone, x.NormalizedPhone, x.Email, x.Address, x.Gender, x.Source, x.DateOfBirth, x.Anniversary, x.Notes, x.AssignedEmployeeId, x.ClientCode, x.InviteCode, x.SourceSystem, x.SourceRecordId };
    internal static string Reference(Client x) => x.SourceSystem == "salon-workspace" ? x.ClientCode : x.SourceRecordId ?? x.ClientCode;
    private static object View(ClientDisplay row) { var x = row.Client; return new { x.Id, x.Version, x.IsActive, x.Name, x.Phone, x.Email, x.Address, x.Gender, x.Source, x.DateOfBirth, x.Anniversary, x.Notes, x.ClientCode, displayId = Reference(x), x.InviteCode, x.AssignedEmployeeId, assignedEmployeeName = x.AssignedEmployee?.Name, row.FirstVisit, row.LastVisit, row.LastServices, row.LastProviders, row.LastBillAmount, row.Segment, points = x.ImportedPoints, pointsAreSourceSnapshot = true, x.ImportedFirstVisit, x.ImportedLastVisit, x.ImportedLastServices, x.ImportedLastProviders, x.ImportedLastBillAmount, x.SourceSystem, x.SourceRecordId }; }
    private static async Task<List<ClientDisplay>> Read(HttpContext c, SalonDbContext db, DateOnly? asOf, Guid? onlyId = null)
    {
        var branch = Branch(c); var today = asOf ?? Today(c); Check(today.Year is >= 1900 and <= 2100, "Choose a segment date between 1900 and 2100."); var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        var clientsQuery = db.Clients.AsNoTracking().Include(x => x.AssignedEmployee).Where(x => x.BranchId == branch.Id); if (onlyId is not null) clientsQuery = clientsQuery.Where(x => x.Id == onlyId);
        Check(await clientsQuery.CountAsync() <= 50000, "This client directory exceeds the 50,000-record interactive limit. Use a batched reporting implementation."); var clients = await clientsQuery.ToListAsync();
        var appointments = db.Appointments.AsNoTracking().Where(x => x.BranchId == branch.Id && x.Status == "Completed"); if (onlyId is not null) appointments = appointments.Where(x => x.ClientId == onlyId);
        var aggregates = appointments.GroupBy(x => x.ClientId).Select(x => new { ClientId = x.Key, First = x.Min(a => a.StartsAtUtc), Last = x.Max(a => a.StartsAtUtc) });
        var visits = await aggregates.ToDictionaryAsync(x => x.ClientId);
        var lastVisits = await (from a in appointments join v in aggregates on new { a.ClientId, Last = a.StartsAtUtc } equals new { v.ClientId, v.Last } select a).Include(x => x.Items).ToListAsync();
        var invoices = db.Invoices.AsNoTracking().Where(x => x.BranchId == branch.Id && x.Status == "Issued" && x.IssuedAtUtc != null); if (onlyId is not null) invoices = invoices.Where(x => x.ClientId == onlyId);
        var invoiceDates = invoices.GroupBy(x => x.ClientId).Select(x => new { ClientId = x.Key, Last = x.Max(a => a.IssuedAtUtc) });
        var latestInvoices = await (from a in invoices join v in invoiceDates on new { a.ClientId, Last = a.IssuedAtUtc } equals new { v.ClientId, v.Last } select a).Include(x => x.Lines).ToListAsync();
        var walkIns = invoices.Where(x => x.AppointmentId == null); var walkInDates = walkIns.GroupBy(x => x.ClientId).Select(x => new { ClientId = x.Key, First = x.Min(a => a.IssuedAtUtc), Last = x.Max(a => a.IssuedAtUtc) }); var walks = await walkInDates.ToDictionaryAsync(x => x.ClientId);
        var latestWalks = await (from a in walkIns join v in walkInDates on new { a.ClientId, Last = a.IssuedAtUtc } equals new { v.ClientId, v.Last } select a).Include(x => x.Lines).ToListAsync();
        var latestByClient = lastVisits.GroupBy(x => x.ClientId).ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.StartsAtUtc).ThenBy(v => v.Id).First());
        var walkByClient = latestWalks.GroupBy(x => x.ClientId).ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.IssuedAtUtc).ThenBy(v => v.Id).First());
        var billByClient = latestInvoices.GroupBy(x => x.ClientId).ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.IssuedAtUtc).ThenBy(v => v.Id).First());
        DateOnly Day(DateTime value) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), zone));
        var result = new List<ClientDisplay>();
        foreach (var client in clients)
        {
            var firstDates = new List<DateOnly>(); var lastDates = new List<DateOnly>(); if (client.ImportedFirstVisit is { } f) firstDates.Add(f); if (client.ImportedLastVisit is { } l) lastDates.Add(l);
            if (visits.TryGetValue(client.Id, out var v)) { firstDates.Add(Day(v.First)); lastDates.Add(Day(v.Last)); }
            if (walks.TryGetValue(client.Id, out var w)) { firstDates.Add(Day(w.First!.Value)); lastDates.Add(Day(w.Last!.Value)); }
            DateOnly? first = firstDates.Count == 0 ? null : firstDates.Min(); DateOnly? last = lastDates.Count == 0 ? null : lastDates.Max();
            var services = client.ImportedLastServices; var providers = client.ImportedLastProviders;
            latestByClient.TryGetValue(client.Id, out var latest); walkByClient.TryGetValue(client.Id, out var walk);
            if (latest is not null && (client.ImportedLastVisit is null || Day(latest.StartsAtUtc) >= client.ImportedLastVisit)) { services = string.Join(", ", latest.Items.OrderBy(x => x.StartsAtUtc).Select(x => x.ServiceName).Distinct()); providers = string.Join(", ", latest.Items.OrderBy(x => x.StartsAtUtc).Select(x => x.ProviderName).Distinct()); }
            if (walk is not null && (latest is null || walk.IssuedAtUtc >= latest.StartsAtUtc) && (client.ImportedLastVisit is null || Day(walk.IssuedAtUtc!.Value) >= client.ImportedLastVisit)) { services = string.Join(", ", walk.Lines.OrderBy(x => x.Position).Select(x => x.Description).Distinct()); providers = string.Join(", ", walk.Lines.Select(x => x.ProviderName).Where(x => x.Length > 0).Distinct()); }
            billByClient.TryGetValue(client.Id, out var invoice); var amount = client.ImportedLastBillAmount;
            if (invoice is not null && (client.ImportedLastVisit is null || Day(invoice.IssuedAtUtc!.Value) >= client.ImportedLastVisit)) amount = invoice.TotalMinor / 100m;
            var gap = last is null ? 0 : today.DayNumber - last.Value.DayNumber; var segment = last is null ? "New" : gap <= 60 ? "Active" : gap <= 120 ? "Churn" : "Defected";
            result.Add(new ClientDisplay(client, first, last, services, providers, amount, segment));
        }
        return result;
    }
    private static async Task<List<ClientDisplay>> FilterRows(List<ClientDisplay> rows, ClientQuery query, HttpContext c, SalonDbContext db)
    {
        var result = rows.AsEnumerable(); if (query.Active is not null) result = result.Where(x => x.Client.IsActive == query.Active);
        bool Has(string value, string? term) => string.IsNullOrWhiteSpace(term) || value.Contains(term.Trim(), StringComparison.OrdinalIgnoreCase);
        result = result.Where(x => Has(Reference(x.Client), query.ClientId) && Has(x.Client.Name, query.Name) && Has(x.Client.Phone, query.Phone) && Has(x.Client.Email, query.Email));
        if (!string.IsNullOrWhiteSpace(query.Q)) result = result.Where(x => Has($"{Reference(x.Client)} {x.Client.Name} {x.Client.Phone} {x.Client.Email} {x.Client.InviteCode}", query.Q));
        if (!string.IsNullOrWhiteSpace(query.Source)) result = result.Where(x => string.Equals(x.Client.Source, query.Source, StringComparison.OrdinalIgnoreCase));
        if (query.AssignedEmployeeId is not null) result = result.Where(x => x.Client.AssignedEmployeeId == query.AssignedEmployeeId);
        if (!string.IsNullOrWhiteSpace(query.Gender)) { Choice(query.Gender, "Unspecified", "Male", "Female", "Other"); result = result.Where(x => x.Client.Gender == query.Gender); }
        if (!string.IsNullOrWhiteSpace(query.Segment)) { Choice(query.Segment, "Active", "Churn", "Defected", "New"); result = result.Where(x => x.Segment == query.Segment); }
        if (query.ServiceId is not null)
        {
            await Find<SalonService>(db, Branch(c).Id, query.ServiceId.Value);
            var ids = await db.AppointmentItems.Where(x => x.BranchId == Branch(c).Id && x.ServiceId == query.ServiceId && x.Appointment.Status == "Completed").Select(x => x.Appointment.ClientId).Distinct().ToListAsync();
            var billed = await db.InvoiceLines.Where(x => x.BranchId == Branch(c).Id && x.ServiceId == query.ServiceId && x.Invoice.Status == "Issued" && x.Invoice.AppointmentId == null).Select(x => x.Invoice.ClientId).Distinct().ToListAsync(); var served = ids.Concat(billed).ToHashSet(); result = result.Where(x => served.Contains(x.Client.Id));
        }
        return result.ToList();
    }
    private static IOrderedEnumerable<ClientDisplay> Sort(IEnumerable<ClientDisplay> rows, ClientQuery query)
    {
        var key = query.Sort ?? "name"; Choice(key, "clientId", "name", "phone", "inviteCode", "firstVisit", "lastVisit", "lastServices", "lastProviders", "lastBillAmount", "gender", "points");
        Func<ClientDisplay, object?> selector = key switch { "clientId" => x => Reference(x.Client).All(char.IsAsciiDigit) ? "0-" + Reference(x.Client).TrimStart('0').PadLeft(200, '0') : "1-" + Reference(x.Client).ToUpperInvariant(), "phone" => x => x.Client.Phone, "inviteCode" => x => x.Client.InviteCode, "firstVisit" => x => x.FirstVisit, "lastVisit" => x => x.LastVisit, "lastServices" => x => x.LastServices, "lastProviders" => x => x.LastProviders, "lastBillAmount" => x => x.LastBillAmount, "gender" => x => x.Client.Gender, "points" => x => x.Client.ImportedPoints, _ => x => x.Client.Name.ToUpperInvariant() };
        return (query.Descending == true ? rows.OrderByDescending(selector) : rows.OrderBy(selector)).ThenBy(x => x.Client.Id);
    }
    internal static async Task CheckArchive(Guid id, HttpContext c, SalonDbContext db) => Check(!await db.Appointments.AnyAsync(x => x.BranchId == Branch(c).Id && x.ClientId == id && x.EndsAtUtc > DateTime.UtcNow && x.Status != "Cancelled" && x.Status != "Completed"), "Reschedule or cancel future appointments before archiving this client.", 409);
    private static async Task<IResult> State(Guid id, VersionInput input, bool active, HttpContext c, SalonDbContext db)
    {
        await using var tx = await LockSchedule(db, Branch(c).Id); var client = await Find<Client>(db, Branch(c).Id, id); Version(client, input.Version); if (!active) await CheckArchive(id, c, db); client.IsActive = active; Touch(client); Audit(db, c, active ? "client.restored" : "client.archived"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(Basic(client));
    }
}
