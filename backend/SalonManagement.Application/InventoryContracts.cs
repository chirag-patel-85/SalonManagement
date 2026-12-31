using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;

public sealed record StockFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-stock", string? SheetName = null, bool AllowBranchRemap = false);
public sealed record StockCommitInput(Guid RequestId, [property: Required, MinLength(1), MaxLength(5000)] List<int> SelectedRows);

public sealed record ProductInput([property: Required, MaxLength(300)] string Name,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal? Mrp,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal Volume,
    [property: Required, MaxLength(20)] string Unit,
    [property: MaxLength(100)] string Barcode = "", [property: Range(0, 1000000000)] int RewardPoints = 0,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal? SalePrice = null, bool IsActive = true, Guid? Version = null);
public sealed record ProductFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-products", string? SheetName = null,
    bool UpdateMatched = false, bool AllowBranchRemap = false);
