using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record ExpenseInput(DateOnly SpentOn,
    [property: Required, MaxLength(120)] string Type,
    [property: Range(typeof(decimal), "0.01", "1000000000")] decimal Amount,
    [property: Required, MaxLength(40)] string PaymentMode,
    [property: Required, MaxLength(120)] string Recipient,
    [property: MaxLength(2000)] string Description, Guid RequestId, Guid? Version = null);
public sealed record ExpenseFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(2000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-salon", string DateFormat = "DayFirst", bool AllowBranchRemap = false);
public sealed record ExpenseCommitInput(Guid RequestId, [property: Required, MaxLength(5000)] List<int> SelectedRows);
