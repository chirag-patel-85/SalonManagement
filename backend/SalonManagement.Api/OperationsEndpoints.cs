using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static class OperationsEndpoints
{
    public static void MapOperations(this WebApplication app)
    {
        var routes = app.MapGroup("/api/operations").RequireAuthorization().AddEndpointFilter(Filter);
        PackageEndpoints.Map(routes);
        ManagementEndpoints.Map(routes);
        routes.MapGet("/summary", async (HttpContext c, SalonDbContext db) =>
        {
            var branch = Branch(c); var zone = TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
            var from = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), zone);
            var to = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), zone);
            var today = db.Appointments.Where(x => x.BranchId == branch.Id && x.StartsAtUtc < to && x.EndsAtUtc > from);
            return Results.Ok(new { appointmentsToday = await today.CountAsync(),
                activeClients = await db.Clients.CountAsync(x => x.BranchId == branch.Id && x.IsActive),
                enquiriesDue = await db.Enquiries.CountAsync(x => x.BranchId == branch.Id && x.Status == "Pending" && x.FollowUpOn <= date),
                appointments = (await today.Include(x => x.Client).Include(x => x.Items).OrderBy(x => x.StartsAtUtc).Take(20).ToListAsync()).Select(BookingEndpoints.View) });
        });
        routes.MapGet("/lookups", async (HttpContext c, SalonDbContext db) =>
        {
            var branch = Branch(c).Id;
            return Results.Ok(new
            {
                categories = await db.ServiceCategories.Where(x => x.BranchId == branch).OrderBy(x => x.Name).Take(1000).ToListAsync(),
                services = (await db.Services.Include(x => x.Category).Where(x => x.BranchId == branch).OrderBy(x => x.Name).Take(1000).ToListAsync()).Select(ServiceView),
                employees = (await db.Employees.Where(x => x.BranchId == branch).OrderBy(x => x.Name).Take(1000).ToListAsync()).Select(EmployeeView)
            });
        });
        routes.MapGet("/categories", async (HttpContext c, SalonDbContext db) => Results.Ok(await db.ServiceCategories.Where(x => x.BranchId == Branch(c).Id).OrderBy(x => x.Name).ToListAsync()));
        routes.MapPost("/categories", (CategoryInput input, HttpContext c, SalonDbContext db) => SaveCategory(null, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPut("/categories/{id:guid}", (Guid id, CategoryInput input, HttpContext c, SalonDbContext db) => SaveCategory(id, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));

        routes.MapGet("/services", ServiceManagementEndpoints.List);
        routes.MapGet("/services/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) =>
        {
            var item = await db.Services.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id && x.BranchId == Branch(c).Id);
            return item is null ? Results.NotFound() : Results.Ok(ServiceView(item));
        });
        routes.MapPost("/services", (ServiceInput input, HttpContext c, SalonDbContext db) => SaveService(null, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPut("/services/{id:guid}", (Guid id, ServiceInput input, HttpContext c, SalonDbContext db) => SaveService(id, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));

        routes.MapGet("/employees", async (string? q, string? kind, bool? active, int? page, int? pageSize, HttpContext c, SalonDbContext db) =>
        {
            var query = db.Employees.Where(x => x.BranchId == Branch(c).Id);
            if (active is not null) query = query.Where(x => x.IsActive == active);
            if (!string.IsNullOrWhiteSpace(kind)) { Choice(kind, "Provider", "Staff"); query = query.Where(x => x.Kind == kind); }
            if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Name.ToUpper().Contains(text) || x.Code.Contains(text) || x.Phone.Contains(text)); }
            var (number, size) = Paging(page, pageSize);
            return Results.Ok(new PageResult<object>((await query.OrderBy(x => x.Name).Skip((number - 1) * size).Take(size).ToListAsync()).Select(EmployeeView).ToList(), await query.CountAsync(), number, size));
        });
        routes.MapGet("/employees/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(EmployeeView(await Find<Employee>(db, Branch(c).Id, id))));
        routes.MapPost("/employees", (EmployeeInput input, HttpContext c, SalonDbContext db) => SaveEmployee(null, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPut("/employees/{id:guid}", (Guid id, EmployeeInput input, HttpContext c, SalonDbContext db) => SaveEmployee(id, input, c, db)).RequireAuthorization(p => p.RequireRole(Roles.Owner));

        ClientEndpoints.Map(routes);
        routes.MapGet("/clients/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(ClientEndpoints.Basic(await Find<Client>(db, Branch(c).Id, id))));
        routes.MapGet("/clients/{id:guid}/history", async (Guid id, HttpContext c, SalonDbContext db) =>
        {
            await Find<Client>(db, Branch(c).Id, id);
            var appointments = await db.Appointments.Include(x => x.Items).Where(x => x.BranchId == Branch(c).Id && x.ClientId == id).OrderByDescending(x => x.StartsAtUtc).Take(100).ToListAsync();
            return Results.Ok(new { appointments = appointments.Select(BookingEndpoints.View), enquiries = await db.Enquiries.Where(x => x.BranchId == Branch(c).Id && x.ClientId == id).OrderByDescending(x => x.CreatedAtUtc).Take(100).Select(x => new { x.Id, x.Subject, x.Status, x.FollowUpOn }).ToListAsync() });
        });
        routes.MapPost("/clients", (ClientInput input, HttpContext c, SalonDbContext db) => SaveClient(null, input, c, db));
        routes.MapPut("/clients/{id:guid}", (Guid id, ClientInput input, HttpContext c, SalonDbContext db) => SaveClient(id, input, c, db));

        routes.MapGet("/enquiries", async (string? q, string? status, string? temperature, DateOnly? followUpFrom, DateOnly? followUpTo, int? page, int? pageSize, HttpContext c, SalonDbContext db) =>
        {
            var query = db.Enquiries.Include(x => x.AssignedEmployee).Where(x => x.BranchId == Branch(c).Id);
            if (!string.IsNullOrWhiteSpace(status)) { Choice(status, "Pending", "Converted", "Closed"); query = query.Where(x => x.Status == status); }
            if (!string.IsNullOrWhiteSpace(temperature)) { Choice(temperature, "Hot", "Warm", "Cold"); query = query.Where(x => x.Temperature == temperature); }
            if (followUpFrom is not null) query = query.Where(x => x.FollowUpOn >= followUpFrom);
            if (followUpTo is not null) query = query.Where(x => x.FollowUpOn <= followUpTo);
            if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Name.ToUpper().Contains(text) || x.Phone.Contains(text) || x.Subject.ToUpper().Contains(text)); }
            var (number, size) = Paging(page, pageSize);
            return Results.Ok(new PageResult<object>((await query.OrderBy(x => x.FollowUpOn).ThenBy(x => x.Name).Skip((number - 1) * size).Take(size).ToListAsync()).Select(EnquiryView).ToList(), await query.CountAsync(), number, size));
        });
        routes.MapGet("/enquiries/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(EnquiryView(await Find<Enquiry>(db, Branch(c).Id, id))));
        routes.MapPost("/enquiries", (EnquiryInput input, HttpContext c, SalonDbContext db) => SaveEnquiry(null, input, c, db));
        routes.MapPut("/enquiries/{id:guid}", (Guid id, EnquiryInput input, HttpContext c, SalonDbContext db) => SaveEnquiry(id, input, c, db));
        routes.MapPost("/enquiries/{id:guid}/convert", ConvertEnquiry);
        BookingEndpoints.Map(routes);
        ServiceManagementEndpoints.Map(routes);
    }

    private static async Task<IResult> SaveCategory(Guid? id, CategoryInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input);
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var item = id is null ? new ServiceCategory { BranchId = Branch(c).Id } : await Find<ServiceCategory>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(item, input.Version);
        if (!input.IsActive) Check(!await db.Services.AnyAsync(x => x.CategoryId == item.Id && x.BranchId == item.BranchId && x.IsActive), "Archive or move active services before archiving their category.", 409);
        item.Name = Clean(input.Name); item.NormalizedName = item.Name.ToUpperInvariant(); item.IsActive = input.IsActive; Touch(item);
        if (id is null) db.ServiceCategories.Add(item);
        Audit(db, c, id is null ? "category.created" : "category.updated"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/categories/{item.Id}", item) : Results.Ok(item);
    }
    private static async Task<IResult> SaveService(Guid? id, ServiceInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Choice(input.Audience, "Everyone", "Men", "Women");
        Check(decimal.Round(input.Price, 4) == input.Price && decimal.Round(input.MembershipPrice, 4) == input.MembershipPrice, "Service prices support at most four decimal places.");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var category = await Find<ServiceCategory>(db, Branch(c).Id, input.CategoryId);
        Check(!input.IsActive || category.IsActive, "Select an active service category.");
        var item = id is null ? new SalonService { BranchId = Branch(c).Id } : await Find<SalonService>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(item, input.Version);
        item.Name = Clean(input.Name); item.Code = Clean(input.Code).ToUpperInvariant(); item.CategoryId = category.Id; item.Category = category;
        item.DurationMinutes = input.DurationMinutes; item.Price = input.Price; item.MembershipPrice = input.MembershipPrice; item.RewardPoints = input.RewardPoints;
        item.Audience = input.Audience; item.HideOnWebsite = input.HideOnWebsite; item.IsActive = input.IsActive; Touch(item);
        if (id is null) { item.SourceRecordId = item.Id.ToString(); db.Services.Add(item); }
        Audit(db, c, id is null ? "service.created" : "service.updated"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/services/{item.Id}", ServiceView(item)) : Results.Ok(ServiceView(item));
    }
    private static async Task<IResult> SaveEmployee(Guid? id, EmployeeInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Phone(input.Phone); Email(input.Email); Choice(input.Kind, "Provider", "Staff");
        Check(input.StartMinute >= 0 && input.EndMinute <= 1440 && input.StartMinute < input.EndMinute, "Working hours must start before they end within the same day.");
        var days = Clean(input.WorkingDays).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Check(days.Length is > 0 and <= 7 && days.All(x => int.TryParse(x, out var n) && n is >= 1 and <= 7), "Select at least one working day (Monday=1, Sunday=7).");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var item = id is null ? new Employee { BranchId = Branch(c).Id } : await Find<Employee>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(item, input.Version);
        item.Name = Clean(input.Name); item.Code = Clean(input.Code).ToUpperInvariant(); item.Kind = input.Kind; item.Phone = Clean(input.Phone); item.Email = Clean(input.Email);
        item.Department = Clean(input.Department); item.Speciality = Clean(input.Speciality); item.StartMinute = input.StartMinute; item.EndMinute = input.EndMinute;
        item.WorkingDays = string.Join(',', days.Distinct().Order()); item.JoinedOn = input.JoinedOn; item.IsActive = input.IsActive;
        if (input.Profile is not null) ManagementEndpoints.ApplyProfile(item, input.Profile, c);
        if (item.AccountUserId is not null && !item.IsActive)
            await db.WorkspaceSessions.Where(x => x.UserId == item.AccountUserId).ExecuteDeleteAsync();
        var upcoming = await db.AppointmentItems.Where(x => x.BranchId == item.BranchId && x.ProviderId == item.Id && x.EndsAtUtc > DateTime.UtcNow && x.Appointment.Status != "Cancelled").ToListAsync();
        Check(upcoming.All(x => item.IsActive && item.Kind == "Provider" && BookingEndpoints.InWorkingHours(item, Branch(c), x.StartsAtUtc, x.EndsAtUtc)), "Reschedule or cancel future appointments before changing this provider's availability.", 409);
        Touch(item); if (id is null) db.Employees.Add(item);
        Audit(db, c, id is null ? "employee.created" : "employee.updated"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/employees/{item.Id}", EmployeeView(item)) : Results.Ok(EmployeeView(item));
    }
    private static async Task<IResult> SaveClient(Guid? id, ClientInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); var phone = Phone(input.Phone); Email(input.Email); Choice(input.Gender, "Unspecified", "Male", "Female", "Other");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Branch(c).TimeZoneId)));
        Check(input.DateOfBirth is null || input.DateOfBirth <= today, "Date of birth cannot be in the future.");
        Check(input.Anniversary is null || input.Anniversary <= today, "Anniversary cannot be in the future.");
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var item = id is null ? new Client { BranchId = Branch(c).Id } : await Find<Client>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(item, input.Version);
        Check(!string.IsNullOrWhiteSpace(input.Name), "Enter a client name.");
        if (id is null && !input.IsActive && !c.User.IsInRole(Roles.Owner)) throw new OperationFailure(403, "Only an Owner can create an archived client.");
        if (item.IsActive != input.IsActive && !c.User.IsInRole(Roles.Owner)) throw new OperationFailure(403, "Only an Owner can change the archive state.");
        if (!input.IsActive) await ClientEndpoints.CheckArchive(item.Id, c, db);
        if (input.AssignedEmployeeId is not null && input.AssignedEmployeeId != item.AssignedEmployeeId) Check((await Find<Employee>(db, Branch(c).Id, input.AssignedEmployeeId.Value)).IsActive, "Choose an active assigned employee.");
        item.AssignedEmployeeId = input.AssignedEmployeeId;
        item.Name = Clean(input.Name); item.Phone = Clean(input.Phone); item.NormalizedPhone = phone; item.Email = Clean(input.Email); item.Address = Clean(input.Address);
        item.Gender = input.Gender; item.Source = Clean(input.Source); item.DateOfBirth = input.DateOfBirth; item.Anniversary = input.Anniversary; item.Notes = Clean(input.Notes); item.IsActive = input.IsActive; Touch(item);
        if (id is null) db.Clients.Add(item);
        Audit(db, c, id is null ? "client.created" : "client.updated"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return id is null ? Results.Created($"/api/operations/clients/{item.Id}", ClientEndpoints.Basic(item)) : Results.Ok(ClientEndpoints.Basic(item));
    }
    private static async Task<IResult> SaveEnquiry(Guid? id, EnquiryInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Phone(input.Phone); Email(input.Email); Choice(input.Temperature, "Hot", "Warm", "Cold"); Choice(input.Status, "Pending", "Closed", "Converted");
        Check(input.FollowUpOn != default, "Choose a follow-up date.");
        var item = id is null ? new Enquiry { BranchId = Branch(c).Id } : await Find<Enquiry>(db, Branch(c).Id, id.Value);
        if (id is not null) Version(item, input.Version);
        Check(input.Status != "Converted" || item.Status == "Converted", "Use Convert to client to mark an enquiry converted.");
        Check(item.Status != "Converted" || input.Status == "Converted" && input.ClientId == item.ClientId, "A converted enquiry must keep its client link.", 409);
        if (input.AssignedEmployeeId is not null) Check((await Find<Employee>(db, item.BranchId, input.AssignedEmployeeId.Value)).IsActive, "Select an active representative.");
        if (input.ClientId is not null) await Find<Client>(db, item.BranchId, input.ClientId.Value);
        item.Name = Clean(input.Name); item.Phone = Clean(input.Phone); item.Email = Clean(input.Email); item.Subject = Clean(input.Subject); item.Temperature = input.Temperature;
        item.Status = input.Status; item.Source = Clean(input.Source); item.Response = Clean(input.Response); item.FollowUpOn = input.FollowUpOn; item.AssignedEmployeeId = input.AssignedEmployeeId; item.ClientId = input.ClientId; Touch(item);
        if (id is null) db.Enquiries.Add(item);
        Audit(db, c, id is null ? "enquiry.created" : "enquiry.updated"); await db.SaveChangesAsync();
        return id is null ? Results.Created($"/api/operations/enquiries/{item.Id}", EnquiryView(item)) : Results.Ok(EnquiryView(item));
    }
    private static async Task<IResult> ConvertEnquiry(Guid id, VersionInput input, HttpContext c, SalonDbContext db)
    {
        await using var transaction = await LockSchedule(db, Branch(c).Id);
        var item = await Find<Enquiry>(db, Branch(c).Id, id); Version(item, input.Version);
        Check(item.Status == "Pending", "Only pending enquiries can be converted.", 409);
        var phone = Phone(item.Phone);
        var client = item.ClientId is not null ? await Find<Client>(db, item.BranchId, item.ClientId.Value)
            : await db.Clients.FirstOrDefaultAsync(x => x.BranchId == item.BranchId && x.NormalizedPhone == phone);
        if (client is null)
        {
            client = new Client { BranchId = item.BranchId, Name = item.Name, Phone = item.Phone, NormalizedPhone = phone, Email = item.Email, Source = item.Source };
            db.Clients.Add(client);
        }
        Check(client.IsActive, "Reactivate the matching client before converting this enquiry.", 409);
        item.ClientId = client.Id; item.Client = client; item.Status = "Converted"; Touch(item);
        Audit(db, c, "enquiry.converted"); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return Results.Ok(new { enquiry = EnquiryView(item), client = ClientEndpoints.Basic(client) });
    }

    internal static object ServiceView(SalonService x) => new { x.Id, x.BranchId, x.Version, x.IsActive, x.Name, x.Code, x.CategoryId, categoryName = x.Category?.Name, x.DurationMinutes, x.Price, x.MembershipPrice, x.RewardPoints, x.Audience, x.HideOnWebsite, x.SourceSystem, x.SourceRecordId, x.ImportBatchId };
    private static object EmployeeView(Employee x) => new { x.Id, x.BranchId, x.Version, x.IsActive, x.Name, x.Code, x.Kind, x.Phone, x.Email, x.Department, x.Speciality, x.StartMinute, x.EndMinute, x.WorkingDays, x.JoinedOn };
    private static object EnquiryView(Enquiry x) => new { x.Id, x.BranchId, x.Version, x.Name, x.Phone, x.Email, x.Subject, x.Temperature, x.Status, x.Source, x.Response, x.FollowUpOn, x.AssignedEmployeeId, assignedEmployeeName = x.AssignedEmployee?.Name, x.ClientId };
}
