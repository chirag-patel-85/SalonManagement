using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;

public sealed record StockFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-stock", string? SheetName = null, bool AllowBranchRemap = false);
public sealed record StockCommitInput(Guid RequestId, [property: Required, MinLength(1), MaxLength(5000)] List<int> SelectedRows);
