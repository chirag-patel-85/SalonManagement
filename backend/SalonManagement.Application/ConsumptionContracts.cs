using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;

public sealed record ConsumptionLineInput(Guid ProductId, Guid ProductVersion,
    [property: Range(typeof(decimal), "0.000000000001", "1000000000")] decimal Quantity,
    string QuantityKind = "Packs", Guid? ProviderId = null, Guid? ProviderVersion = null,
    [property: MaxLength(2000)] string Remarks = "");
public sealed record ConsumptionInput(Guid RequestId, DateTimeOffset ConsumedAt,
    [property: Required, MinLength(1), MaxLength(100)] List<ConsumptionLineInput> Lines);
public sealed record ConsumptionEditInput(Guid Version, DateTimeOffset ConsumedAt, ConsumptionLineInput Line,
    [property: Required, MaxLength(500)] string Reason);
public sealed record ConsumptionVoidInput(Guid Version, [property: Required, MaxLength(500)] string Reason);
public sealed record ConsumptionFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-consumption", string? SheetName = null,
    string DefaultQuantityKind = "Packs", bool AllowBranchRemap = false);
