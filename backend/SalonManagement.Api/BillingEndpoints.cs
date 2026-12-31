using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal static class BillingEndpoints
{
    private const long MaximumMinor = 100_000_000_000;

    public static void MapBilling(this WebApplication app)
    {
        var routes = app.MapGroup("/api/billing").RequireAuthorization().AddEndpointFilter(Filter);
        routes.MapGet("/summary", Summary);
        routes.MapGet("/invoices", ListInvoices);
        routes.MapGet("/dues", (Guid? clientId, string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db) => ListInvoices(clientId, "Due", q, page, pageSize, c, db));
        routes.MapGet("/invoices/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(InvoiceView(await LoadInvoice(db, Branch(c).Id, id))));
        routes.MapPost("/invoices", (InvoiceInput input, HttpContext c, SalonDbContext db) => SaveInvoice(null, input, c, db));
        routes.MapPut("/invoices/{id:guid}", (Guid id, InvoiceInput input, HttpContext c, SalonDbContext db) => SaveInvoice(id, input, c, db));
        routes.MapPost("/invoices/{id:guid}/issue", Issue);
        routes.MapPost("/invoices/{id:guid}/void", Void).RequireAuthorization(p => p.RequireRole(Roles.Owner));
        routes.MapGet("/payments", ListPayments);
        routes.MapGet("/payments/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(PaymentView(await LoadPayment(db, Branch(c).Id, id))));
        routes.MapPost("/payments", Receive);
        routes.MapPost("/payments/{id:guid}/allocate", Allocate);
        routes.MapPost("/payments/{id:guid}/reverse", Reverse).RequireAuthorization(p => p.RequireRole(Roles.Owner));
    }

    private static long Paid(Invoice invoice) => invoice.Allocations.Where(x => x.ReversedAtUtc is null).Sum(x => x.AmountMinor);
    private static long Available(PaymentReceipt payment) => payment.ReversedAtUtc is null ? payment.AmountMinor - payment.Allocations.Where(x => x.ReversedAtUtc is null).Sum(x => x.AmountMinor) : 0;
    private static decimal Money(long minor) => minor / 100m;
    private static long Minor(decimal value) => checked((long)decimal.Round(value * 100, 0, MidpointRounding.AwayFromZero));
    private static string Payload<T>(T value) => JsonSerializer.Serialize(value);
    private static void ExactMoney(decimal value) => Check(decimal.Round(value, 2) == value, "Amounts and percentages must have at most two decimal places.");
    private static void RequestId(Guid id) => Check(id != Guid.Empty, "A request ID is required.");
    private static DateOnly Today(Branch branch) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId)));

    private static async Task<Invoice> LoadInvoice(SalonDbContext db, Guid branch, Guid id) =>
        await db.Invoices.Include(x => x.Lines).Include(x => x.Allocations).ThenInclude(x => x.PaymentReceipt)
            .AsSplitQuery().SingleOrDefaultAsync(x => x.BranchId == branch && x.Id == id)
        ?? throw new OperationFailure(404, "Invoice not found in this branch.");
    private static async Task<PaymentReceipt> LoadPayment(SalonDbContext db, Guid branch, Guid id) =>
        await db.PaymentReceipts.Include(x => x.Allocations).ThenInclude(x => x.Invoice)
            .SingleOrDefaultAsync(x => x.BranchId == branch && x.Id == id)
        ?? throw new OperationFailure(404, "Receipt not found in this branch.");

    private static object InvoiceView(Invoice item)
    {
        var paid = Paid(item); var due = item.Status == "Issued" ? item.TotalMinor - paid : 0;
        return new { item.Id, item.Version, item.RequestId, item.ClientId, item.AppointmentId, item.Number, item.Status,
            item.ClientName, item.ClientPhone, item.ClientAddress, item.BranchName, item.BranchAddress, item.CurrencyCode, item.TimeZoneId,
            item.DiscountKind, item.DiscountValue, item.TaxPercent, subtotal = Money(item.SubtotalMinor), discount = Money(item.DiscountMinor),
            tax = Money(item.TaxMinor), total = Money(item.TotalMinor), paid = Money(paid), due = Money(due),
            paymentStatus = item.Status != "Issued" ? item.Status : due == 0 ? "Paid" : paid == 0 ? "Unpaid" : "Partial",
            item.DueOn, item.CreatedAtUtc, item.IssuedAtUtc, item.VoidedAtUtc, item.VoidReason, item.Notes,
            lines = item.Lines.OrderBy(x => x.Position).Select(x => new { x.Id, x.ServiceId, x.ProductId, x.Description, x.ProviderName, x.Quantity, unitPrice = Money(x.UnitPriceMinor), total = Money(x.TotalMinor) }),
            allocations = item.Allocations.OrderBy(x => x.CreatedAtUtc).Select(x => new { x.Id, x.PaymentReceiptId, receiptNumber = x.PaymentReceipt.Number,
                amount = Money(x.AmountMinor), x.CreatedAtUtc, x.ReversedAtUtc, x.ReversalReason }) };
    }
    private static object PaymentView(PaymentReceipt item) => new { item.Id, item.Version, item.RequestId, item.Number, item.ClientId,
        item.ClientName, item.ClientPhone, item.BranchName, item.CurrencyCode, item.TimeZoneId, amount = Money(item.AmountMinor), available = Money(Available(item)),
        item.Method, item.Reference, item.Notes, item.CreatedAtUtc, item.ReversedAtUtc, item.ReversalReason,
        status = item.ReversedAtUtc is null ? "Received" : "Reversed",
        allocations = item.Allocations.OrderBy(x => x.CreatedAtUtc).Select(x => new { x.Id, x.InvoiceId, invoiceNumber = x.Invoice.Number,
            amount = Money(x.AmountMinor), x.CreatedAtUtc, x.ReversedAtUtc, x.ReversalReason }) };

    private static async Task<IResult> Summary(Guid? clientId, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c);
        if (clientId is not null) await Find<Client>(db, branch.Id, clientId.Value);
        await using var snapshot = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var invoices = db.Invoices.Where(x => x.BranchId == branch.Id && (clientId == null || x.ClientId == clientId));
        var issued = invoices.Where(x => x.Status == "Issued");
        var receipts = db.PaymentReceipts.Where(x => x.BranchId == branch.Id && (clientId == null || x.ClientId == clientId) && x.ReversedAtUtc == null);
        var active = db.PaymentAllocations.Where(x => x.BranchId == branch.Id && (clientId == null || x.Invoice.ClientId == clientId) && x.ReversedAtUtc == null);
        var total = await issued.SumAsync(x => (long?)x.TotalMinor) ?? 0;
        var collected = await receipts.SumAsync(x => (long?)x.AmountMinor) ?? 0;
        var allocated = await active.SumAsync(x => (long?)x.AmountMinor) ?? 0;
        var today = Today(branch);
        var overdue = await issued.Where(x => x.DueOn != null && x.DueOn < today).Select(x => (long?)(x.TotalMinor - (x.Allocations.Where(a => a.ReversedAtUtc == null).Sum(a => (long?)a.AmountMinor) ?? 0))).SumAsync() ?? 0;
        var drafts = await invoices.CountAsync(x => x.Status == "Draft");
        await snapshot.CommitAsync();
        return Results.Ok(new { invoiced = Money(total), collected = Money(collected), allocated = Money(allocated), outstanding = Money(total - allocated),
            advanceCredit = Money(collected - allocated), overdue = Money(overdue), draftCount = drafts, branch.CurrencyCode });
    }

    private static async Task<IResult> ListInvoices(Guid? clientId, string? status, string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = db.Invoices.Where(x => x.BranchId == Branch(c).Id);
        if (clientId is not null) query = query.Where(x => x.ClientId == clientId);
        if (!string.IsNullOrWhiteSpace(status))
        {
            Choice(status, "Draft", "Issued", "Void", "Due", "Paid");
            query = status is "Due" or "Paid"
                ? status == "Due" ? query.Where(x => x.Status == "Issued" && x.TotalMinor > (x.Allocations.Where(a => a.ReversedAtUtc == null).Sum(a => (long?)a.AmountMinor) ?? 0))
                    : query.Where(x => x.Status == "Issued" && x.TotalMinor == (x.Allocations.Where(a => a.ReversedAtUtc == null).Sum(a => (long?)a.AmountMinor) ?? 0))
                : query.Where(x => x.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Number.ToUpper().Contains(text) || x.ClientName.ToUpper().Contains(text) || x.ClientPhone.Contains(text)); }
        var (number, size) = Paging(page, pageSize); var total = await query.CountAsync();
        var items = await query.Include(x => x.Lines).Include(x => x.Allocations).ThenInclude(x => x.PaymentReceipt).AsSplitQuery()
            .OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new PageResult<object>(items.Select(InvoiceView).ToList(), total, number, size));
    }

    private static async Task<IResult> SaveInvoice(Guid? id, InvoiceInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); RequestId(input.RequestId); Choice(input.DiscountKind, "None", "Fixed", "Percent"); ExactMoney(input.DiscountValue); ExactMoney(input.TaxPercent);
        var branch = Branch(c); var payload = Payload(input with { Version = null });
        await using var tx = await LockSchedule(db, branch.Id);
        if (id is null)
        {
            var prior = await db.Invoices.Where(x => x.BranchId == branch.Id && x.RequestId == input.RequestId).Select(x => new { x.Id, x.CreatePayload }).SingleOrDefaultAsync();
            if (prior is not null) { Check(prior.CreatePayload == payload, "This request ID belongs to another invoice submission.", 409); return Results.Ok(InvoiceView(await LoadInvoice(db, branch.Id, prior.Id))); }
        }
        var invoice = id is null ? new Invoice { BranchId = branch.Id, RequestId = input.RequestId, CreatePayload = payload } : await LoadInvoice(db, branch.Id, id.Value);
        if (id is not null) { Version(invoice, input.Version); Check(invoice.Status == "Draft", "Only draft invoices can be edited.", 409); Check(invoice.RequestId == input.RequestId, "Keep the original invoice request ID.", 409); }
        var client = await Find<Client>(db, branch.Id, input.ClientId); Check(client.IsActive, "Choose an active client.");
        var lines = new List<InvoiceLine>();
        if (input.AppointmentId is not null)
        {
            Check(input.Lines.Count == 0, "Appointment invoices use the saved appointment services; leave lines empty.");
            var appointment = await Find<Appointment>(db, branch.Id, input.AppointmentId.Value);
            Check(appointment.ClientId == input.ClientId && appointment.Status == "Completed", "Choose a completed appointment for this client.", 409);
            Check(!await db.Invoices.AnyAsync(x => x.BranchId == branch.Id && x.AppointmentId == appointment.Id && x.Status != "Void" && x.Id != invoice.Id), "This appointment already has an invoice.", 409);
            var items = await db.AppointmentItems.Where(x => x.AppointmentId == appointment.Id && x.BranchId == branch.Id).OrderBy(x => x.StartsAtUtc).ThenBy(x => x.Id).ToListAsync();
            foreach (var item in items) lines.Add(new InvoiceLine { BranchId = branch.Id, InvoiceId = invoice.Id, Position = lines.Count, ServiceId = item.ServiceId,
                Description = item.ServiceName, ProviderName = item.ProviderName, Quantity = 1, UnitPriceMinor = Minor(item.Price), TotalMinor = Minor(item.Price) });
            invoice.AppointmentVersion = appointment.Version;
        }
        else
        {
            Check(input.Lines.Count is >= 1 and <= 100, "Add between 1 and 100 services or products.");
            foreach (var line in input.Lines)
            {
                Check(line is not null, "Each line must contain a service or product."); Validate(line!);
                Check((line!.ServiceId is not null) != (line.ProductId is not null), "Choose exactly one service or product for each line.");
                if (line.ProductId is not null) {
                    var product = await Find<StockProduct>(db, branch.Id, line.ProductId.Value);
                    Check(product.IsActive, "Choose an active product.");
                    lines.Add(new InvoiceLine { BranchId = branch.Id, InvoiceId = invoice.Id, Position = lines.Count, ProductId = product.Id, Description = product.Name, Quantity = line.Quantity, UnitPriceMinor = product.SalePriceMinor, TotalMinor = product.SalePriceMinor * line.Quantity });
                    continue;
                }
                var service = await db.Services.Include(x => x.Category).SingleOrDefaultAsync(x => x.BranchId == branch.Id && x.Id == line!.ServiceId)
                    ?? throw new OperationFailure(404, "Service not found in this branch.");
                Check(service.IsActive && service.Category.IsActive, "Choose active services and categories.");
                lines.Add(new InvoiceLine { BranchId = branch.Id, InvoiceId = invoice.Id, Position = lines.Count, ServiceId = service.Id,
                    Description = service.Name, Quantity = line!.Quantity, UnitPriceMinor = Minor(service.Price), TotalMinor = Minor(service.Price) * line.Quantity });
            }
            invoice.AppointmentVersion = null;
        }
        Check(lines.Count > 0, "The invoice needs at least one service or product.");
        invoice.SubtotalMinor = lines.Sum(x => x.TotalMinor);
        Check(input.DiscountKind != "Percent" || input.DiscountValue <= 100, "Percentage discount cannot exceed 100.");
        Check(input.DiscountKind != "None" || input.DiscountValue == 0, "Discount must be zero when no discount is selected.");
        invoice.DiscountMinor = input.DiscountKind == "Percent" ? Minor(Money(invoice.SubtotalMinor) * input.DiscountValue / 100) : input.DiscountKind == "Fixed" ? Minor(input.DiscountValue) : 0;
        Check(invoice.DiscountMinor <= invoice.SubtotalMinor, "Discount cannot exceed the subtotal.");
        invoice.TaxMinor = Minor(Money(invoice.SubtotalMinor - invoice.DiscountMinor) * input.TaxPercent / 100);
        invoice.TotalMinor = invoice.SubtotalMinor - invoice.DiscountMinor + invoice.TaxMinor;
        Check(invoice.TotalMinor <= MaximumMinor, "Invoice total cannot exceed 1,000,000,000.");
        if (id is not null) db.InvoiceLines.RemoveRange(invoice.Lines);
        invoice.Lines = lines; invoice.ClientId = client.Id; invoice.AppointmentId = input.AppointmentId;
        invoice.DiscountKind = input.DiscountKind; invoice.DiscountValue = input.DiscountValue; invoice.TaxPercent = input.TaxPercent;
        invoice.DueOn = input.DueOn; invoice.Notes = Clean(input.Notes); Snapshot(invoice, client, branch); Touch(invoice);
        if (id is null) db.Invoices.Add(invoice);
        Audit(db, c, id is null ? "billing.invoice-created" : "billing.invoice-edited");
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return id is null ? Results.Created($"/api/billing/invoices/{invoice.Id}", InvoiceView(invoice)) : Results.Ok(InvoiceView(invoice));
    }

    private static void Snapshot(Invoice invoice, Client client, Branch branch)
    {
        invoice.ClientName = client.Name; invoice.ClientPhone = client.Phone; invoice.ClientAddress = client.Address;
        invoice.BranchName = branch.Name; invoice.BranchAddress = branch.Address; invoice.CurrencyCode = branch.CurrencyCode; invoice.TimeZoneId = branch.TimeZoneId;
    }
    private static async Task<IResult> Issue(Guid id, VersionInput input, HttpContext c, SalonDbContext db)
    {
        var branch = Branch(c); await using var tx = await LockSchedule(db, branch.Id);
        var invoice = await LoadInvoice(db, branch.Id, id);
        if (invoice.Status == "Issued") return Results.Ok(InvoiceView(invoice));
        Version(invoice, input.Version); Check(invoice.Status == "Draft", "Only a draft can be issued.", 409);
        Check(invoice.DueOn is null || invoice.DueOn >= Today(branch), "The due date cannot precede the issue date.");
        var client = await Find<Client>(db, branch.Id, invoice.ClientId); Check(client.IsActive, "Reactivate the client before issuing this invoice.", 409);
        if (invoice.AppointmentId is not null)
        {
            var appointment = await Find<Appointment>(db, branch.Id, invoice.AppointmentId.Value);
            Check(appointment.Status == "Completed" && appointment.Version == invoice.AppointmentVersion, "The appointment changed. Edit and save the draft again.", 409);
        }
        // Reload sequence values after the database write lock; the access filter loaded the branch earlier.
        await db.Entry(branch).ReloadAsync(); branch.InvoiceSequence++;
        invoice.Number = $"{branch.Code}-INV-{branch.InvoiceSequence:D6}"; invoice.Status = "Issued"; invoice.IssuedAtUtc = DateTime.UtcNow;
        Snapshot(invoice, client, branch); await StockEndpoints.IssueStock(invoice, branch, db); Touch(invoice); Audit(db, c, "billing.invoice-issued");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(InvoiceView(invoice));
    }

    private static async Task<IResult> ListPayments(Guid? clientId, bool? availableOnly, string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db)
    {
        var query = db.PaymentReceipts.Where(x => x.BranchId == Branch(c).Id);
        if (clientId is not null) query = query.Where(x => x.ClientId == clientId);
        if (availableOnly == true) query = query.Where(x => x.ReversedAtUtc == null && x.AmountMinor > (x.Allocations.Where(a => a.ReversedAtUtc == null).Sum(a => (long?)a.AmountMinor) ?? 0));
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Number.ToUpper().Contains(text) || x.ClientName.ToUpper().Contains(text) || x.ClientPhone.Contains(text) || x.Reference.ToUpper().Contains(text)); }
        var (number, size) = Paging(page, pageSize); var total = await query.CountAsync();
        var items = await query.Include(x => x.Allocations).ThenInclude(x => x.Invoice).OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new PageResult<object>(items.Select(PaymentView).ToList(), total, number, size));
    }

    private static async Task<IResult> Receive(PaymentInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); RequestId(input.RequestId); ExactMoney(input.Amount); Choice(input.Method, "Cash", "Card", "UPI", "BankTransfer", "Other");
        Check(input.Method == "Cash" || Clean(input.Reference).Length > 0, "Enter a reference for non-cash payments.");
        var branch = Branch(c); var payload = Payload(input with { InvoiceVersion = null });
        await using var tx = await LockSchedule(db, branch.Id);
        var prior = await db.PaymentReceipts.Where(x => x.BranchId == branch.Id && x.RequestId == input.RequestId).Select(x => new { x.Id, x.CreatePayload }).SingleOrDefaultAsync();
        if (prior is not null) { Check(prior.CreatePayload == payload, "This request ID belongs to another receipt.", 409); return Results.Ok(PaymentView(await LoadPayment(db, branch.Id, prior.Id))); }
        var client = await Find<Client>(db, branch.Id, input.ClientId); Check(client.IsActive, "Choose an active client.");
        await db.Entry(branch).ReloadAsync(); branch.ReceiptSequence++;
        var payment = new PaymentReceipt { BranchId = branch.Id, ClientId = client.Id, ClientName = client.Name, ClientPhone = client.Phone,
            BranchName = branch.Name, CurrencyCode = branch.CurrencyCode, TimeZoneId = branch.TimeZoneId, Number = $"{branch.Code}-RCT-{branch.ReceiptSequence:D6}",
            AmountMinor = Minor(input.Amount), Method = input.Method, Reference = Clean(input.Reference), Notes = Clean(input.Notes), RequestId = input.RequestId, CreatePayload = payload };
        db.PaymentReceipts.Add(payment);
        if (input.InvoiceId is not null)
        {
            var invoice = await LoadInvoice(db, branch.Id, input.InvoiceId.Value); Version(invoice, input.InvoiceVersion);
            AddAllocation(payment, invoice, payment.AmountMinor, input.RequestId, payload, db);
        }
        Audit(db, c, "billing.payment-received"); await db.SaveChangesAsync(); await tx.CommitAsync();
        return Results.Created($"/api/billing/payments/{payment.Id}", PaymentView(payment));
    }

    private static void AddAllocation(PaymentReceipt payment, Invoice invoice, long amount, Guid request, string payload, SalonDbContext db)
    {
        Check(invoice.Status == "Issued", "Payments can only be allocated to an issued invoice.", 409);
        Check(payment.ReversedAtUtc is null, "This receipt has been reversed.", 409);
        Check(payment.ClientId == invoice.ClientId && payment.CurrencyCode == invoice.CurrencyCode, "Receipt and invoice must have the same client and currency.", 409);
        Check(amount <= Available(payment), "Amount exceeds the unused advance credit.", 409);
        Check(amount <= invoice.TotalMinor - Paid(invoice), "Amount exceeds the outstanding invoice balance.", 409);
        var allocation = new PaymentAllocation { BranchId = invoice.BranchId, PaymentReceiptId = payment.Id, PaymentReceipt = payment,
            InvoiceId = invoice.Id, Invoice = invoice, AmountMinor = amount, RequestId = request, CreatePayload = payload };
        db.PaymentAllocations.Add(allocation); Touch(invoice); Touch(payment);
    }
    private static async Task<IResult> Allocate(Guid id, AllocationInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); RequestId(input.RequestId); ExactMoney(input.Amount);
        var branch = Branch(c); var payload = Payload(new { paymentId = id, input.InvoiceId, input.Amount });
        await using var tx = await LockSchedule(db, branch.Id);
        var prior = await db.PaymentAllocations.SingleOrDefaultAsync(x => x.BranchId == branch.Id && x.RequestId == input.RequestId);
        if (prior is not null) { Check(prior.CreatePayload == payload && prior.PaymentReceiptId == id, "This request ID belongs to another allocation.", 409); return Results.Ok(PaymentView(await LoadPayment(db, branch.Id, id))); }
        var payment = await LoadPayment(db, branch.Id, id); var invoice = await LoadInvoice(db, branch.Id, input.InvoiceId);
        Version(payment, input.PaymentVersion); Version(invoice, input.InvoiceVersion);
        AddAllocation(payment, invoice, Minor(input.Amount), input.RequestId, payload, db);
        Audit(db, c, "billing.advance-applied"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(PaymentView(payment));
    }

    private static async Task<IResult> Void(Guid id, CorrectionInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Reason).Length >= 5, "Enter a correction reason of at least five characters.");
        var branch = Branch(c); await using var tx = await LockSchedule(db, branch.Id);
        var invoice = await LoadInvoice(db, branch.Id, id);
        if (invoice.Status == "Void") { Check(invoice.VoidReason == Clean(input.Reason), "This invoice is already void.", 409); return Results.Ok(InvoiceView(invoice)); }
        Version(invoice, input.Version);
        foreach (var allocation in invoice.Allocations.Where(x => x.ReversedAtUtc is null))
        {
            allocation.ReversedAtUtc = DateTime.UtcNow; allocation.ReversalReason = "Invoice void: " + Clean(input.Reason);
            Touch(allocation.PaymentReceipt);
        }
        await StockEndpoints.VoidStock(invoice, db);
        invoice.Status = "Void"; invoice.VoidedAtUtc = DateTime.UtcNow; invoice.VoidReason = Clean(input.Reason); Touch(invoice);
        Audit(db, c, "billing.invoice-voided"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(InvoiceView(invoice));
    }
    private static async Task<IResult> Reverse(Guid id, CorrectionInput input, HttpContext c, SalonDbContext db)
    {
        Validate(input); Check(Clean(input.Reason).Length >= 5, "Enter a correction reason of at least five characters.");
        var branch = Branch(c); await using var tx = await LockSchedule(db, branch.Id);
        var payment = await LoadPayment(db, branch.Id, id);
        if (payment.ReversedAtUtc is not null) { Check(payment.ReversalReason == Clean(input.Reason), "This receipt is already reversed.", 409); return Results.Ok(PaymentView(payment)); }
        Version(payment, input.Version); payment.ReversedAtUtc = DateTime.UtcNow; payment.ReversalReason = Clean(input.Reason);
        foreach (var allocation in payment.Allocations.Where(x => x.ReversedAtUtc is null))
        {
            allocation.ReversedAtUtc = payment.ReversedAtUtc; allocation.ReversalReason = "Receipt reversal: " + Clean(input.Reason); Touch(allocation.Invoice);
        }
        Touch(payment); Audit(db, c, "billing.payment-reversed"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(PaymentView(payment));
    }
}
