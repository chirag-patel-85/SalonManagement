using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record PackageItemInput(Guid ServiceId, [property: Range(1, 1000)] int Quantity, [property: Range(typeof(decimal), "0", "1000000")] decimal UnitPrice);
public sealed record PackageInput(
    [property: Required, StringLength(120, MinimumLength = 1)] string Name,
    [property: Range(1, 3650)] int DurationDays,
    DateOnly ValidUntil,
    [property: Range(typeof(decimal), "0", "1000000")] decimal Price,
    [property: Required, MinLength(1), MaxLength(100)] List<PackageItemInput> Items,
    Guid? Version = null);
