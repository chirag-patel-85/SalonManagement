using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal static partial class ClientEndpoints
{
    private static void MapFiles(RouteGroupBuilder routes)
    {
        routes.MapGet("/clients/export", Export).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapGet("/clients/import-template", () => Results.File(SpreadsheetTables.Write(ClientFiles.TemplateHeaders, [], "Clients"), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ClientImportTemplate.xlsx")).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/clients/imports/preview", Preview).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapPost("/clients/imports/{id:guid}/commit", Commit).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }
    private static async Task<IResult> Export(string? format, [AsParameters] ClientQuery query, HttpContext c, SalonDbContext db)
    {
        format ??= "xlsx"; Choice(format, "xlsx", "csv", "json"); var all = await Read(c, db, query.AsOf); List<ClientDisplay> rows;
        if (!string.IsNullOrWhiteSpace(query.SelectedIds))
        {
            var values = query.SelectedIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); Check(values.Length is > 0 and <= 500 && values.All(x => Guid.TryParse(x, out _)), "Choose at most 500 valid client IDs."); var ids = values.Select(Guid.Parse).ToHashSet(); rows = all.Where(x => ids.Contains(x.Client.Id)).ToList(); Check(rows.Count == ids.Count, "A selected client does not belong to the selected branch.", 404);
        }
        else rows = await FilterRows(all, query, c, db);
        Check(rows.Count <= 5000, "Export at most 5,000 matching clients at once. Narrow the filters; no rows were truncated."); var branch = Branch(c); var records = Sort(rows, query).Select(x => ClientFiles.Export(x, branch.Code, branch.CurrencyCode)).ToList(); byte[] bytes;
        if (format == "json") bytes = JsonSerializer.SerializeToUtf8Bytes(new { schema = ClientFiles.Schema, branch = branch.Code, currency = branch.CurrencyCode, records });
        else if (format == "csv") bytes = Encoding.UTF8.GetBytes(ClientFiles.Csv(records));
        else bytes = SpreadsheetTables.Write(ClientFiles.Headers, records.Select(x => ClientFiles.Headers.Select(h => x[h]).ToArray()), "Clients");
        Check(bytes.Length <= 5000000, "This export exceeds 5 MB. Export smaller batches; no rows were truncated."); Audit(db, c, "clients.exported"); await db.SaveChangesAsync();
        return Results.File(bytes, format == "json" ? "application/json" : format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Clients_{branch.Code}.{format}");
    }
    private static string Status(ClientImportRow row, List<Client> clients, HashSet<Guid> employees)
    {
        if (row.Errors.Count > 0) return "Invalid";
        if (row.Profile.AssignedEmployeeId is { } employee && !employees.Contains(employee)) return "Conflict";
        var original = clients.FirstOrDefault(x => string.Equals(x.SourceSystem, row.SourceSystem, StringComparison.OrdinalIgnoreCase) && (x.SourceRecordId ?? x.Id.ToString()) == row.SourceId);
        if (original is not null) return ClientFiles.Fingerprint(ClientFiles.FromClient(original)) == ClientFiles.Fingerprint(row) ? "AlreadyImported" : "Conflict";
        var phone = Phone(row.Profile.Phone);
        if (clients.Any(x => x.NormalizedPhone == phone || string.Equals(x.ClientCode, row.ClientCode, StringComparison.OrdinalIgnoreCase) || string.Equals(x.InviteCode, row.InviteCode, StringComparison.OrdinalIgnoreCase))) return "Conflict";
        return clients.Any(x => x.Name.Equals(row.Profile.Name, StringComparison.OrdinalIgnoreCase)) ? "PossibleDuplicate" : "Ready";
    }
    private static async Task<IResult> Preview(ClientFileInput input, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c); var (rows, warnings) = ClientFiles.Parse(input, branch.Code, branch.CurrencyCode, Today(c));
        var employees = (await db.Employees.Where(x => x.BranchId == branch.Id && x.IsActive).Select(x => x.Id).ToListAsync()).ToHashSet();
        var phones = new HashSet<string>(); var ids = new HashSet<string>(); var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var invites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (!ids.Add(row.SourceSystem.ToUpperInvariant() + "|" + row.SourceId) || !codes.Add(row.ClientCode) || !invites.Add(row.InviteCode)) row.Errors.Add("Duplicate source/client/invite ID within this file.");
            try { if (!phones.Add(Phone(row.Profile.Phone))) row.Errors.Add("Duplicate contact number within this file."); } catch (OperationFailure) { }
            if (row.Profile.AssignedEmployeeId is { } id && !employees.Contains(id))
            {
                if (input.AllowUnmappedAssignments && row.Errors.Count == 0)
                {
                    var metadata = JsonNode.Parse(row.Metadata)!.AsObject(); metadata["unmappedAssignedEmployeeId"] = id.ToString();
                    rows[i] = row = row with { Profile = row.Profile with { AssignedEmployeeId = null }, Metadata = metadata.ToJsonString() }; row.Warnings.Add("Unmapped/inactive employee retained in metadata; client will import unassigned.");
                }
                else row.Warnings.Add("Assigned employee is not active in this branch. Map it first, or explicitly import unassigned.");
            }
        }
        var clients = await db.Clients.AsNoTracking().Where(x => x.BranchId == branch.Id).ToListAsync(); var batch = new ClientImportBatch { BranchId = branch.Id, FileName = Path.GetFileName(input.FileName), UserId = c.User.FindFirstValue(ClaimTypes.NameIdentifier)!, RowsJson = JsonSerializer.Serialize(rows) };
        db.ClientImportBatches.Add(batch); Audit(db, c, "clients.import-previewed"); await db.SaveChangesAsync();
        return Results.Ok(new { previewId = batch.Id, total = rows.Count, warnings, rows = rows.Select(row => new { row.Row, row.Profile.Name, row.Profile.Phone, row.Profile.Gender, row.Profile.Source, row.SourceId, row.InviteCode, row.FirstVisit, row.LastVisit, row.LastBillAmount, row.Points, row.Errors, row.Warnings, status = Status(row, clients, employees) }) });
    }
    private static async Task<IResult> Commit(Guid id, ClientCommitInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(input.RequestId != Guid.Empty && input.SelectedRows.Distinct().Count() == input.SelectedRows.Count, "Choose distinct valid rows and a unique request ID.");
        var branch = Branch(c).Id; await using var tx = await LockSchedule(db, branch); var batch = await Find<ClientImportBatch>(db, branch, id); Check(batch.UserId == c.User.FindFirstValue(ClaimTypes.NameIdentifier), "Only the previewing user can commit this import.", 403);
        var selection = JsonSerializer.Serialize(input.SelectedRows.Order().ToArray());
        if (batch.CommittedAtUtc is not null) { Check(batch.SelectionJson == selection, "This preview was committed with a different selection.", 409); return Results.Ok(new { imported = batch.ImportedCount, alreadyCommitted = true }); }
        Check(batch.CreatedAtUtc > DateTime.UtcNow.AddHours(-24), "Preview expired. Preview the file again.", 409);
        Check(!await db.ClientImportBatches.AnyAsync(x => x.BranchId == branch && x.Id != id && x.CommitRequestId == input.RequestId), "This request ID belongs to a different import.", 409);
        var rows = JsonSerializer.Deserialize<List<ClientImportRow>>(batch.RowsJson)!.Where(x => input.SelectedRows.Contains(x.Row)).ToList(); Check(rows.Count == input.SelectedRows.Count, "Selection does not match this preview.");
        var clients = await db.Clients.Where(x => x.BranchId == branch).ToListAsync(); var employees = (await db.Employees.Where(x => x.BranchId == branch && x.IsActive).Select(x => x.Id).ToListAsync()).ToHashSet(); var imported = 0; var skipped = 0;
        foreach (var row in rows)
        {
            var status = Status(row, clients, employees); Check(status is not "Invalid" and not "Conflict", $"Row {row.Row} conflicts with existing client data or is invalid. Nothing was imported.", 409); if (status == "AlreadyImported") { skipped++; continue; }
            var p = row.Profile; var client = new Client { BranchId = branch, ClientCode = row.ClientCode, InviteCode = row.InviteCode, Name = p.Name, Phone = p.Phone, NormalizedPhone = Phone(p.Phone), Email = p.Email, Address = p.Address, Gender = p.Gender, Source = p.Source, DateOfBirth = p.DateOfBirth, Anniversary = p.Anniversary, Notes = p.Notes, IsActive = p.IsActive, AssignedEmployeeId = p.AssignedEmployeeId,
                SourceSystem = row.SourceSystem, SourceRecordId = row.SourceId, SourceMetadataJson = row.Metadata, ImportBatchId = batch.Id, ImportedFirstVisit = row.FirstVisit, ImportedLastVisit = row.LastVisit, ImportedLastServices = row.LastServices, ImportedLastProviders = row.LastProviders, ImportedLastBillAmount = row.LastBillAmount, ImportedPoints = row.Points };
            clients.Add(client); db.Clients.Add(client); imported++;
        }
        batch.ImportedCount = imported; batch.SelectionJson = selection; batch.CommitRequestId = input.RequestId; batch.CommittedAtUtc = DateTime.UtcNow; Touch(batch); Audit(db, c, "clients.import-committed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(new { imported, skipped, alreadyCommitted = false });
    }
}
