namespace SalonManagement.Domain;

public sealed class Branch
{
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
