namespace SalonManagement.Domain;

public sealed class Coupon : BranchRecord
{
    public string Code { get; set; } = "";
    public decimal Discount { get; set; }
    public string DiscountType { get; set; } = "Percent";
    public decimal MinimumBillAmount { get; set; }
    public decimal MaximumDiscountAmount { get; set; }
    public int CouponsPerUser { get; set; } = 1;
    public DateOnly ValidUntil { get; set; }
    public int RewardPoints { get; set; }
}
public sealed class Membership : BranchRecord
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public decimal Price { get; set; }
    public int DurationDays { get; set; }
    public int RewardPointsOnPurchase { get; set; }
    public decimal ServiceDiscount { get; set; }
    public string ServiceDiscountType { get; set; } = "Percent";
    public decimal ProductDiscount { get; set; }
    public string ProductDiscountType { get; set; } = "Percent";
    public decimal PackageDiscount { get; set; }
    public string PackageDiscountType { get; set; } = "Percent";
    public decimal RewardPointsBoost { get; set; } = 1;
    public int MinimumRewardPoints { get; set; }
    public string Condition { get; set; } = "AND";
    public decimal MinimumBilledAmount { get; set; }
}
public sealed class ServiceReminder : BranchRecord
{
    public Guid ServiceId { get; set; }
    public SalonService Service { get; set; } = null!;
    public int IntervalDays { get; set; }
    public string Message { get; set; } = "";
}
public sealed class SalaryEntry : BranchRecord
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public string EmployeeName { get; set; } = "";
    public string EmployeeKind { get; set; } = "";
    public DateOnly PaidOn { get; set; }
    public string SalaryType { get; set; } = "Salary";
    public decimal Amount { get; set; }
    public string Comments { get; set; } = "";
    public Guid RequestId { get; set; }
}
public sealed class BranchSettings : BranchRecord
{
    public bool RemindersEnabled { get; set; }
    public bool Birthday { get; set; }
    public bool Anniversary { get; set; }
    public bool Appointments { get; set; }
    public bool PendingPayments { get; set; }
    public bool PackageExpiry { get; set; }
    public int RedeemPoints { get; set; } = 10;
    public decimal RedeemPrice { get; set; } = 1;
    public int MaximumRedeemPoints { get; set; } = 3000;
}
public sealed class BranchHoliday : BranchRecord
{
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
}
public sealed class ProviderCommission : BranchRecord
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Guid ServiceId { get; set; }
    public SalonService Service { get; set; } = null!;
    public decimal Percent { get; set; }
}
public sealed class ProviderDocument : BranchRecord
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public string Kind { get; set; } = "Photo";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = [];
}
