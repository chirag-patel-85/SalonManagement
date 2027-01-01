namespace SalonManagement.Domain;

public sealed class ProductVendor : BranchRecord
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string NormalizedPhone { get; set; } = "";
    public string GstNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string CompanyDetails { get; set; } = "";
    public string SourceSystem { get; set; } = "salon-workspace";
    public string? SourceRecordId { get; set; }
    public string SourceMetadataJson { get; set; } = "{}";
}
public sealed class StockPurchase : BranchRecord
{
    public Guid RequestId { get; set; }
    public string CreatePayload { get; set; } = "";
    public Guid VendorId { get; set; }
    public ProductVendor Vendor { get; set; } = null!;
    public string VendorName { get; set; } = "";
    public string VendorPhone { get; set; } = "";
    public string VendorGstNumber { get; set; } = "";
    public string InvoiceNumber { get; set; } = "";
    public string NormalizedInvoiceNumber { get; set; } = "";
    public DateOnly PurchasedOn { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string DiscountKind { get; set; } = "Percent";
    public decimal DiscountValue { get; set; }
    public decimal TaxPercent { get; set; }
    public long SubtotalMinor { get; set; }
    public long DiscountMinor { get; set; }
    public long TaxMinor { get; set; }
    public long ShippingMinor { get; set; }
    public long TotalMinor { get; set; }
    public long PaidMinor { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string PaymentReference { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool UpdatedProductPrices { get; set; }
    public List<StockPurchaseLine> Lines { get; set; } = [];
}
public sealed class StockPurchaseLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BranchId { get; set; }
    public Guid PurchaseId { get; set; }
    public StockPurchase Purchase { get; set; } = null!;
    public Guid ProductId { get; set; }
    public StockProduct Product { get; set; } = null!;
    public int Position { get; set; }
    public string ProductName { get; set; } = "";
    public decimal Volume { get; set; }
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public long? MrpMinor { get; set; }
    public long UnitPriceMinor { get; set; }
    public long SalePriceMinor { get; set; }
    public long TotalMinor { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public string LotNumber { get; set; } = "";
}

public sealed class VendorImportBatch : BranchRecord
{
    public string FileName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string RowsJson { get; set; } = "[]";
    public DateTime? CommittedAtUtc { get; set; }
    public string SelectionJson { get; set; } = "";
    public Guid? RequestId { get; set; }
    public int SavedCount { get; set; }
}
