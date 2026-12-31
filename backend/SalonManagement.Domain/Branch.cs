namespace SalonManagement.Domain;

public sealed class Branch
{
    public Guid ProfileVersion { get; set; } = Guid.NewGuid();
    public string SalonName { get; set; } = "Salon Workspace";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Website { get; set; } = "";
    public string GstNumber { get; set; } = "";
    public int StartMinute { get; set; } = 480;
    public int EndMinute { get; set; } = 1200;
    public byte[]? Logo { get; set; }
    public string LogoContentType { get; set; } = "";
    public Guid Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Address { get; set; }
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
    public string CurrencyCode { get; set; } = "INR";
    public bool IsActive { get; set; } = true;
    public long ScheduleRevision { get; set; }
    public long InvoiceSequence { get; set; }
    public long ReceiptSequence { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
