using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;

public sealed record ClientFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content, [property: Required, MaxLength(80)] string SourceSystem = "legacy-salon",
    string? SheetName = null, string PhoneRule = "TenDigits", bool AllowBranchRemap = false, bool AllowUnmappedAssignments = false);
public sealed record ClientCommitInput(Guid RequestId, [property: Required, MinLength(1), MaxLength(5000)] List<int> SelectedRows);
public sealed record ClientQuery(string? Q = null, bool? Active = null, string? ClientId = null, string? Name = null,
    string? Phone = null, string? Email = null, string? Source = null, Guid? AssignedEmployeeId = null, Guid? ServiceId = null,
    string? Gender = null, string? Segment = null, DateOnly? AsOf = null, string? Sort = null, bool? Descending = null,
    int? Page = null, int? PageSize = null, string? SelectedIds = null, bool? IncludeSummary = null);
