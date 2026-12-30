using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record ServiceFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-salon",
    [property: MaxLength(31)] string SheetName = "", bool AllowBranchRemap = false);
public sealed record ServiceCommitInput(Guid RequestId, [property: Required, MaxLength(5000)] List<int> SelectedRows);
