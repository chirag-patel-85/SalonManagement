namespace SalonManagement.Domain;

public sealed class StockProduct : BranchRecord
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public decimal PackSize { get; set; }
    public string Unit { get; set; } = "";
    public long SalePriceMinor { get; set; }
    public long? MrpMinor { get; set; }
    public string Barcode { get; set; } = "";
    public string? NormalizedBarcode { get; set; }
    public int RewardPoints { get; set; }
    public string SourceSystem { get; set; } = "salon-workspace";
    public string? SourceRecordId { get; set; }
    public string SourceMetadataJson { get; set; } = "{}";
}

public sealed class StockLot : BranchRecord
{
    public Guid ProductId { get; set; }
    public StockProduct Product { get; set; } = null!;
    public string LotNumber { get; set; } = "";
    public DateOnly? ExpiresOn { get; set; }
    public decimal OpeningQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public long? PurchasePriceMinor { get; set; }
    public long? SalePriceMinor { get; set; }
    public Guid? PurchaseLineId { get; set; }
    public StockPurchaseLine? PurchaseLine { get; set; }
    public string SourceSystem { get; set; } = "";
    public string SourceId { get; set; } = "";
    public string ImportFingerprint { get; set; } = "";
    public string SourceMetadataJson { get; set; } = "{}";
}

public sealed class StockMovement : BranchRecord
{
    public Guid? ConsumptionId { get; set; }
    public ProductConsumption? Consumption { get; set; }
    public int ConsumptionRevision { get; set; }
    public Guid LotId { get; set; }
    public StockLot Lot { get; set; } = null!;
    public decimal DeltaQuantity { get; set; }
    public string Kind { get; set; } = "Opening balance";
    public string Reference { get; set; } = "";
    public string Party { get; set; } = "";
    public Guid? PurchaseId { get; set; }
    public StockPurchase? Purchase { get; set; }
    public Guid? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
}

public sealed class StockImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "[]";
    public DateTime? CommittedAtUtc { get; set; }
    public string SelectionJson { get; set; } = "";
    public Guid? RequestId { get; set; }
    public int ImportedCount { get; set; }
}

public sealed class ProductImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "[]";
    public DateTime? CommittedAtUtc { get; set; }
    public string SelectionJson { get; set; } = "";
    public Guid? RequestId { get; set; }
    public int SavedCount { get; set; }
}
