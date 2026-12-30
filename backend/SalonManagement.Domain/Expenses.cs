namespace SalonManagement.Domain;

public sealed class Expense : BranchRecord
{
    public Guid RequestId { get; set; }
    public string CreatePayload { get; set; } = "";
    public DateOnly SpentOn { get; set; }
    public string Type { get; set; } = "";
    public long AmountMinor { get; set; }
    public string PaymentMode { get; set; } = "Cash";
    public string Recipient { get; set; } = "";
    public string PaidBy { get; set; } = "";
    public string Description { get; set; } = "";
    public string CurrencyCode { get; set; } = "INR";
    public string RecordedByUserId { get; set; } = "";
    public string SourceSystem { get; set; } = "salon-workspace";
    public string SourceRecordId { get; set; } = "";
    public string SourceFileName { get; set; } = "";
    public string SourceMetadataJson { get; set; } = "{}";
    public int? SourceRow { get; set; }
    public DateTime? SourceCreatedAtUtc { get; set; }
    public string MatchFingerprint { get; set; } = "";
    public string ContentFingerprint { get; set; } = "";
    public Guid? ImportBatchId { get; set; }
    public ExpenseImportBatch? ImportBatch { get; set; }
}

public sealed class ExpenseImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string FileFingerprint { get; set; } = "";
    public string SourceSystem { get; set; } = "";
    public string PreviewedByUserId { get; set; } = "";
    public string RowsJson { get; set; } = "";
    public string WarningsJson { get; set; } = "";
    public DateTime? CommittedAtUtc { get; set; }
    public Guid? CommitRequestId { get; set; }
    public string SelectedRowsJson { get; set; } = "";
    public int ImportedCount { get; set; }
}
