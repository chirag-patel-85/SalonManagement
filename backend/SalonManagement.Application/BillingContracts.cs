using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record InvoiceLineInput(Guid? ServiceId, [property: Range(1, 1000)] int Quantity = 1, Guid? ProductId = null);
public sealed record InvoiceInput(Guid ClientId, Guid RequestId,
    [property: Required, MaxLength(100)] List<InvoiceLineInput> Lines,
    Guid? AppointmentId = null, string DiscountKind = "None",
    [property: Range(typeof(decimal), "0", "1000000000")] decimal DiscountValue = 0,
    [property: Range(typeof(decimal), "0", "100")] decimal TaxPercent = 0,
    DateOnly? DueOn = null, [property: MaxLength(2000)] string Notes = "", Guid? Version = null);
public sealed record PaymentInput(Guid ClientId, Guid RequestId,
    [property: Range(typeof(decimal), "0.01", "1000000000")] decimal Amount,
    string Method = "Cash", [property: MaxLength(120)] string Reference = "",
    [property: MaxLength(1000)] string Notes = "", Guid? InvoiceId = null, Guid? InvoiceVersion = null);
public sealed record AllocationInput(Guid InvoiceId, Guid RequestId,
    [property: Range(typeof(decimal), "0.01", "1000000000")] decimal Amount,
    Guid InvoiceVersion, Guid PaymentVersion);
public sealed record CorrectionInput(Guid Version, [property: Required, MinLength(5), MaxLength(500)] string Reason);
