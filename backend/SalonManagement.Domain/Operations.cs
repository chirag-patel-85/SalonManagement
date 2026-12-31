namespace SalonManagement.Domain;

public abstract class BranchRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BranchId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ServiceCategory : BranchRecord
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public string SourceMetadataJson { get; set; } = "{}";
    public Guid? ImportBatchId { get; set; }
    public ServiceImportBatch? ImportBatch { get; set; }
}

public sealed class SalonService : BranchRecord
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid CategoryId { get; set; }
    public ServiceCategory Category { get; set; } = null!;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public decimal MembershipPrice { get; set; }
    public int RewardPoints { get; set; }
    public string Audience { get; set; } = "Everyone";
    public bool HideOnWebsite { get; set; }
    public string SourceSystem { get; set; } = "salon-workspace";
    public string? SourceRecordId { get; set; }
    public string SourceMetadataJson { get; set; } = "{}";
    public Guid? ImportBatchId { get; set; }
    public ServiceImportBatch? ImportBatch { get; set; }
}

public sealed class ServiceImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "";
    public DateTime? CommittedAtUtc { get; set; }
    public Guid? CommitRequestId { get; set; }
    public string SelectionJson { get; set; } = "";
    public int ImportedCount { get; set; }
    public int CategoriesCreated { get; set; }
}

public sealed class Employee : BranchRecord
{
    public decimal ServiceCommission { get; set; }
    public decimal ProductCommission { get; set; }
    public decimal MonthlySalary { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string ProviderType { get; set; } = "";
    public string EmergencyPhone { get; set; } = "";
    public string EmergencyPerson { get; set; } = "";
    public string Address { get; set; } = "";
    public string Gender { get; set; } = "Unspecified";
    public string AttendanceId { get; set; } = "";
    public string? AccountUserId { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string Kind { get; set; } = "Provider";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Department { get; set; } = "";
    public string Speciality { get; set; } = "";
    public int StartMinute { get; set; } = 540;
    public int EndMinute { get; set; } = 1080;
    public string WorkingDays { get; set; } = "1,2,3,4,5,6";
    public DateOnly? JoinedOn { get; set; }
}

public sealed class Client : BranchRecord
{
    public string ClientCode { get; set; } = $"CL-{Guid.NewGuid():N}";
    public string InviteCode { get; set; } = $"IN-{Guid.NewGuid():N}";
    public Guid? AssignedEmployeeId { get; set; }
    public Employee? AssignedEmployee { get; set; }
    public string SourceSystem { get; set; } = "salon-workspace";
    public string? SourceRecordId { get; set; }
    public string SourceMetadataJson { get; set; } = "{}";
    public Guid? ImportBatchId { get; set; }
    public ClientImportBatch? ImportBatch { get; set; }
    public DateOnly? ImportedFirstVisit { get; set; }
    public DateOnly? ImportedLastVisit { get; set; }
    public string ImportedLastServices { get; set; } = "";
    public string ImportedLastProviders { get; set; } = "";
    public decimal? ImportedLastBillAmount { get; set; }
    public int ImportedPoints { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string NormalizedPhone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string Gender { get; set; } = "Unspecified";
    public string Source { get; set; } = "Walk-in";
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly? Anniversary { get; set; }
    public string Notes { get; set; } = "";
}

public sealed class ClientImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "";
    public DateTime? CommittedAtUtc { get; set; }
    public Guid? CommitRequestId { get; set; }
    public string SelectionJson { get; set; } = "";
    public int ImportedCount { get; set; }
}

public sealed class Enquiry : BranchRecord
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Temperature { get; set; } = "Warm";
    public string Status { get; set; } = "Pending";
    public string Source { get; set; } = "Phone";
    public string Response { get; set; } = "";
    public DateOnly FollowUpOn { get; set; }
    public Guid? AssignedEmployeeId { get; set; }
    public Employee? AssignedEmployee { get; set; }
    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }
}

public sealed class Appointment : BranchRecord
{
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public Guid RequestId { get; set; }
    public string Status { get; set; } = "Pending";
    public string Source { get; set; } = "Phone";
    public string Notes { get; set; } = "";
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public decimal Total { get; set; }
    public List<AppointmentItem> Items { get; set; } = [];
}

public sealed class AppointmentItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BranchId { get; set; }
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public Guid ServiceId { get; set; }
    public SalonService Service { get; set; } = null!;
    public Guid ProviderId { get; set; }
    public Employee Provider { get; set; } = null!;
    public string ServiceName { get; set; } = "";
    public string ProviderName { get; set; } = "";
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
}
