namespace SalonManagement.Domain;

public sealed class ServicePackage : BranchRecord
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public int DurationDays { get; set; }
    public DateOnly ValidUntil { get; set; }
    public decimal Price { get; set; }
    public List<PackageItem> Items { get; set; } = [];
}

public sealed class PackageItem : BranchRecord
{
    public Guid PackageId { get; set; }
    public ServicePackage Package { get; set; } = null!;
    public Guid ServiceId { get; set; }
    public SalonService Service { get; set; } = null!;
    public int Position { get; set; }
    public string ServiceName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public Guid CategoryId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
