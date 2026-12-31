namespace SalonManagement.Domain;

public sealed class Invoice : BranchRecord
{
    public Guid RequestId { get; set; }
    public string CreatePayload { get; set; } = "";
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    public Guid? AppointmentVersion { get; set; }
    public string Number { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public string ClientAddress { get; set; } = "";
    public string BranchName { get; set; } = "";
    public string BranchAddress { get; set; } = "";
    public string CurrencyCode { get; set; } = "INR";
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
    public string DiscountKind { get; set; } = "None";
    public decimal DiscountValue { get; set; }
    public decimal TaxPercent { get; set; }
    public long SubtotalMinor { get; set; }
    public long DiscountMinor { get; set; }
    public long TaxMinor { get; set; }
    public long TotalMinor { get; set; }
    public DateOnly? DueOn { get; set; }
    public DateTime? IssuedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string VoidReason { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<InvoiceLine> Lines { get; set; } = [];
    public List<PaymentAllocation> Allocations { get; set; } = [];
}

public sealed class InvoiceLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public int Position { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProductId { get; set; }
    public StockProduct? Product { get; set; }
    public SalonService? Service { get; set; }
    public string Description { get; set; } = "";
    public string ProviderName { get; set; } = "";
    public int Quantity { get; set; }
    public long UnitPriceMinor { get; set; }
    public long TotalMinor { get; set; }
}

public sealed class PaymentReceipt : BranchRecord
{
    public Guid RequestId { get; set; }
    public string CreatePayload { get; set; } = "";
    public string Number { get; set; } = "";
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public string BranchName { get; set; } = "";
    public string CurrencyCode { get; set; } = "INR";
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
    public long AmountMinor { get; set; }
    public string Method { get; set; } = "Cash";
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime? ReversedAtUtc { get; set; }
    public string ReversalReason { get; set; } = "";
    public List<PaymentAllocation> Allocations { get; set; } = [];
}

public sealed class PaymentAllocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BranchId { get; set; }
    public Guid RequestId { get; set; }
    public string CreatePayload { get; set; } = "";
    public Guid PaymentReceiptId { get; set; }
    public PaymentReceipt PaymentReceipt { get; set; } = null!;
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public long AmountMinor { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReversedAtUtc { get; set; }
    public string ReversalReason { get; set; } = "";
}
