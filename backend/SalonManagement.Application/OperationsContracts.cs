using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record CategoryInput([property: Required, MaxLength(100)] string Name, bool IsActive = true, Guid? Version = null);
public sealed record ServiceInput(
    [property: Required, MaxLength(120)] string Name,
    [property: Required, MaxLength(30), RegularExpression(@"[A-Za-z0-9_-]+", ErrorMessage = "Code may contain letters, numbers, underscores and hyphens.")] string Code,
    Guid CategoryId, [property: Range(0, 480)] int DurationMinutes,
    [property: Range(typeof(decimal), "0", "1000000")] decimal Price,
    [property: Range(typeof(decimal), "0", "1000000")] decimal MembershipPrice,
    [property: Range(0, 1000000)] int RewardPoints = 0,
    string Audience = "Everyone", bool HideOnWebsite = false, bool IsActive = true, Guid? Version = null);
public sealed record EmployeeInput(
    [property: Required, MaxLength(120)] string Name,
    [property: Required, MaxLength(30), RegularExpression(@"[A-Za-z0-9_-]+")] string Code,
    string Kind, [property: Required, MaxLength(30)] string Phone,
    [property: MaxLength(256)] string Email = "", [property: MaxLength(80)] string Department = "",
    [property: MaxLength(120)] string Speciality = "",
    int StartMinute = 540, int EndMinute = 1080, string WorkingDays = "1,2,3,4,5,6",
    DateOnly? JoinedOn = null, bool IsActive = true, Guid? Version = null, ProviderProfileInput? Profile = null);
public sealed record ClientInput(
    [property: Required, MaxLength(120)] string Name,
    [property: Required, MaxLength(30)] string Phone,
    [property: MaxLength(256)] string Email = "", [property: MaxLength(500)] string Address = "",
    string Gender = "Unspecified", [property: Required, MaxLength(60)] string Source = "Walk-in",
    DateOnly? DateOfBirth = null, DateOnly? Anniversary = null,
    [property: MaxLength(2000)] string Notes = "", bool IsActive = true, Guid? Version = null, Guid? AssignedEmployeeId = null);
public sealed record EnquiryInput(
    [property: Required, MaxLength(120)] string Name, [property: Required, MaxLength(30)] string Phone,
    [property: Required, MaxLength(300)] string Subject, DateOnly FollowUpOn,
    [property: MaxLength(256)] string Email = "", string Temperature = "Warm", string Status = "Pending",
    [property: Required, MaxLength(60)] string Source = "Phone", [property: MaxLength(2000)] string Response = "",
    Guid? AssignedEmployeeId = null, Guid? ClientId = null, Guid? Version = null);
public sealed record AppointmentItemInput(Guid ServiceId, Guid ProviderId, DateTimeOffset StartsAt);
public sealed record AppointmentInput(Guid ClientId, Guid RequestId,
    [property: Required, MinLength(1), MaxLength(20)] List<AppointmentItemInput> Items,
    [property: Required, MaxLength(60)] string Source = "Phone", [property: MaxLength(2000)] string Notes = "", Guid? Version = null);
public sealed record StatusInput(string Status, Guid Version);
public sealed record VersionInput(Guid Version);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
