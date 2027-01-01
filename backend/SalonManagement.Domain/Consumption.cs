namespace SalonManagement.Domain;

public sealed class ProductConsumption : BranchRecord
{
    public Guid ProductId { get; set; }
    public StockProduct Product { get; set; } = null!;
    public Guid? ProviderId { get; set; }
    public Employee? Provider { get; set; }
    public string ProductName { get; set; } = "";
    public string ProviderName { get; set; } = "";
    public string ProviderCode { get; set; } = "";
    public decimal PackSize { get; set; }
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public string QuantityKind { get; set; } = "Packs";
    public decimal PackQuantity { get; set; }
    public DateTime ConsumedAtUtc { get; set; }
    public string Remarks { get; set; } = "";
    public string AssignedBy { get; set; } = "";
    public string RecordedByUserId { get; set; } = "";
    public int Revision { get; set; } = 1;
    public string ChangeReason { get; set; } = "";
    public string SourceSystem { get; set; } = "salon-workspace";
    public string? SourceRecordId { get; set; }
    public string SourceMetadataJson { get; set; } = "{}";
    public string ImportFingerprint { get; set; } = "";
}
public sealed class ConsumptionSubmission : BranchRecord
{
    public Guid RequestId { get; set; }
    public string PayloadJson { get; set; } = "";
    public string RecordIdsJson { get; set; } = "[]";
}
public sealed class ConsumptionChange : BranchRecord
{
    public Guid ConsumptionId { get; set; }
    public ProductConsumption Consumption { get; set; } = null!;
    public int Revision { get; set; }
    public string SnapshotJson { get; set; } = "";
    public string Reason { get; set; } = "";
    public string UserId { get; set; } = "";
}
public sealed class ConsumptionImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "";
    public Guid? RequestId { get; set; }
    public string SelectionJson { get; set; } = "";
    public DateTime? CommittedAtUtc { get; set; }
    public int ImportedCount { get; set; }
}
