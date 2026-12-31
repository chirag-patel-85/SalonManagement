using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;

public sealed record CouponInput([property: Required, MaxLength(40), RegularExpression("[A-Za-z0-9_-]+")] string Code,
    [property: Range(typeof(decimal), "0", "1000000")] decimal Discount, string DiscountType,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal MinimumBillAmount,
    [property: Range(typeof(decimal), "0", "1000000")] decimal MaximumDiscountAmount,
    [property: Range(1, 10000)] int CouponsPerUser, DateOnly ValidUntil,
    [property: Range(0, 1000000)] int RewardPoints, Guid? Version = null);
public sealed record MembershipInput([property: Required, MaxLength(120)] string Name,
    [property: Range(typeof(decimal), "0", "1000000")] decimal Price, [property: Range(1, 3650)] int DurationDays,
    [property: Range(0, 1000000)] int RewardPointsOnPurchase,
    decimal ServiceDiscount, string ServiceDiscountType, decimal ProductDiscount, string ProductDiscountType,
    decimal PackageDiscount, string PackageDiscountType,
    [property: Range(typeof(decimal), "1", "10")] decimal RewardPointsBoost,
    [property: Range(0, 1000000)] int MinimumRewardPoints, string Condition,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal MinimumBilledAmount, Guid? Version = null);
public sealed record ReminderInput(Guid ServiceId, [property: Range(1, 3650)] int IntervalDays,
    [property: Required, MaxLength(2000)] string Message, Guid? Version = null);
public sealed record SalaryInput(Guid EmployeeId, DateOnly PaidOn, string SalaryType,
    [property: Range(typeof(decimal), "0.01", "1000000000")] decimal Amount,
    [property: MaxLength(2000)] string Comments, Guid RequestId);
public sealed record ReminderSettingsInput(bool RemindersEnabled, bool Birthday, bool Anniversary, bool Appointments, bool PendingPayments, bool PackageExpiry, Guid Version);
public sealed record RewardSettingsInput([property: Range(1, 1000000)] int RedeemPoints,
    [property: Range(typeof(decimal), "0.0001", "1000000")] decimal RedeemPrice,
    [property: Range(0, 1000000)] int MaximumRedeemPoints, Guid Version);
public sealed record HolidayInput(DateOnly Date, [property: Required, MaxLength(200)] string Description);
public sealed record HolidaysInput([property: Required, MaxLength(1000)] List<HolidayInput> Holidays, Guid Version);
public sealed record BranchProfileInput([property: Required, MaxLength(120)] string Name, [property: Required, MaxLength(120)] string SalonName,
    [property: MaxLength(500)] string Address, [property: MaxLength(30)] string Phone, [property: MaxLength(256)] string Email,
    [property: MaxLength(300)] string Website, [property: MaxLength(30)] string GstNumber, int StartMinute, int EndMinute, Guid Version);
public sealed record ProviderProfileInput([property: Range(typeof(decimal), "0", "100")] decimal ServiceCommission,
    [property: Range(typeof(decimal), "0", "100")] decimal ProductCommission,
    [property: Range(typeof(decimal), "0", "10000000")] decimal MonthlySalary, DateOnly? DateOfBirth,
    [property: MaxLength(100)] string ProviderType, [property: MaxLength(30)] string EmergencyPhone,
    [property: MaxLength(120)] string EmergencyPerson, [property: MaxLength(500)] string Address,
    string Gender, [property: MaxLength(40)] string AttendanceId);
public sealed record CommissionInput(Guid ServiceId, [property: Range(typeof(decimal), "0", "100")] decimal Percent, Guid Version);
public sealed record LocalFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(80)] string ContentType, [property: Required, MaxLength(7000000)] string Content, Guid Version);
public sealed record ProviderAccountInput([property: Required, MaxLength(256), EmailAddress] string Email,
    [property: Required, MaxLength(100)] string Username,
    [property: Required, MinLength(12), MaxLength(128)] string Password, [property: Required] string ConfirmPassword, Guid Version);
