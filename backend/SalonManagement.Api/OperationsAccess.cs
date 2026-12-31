using System.Data;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;

namespace SalonManagement.Api;

internal sealed class OperationFailure(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
    public IDictionary<string, string[]>? FieldErrors { get; init; }
}

internal static class OperationsAccess
{
    public static Branch Branch(HttpContext context) => (Branch)context.Items["operation-branch"]!;

    public static async ValueTask<object?> Filter(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var context = invocation.HttpContext;
        if (context.User.IsInRole(SalonManagement.Application.Roles.ServiceProvider)
            && context.Request.Path != "/api/operations/my-schedule")
            return Results.Problem(statusCode: 403, title: "Provider accounts can access only their own schedule.");
        var db = context.RequestServices.GetRequiredService<SalonDbContext>();
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sessionId = Guid.Parse(context.User.FindFirstValue("workspace_session")!);
        var selection = await db.WorkspaceSessions.Where(x => x.Id == sessionId).Select(x => x.SelectedBranchId).SingleAsync();
        if (selection is null) return Results.Problem(statusCode: 409, title: "Select a branch first.");
        var branch = await db.UserBranches.Where(x => x.UserId == userId && x.BranchId == selection && x.Branch.IsActive)
            .Select(x => x.Branch).SingleOrDefaultAsync();
        if (branch is null) return Results.Problem(statusCode: 403, title: "Branch access is no longer available.");
        context.Items["operation-branch"] = branch;
        try { return await next(invocation); }
        catch (OperationFailure e)
        {
            return e.FieldErrors is not null ? Results.ValidationProblem(e.FieldErrors, title: e.Message)
                : Results.Problem(statusCode: e.Status, title: e.Message);
        }
        catch (DbUpdateConcurrencyException) { return Results.Problem(statusCode: 409, title: "This record changed. Reload before saving again."); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 } or SqlException { Number: 2601 or 2627 })
        { return Results.Problem(statusCode: 409, title: "A record with that code, name or phone already exists in this branch."); }
        catch (SqliteException e) when (e.SqliteErrorCode is 5 or 6)
        { return Results.Problem(statusCode: 409, title: "A branch update is in progress. Please try again."); }
        catch (SqlException e) when (e.Number == 1205)
        { return Results.Problem(statusCode: 409, title: "Another update is in progress. Please try again."); }
    }

    public static void Validate(object input)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            throw new OperationFailure(400, "Please check the submitted fields.")
            {
                FieldErrors = errors.SelectMany(error => error.MemberNames.Select(member => new { member, message = error.ErrorMessage ?? "Check this value." }))
                    .GroupBy(x => char.ToLowerInvariant(x.member[0]) + x.member[1..])
                    .ToDictionary(group => group.Key, group => group.Select(x => x.message).ToArray())
            };
    }
    public static void Check(bool valid, string message, int status = 400)
    { if (!valid) throw new OperationFailure(status, message); }
    public static string Clean(string? value) => value?.Trim() ?? "";
    public static string Phone(string? value)
    {
        var raw = Clean(value);
        var digits = new string(raw.Where(char.IsAsciiDigit).ToArray());
        Check(digits.Length is >= 7 and <= 15 && raw.All(c => char.IsAsciiDigit(c) || "+-(). ".Contains(c)), "Enter a phone number containing 7–15 digits.");
        return digits;
    }
    public static void Email(string? value) => Check(string.IsNullOrWhiteSpace(value) || new EmailAddressAttribute().IsValid(value), "Enter a valid email address.");
    public static void Choice(string? value, params string[] values) => Check(value is not null && values.Contains(value), $"Choose one of: {string.Join(", ", values)}.");
    public static void Version(BranchRecord entity, Guid? version)
    { Check(version == entity.Version, "This record changed. Reload before saving again.", 409); }
    public static void Touch(BranchRecord entity) { entity.Version = Guid.NewGuid(); entity.UpdatedAtUtc = DateTime.UtcNow; }
    public static void Audit(SalonDbContext db, HttpContext context, string action) => db.AuditEvents.Add(new AuditEvent
    { UserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!, BranchId = Branch(context).Id, Action = action });

    // The first write acquires a database lock held until commit. Every booking and provider-hours
    // mutation takes the same branch lock, including requests served by other application instances.
    public static async Task<IDbContextTransaction> LockSchedule(SalonDbContext db, Guid branchId)
    {
        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await db.Branches.Where(x => x.Id == branchId).ExecuteUpdateAsync(x => x.SetProperty(b => b.ScheduleRevision, b => b.ScheduleRevision + 1));
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
    public static async Task<T> Find<T>(SalonDbContext db, Guid branch, Guid id) where T : BranchRecord =>
        await db.Set<T>().FirstOrDefaultAsync(x => x.BranchId == branch && x.Id == id)
        ?? throw new OperationFailure(404, "Record not found in this branch.");

    public static (int Page, int Size) Paging(int? page, int? pageSize)
    {
        Check(page is null or >= 1 and <= 100000 && pageSize is null or >= 1 and <= 100, "Page must be positive and page size must be between 1 and 100.");
        return (page ?? 1, pageSize ?? 25);
    }
}
