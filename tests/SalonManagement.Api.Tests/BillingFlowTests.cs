using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using Xunit;

namespace SalonManagement.Api.Tests;

public sealed class BillingFlowTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new();
    private HttpClient client = null!;
    private Guid clientId, serviceId;
    public async Task InitializeAsync()
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId);
        clientId = (await Get("/api/operations/clients")).GetProperty("items")[0].GetProperty("id").GetGuid();
        serviceId = (await Get("/api/operations/lookups")).GetProperty("services").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "Signature haircut").GetProperty("id").GetGuid();
    }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null)
    {
        var token = await Get("/api/auth/csrf"); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    private async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(path);
    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {text}"); return JsonDocument.Parse(text).RootElement.Clone();
    }
    private object Draft(Guid? requestId = null, Guid? version = null, int quantity = 1, decimal discount = 0, decimal tax = 0) => new {
        clientId, requestId = requestId ?? Guid.NewGuid(), lines = new[] { new { serviceId, quantity } }, discountKind = discount == 0 ? "None" : "Percent", discountValue = discount, taxPercent = tax, version };
    private async Task<JsonElement> Issued() { var draft = await Body(await Send("/api/billing/invoices", Draft())); return await Issue(draft); }
    private Task<JsonElement> Issue(JsonElement draft) => IssueCore(draft.GetProperty("id").GetGuid(), draft.GetProperty("version").GetGuid());
    private async Task<JsonElement> IssueCore(Guid id, Guid version) => await Body(await Send($"/api/billing/invoices/{id}/issue", new { version }));
    private async Task<JsonElement> Payment(decimal amount, JsonElement? invoice = null, Guid? requestId = null) => await Body(await Send("/api/billing/payments", new {
        clientId, requestId = requestId ?? Guid.NewGuid(), amount, method = "Cash", invoiceId = invoice?.GetProperty("id").GetGuid(), invoiceVersion = invoice?.GetProperty("version").GetGuid() }));
    private async Task<JsonElement> Apply(JsonElement payment, JsonElement invoice, decimal amount) => await Body(await Send($"/api/billing/payments/{payment.GetProperty("id").GetGuid()}/allocate", new {
        invoiceId = invoice.GetProperty("id").GetGuid(), requestId = Guid.NewGuid(), amount, invoiceVersion = invoice.GetProperty("version").GetGuid(), paymentVersion = payment.GetProperty("version").GetGuid() }));

    [Fact]
    public async Task Invoice_totals_are_authoritative_and_issued_records_are_immutable()
    {
        var draft = await Body(await Send("/api/billing/invoices", Draft(quantity: 2, discount: 10, tax: 18)));
        Assert.Equal(1300m, draft.GetProperty("subtotal").GetDecimal()); Assert.Equal(130m, draft.GetProperty("discount").GetDecimal());
        Assert.Equal(210.60m, draft.GetProperty("tax").GetDecimal()); Assert.Equal(1380.60m, draft.GetProperty("total").GetDecimal());
        var issued = await Issue(draft); Assert.Contains("-INV-000001", issued.GetProperty("number").GetString());
        Assert.Equal(1380.60m, issued.GetProperty("due").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/billing/invoices/{issued.GetProperty("id").GetGuid()}", Draft(issued.GetProperty("requestId").GetGuid(), issued.GetProperty("version").GetGuid()), HttpMethod.Put)).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        await db.Services.Where(x => x.Id == serviceId).ExecuteUpdateAsync(x => x.SetProperty(s => s.Price, 900m).SetProperty(s => s.Name, "Changed"));
        await db.Clients.Where(x => x.Id == clientId).ExecuteUpdateAsync(x => x.SetProperty(s => s.Name, "Changed client"));
        var restored = await Get($"/api/billing/invoices/{issued.GetProperty("id").GetGuid()}");
        Assert.Equal("Signature haircut", restored.GetProperty("lines")[0].GetProperty("description").GetString()); Assert.NotEqual("Changed client", restored.GetProperty("clientName").GetString());
    }

    [Fact]
    public async Task Split_payments_advance_allocation_and_dues_reconcile()
    {
        var invoice = await Issued(); var id = invoice.GetProperty("id").GetGuid();
        await Payment(200, invoice); invoice = await Get($"/api/billing/invoices/{id}"); Assert.Equal(450m, invoice.GetProperty("due").GetDecimal()); Assert.Equal("Partial", invoice.GetProperty("paymentStatus").GetString());
        var advance = await Payment(700); await Apply(advance, invoice, 450);
        var paid = await Get($"/api/billing/invoices/{id}"); Assert.Equal("Paid", paid.GetProperty("paymentStatus").GetString());
        var summary = await Get("/api/billing/summary"); Assert.Equal(650m, summary.GetProperty("invoiced").GetDecimal()); Assert.Equal(900m, summary.GetProperty("collected").GetDecimal());
        Assert.Equal(0m, summary.GetProperty("outstanding").GetDecimal()); Assert.Equal(250m, summary.GetProperty("advanceCredit").GetDecimal());
        Assert.Equal(0, (await Get("/api/billing/dues")).GetProperty("total").GetInt32()); Assert.Equal(1, (await Get("/api/billing/payments?availableOnly=true")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Reversals_and_void_preserve_history_and_release_credit()
    {
        var invoice = await Issued(); var receipt = await Payment(300, invoice); var invoiceId = invoice.GetProperty("id").GetGuid();
        invoice = await Get($"/api/billing/invoices/{invoiceId}");
        var voided = await Body(await Send($"/api/billing/invoices/{invoiceId}/void", new { version = invoice.GetProperty("version").GetGuid(), reason = "Incorrect service billed" }));
        Assert.Equal("Void", voided.GetProperty("status").GetString()); Assert.NotEqual(JsonValueKind.Null, voided.GetProperty("allocations")[0].GetProperty("reversedAtUtc").ValueKind);
        receipt = await Get($"/api/billing/payments/{receipt.GetProperty("id").GetGuid()}"); Assert.Equal(300m, receipt.GetProperty("available").GetDecimal());
        var second = await Issued(); receipt = await Apply(receipt, second, 100);
        var reversed = await Body(await Send($"/api/billing/payments/{receipt.GetProperty("id").GetGuid()}/reverse", new { version = receipt.GetProperty("version").GetGuid(), reason = "Receipt recorded in error" }));
        Assert.Equal("Reversed", reversed.GetProperty("status").GetString()); Assert.Equal(0m, reversed.GetProperty("available").GetDecimal());
        Assert.Equal(650m, (await Get($"/api/billing/invoices/{second.GetProperty("id").GetGuid()}")).GetProperty("due").GetDecimal());
        var summary = await Get("/api/billing/summary"); Assert.Equal(0m, summary.GetProperty("collected").GetDecimal()); Assert.Equal(650m, summary.GetProperty("outstanding").GetDecimal());
    }

    [Fact]
    public async Task Requests_are_idempotent_but_reusing_keys_with_different_content_fails()
    {
        var request = Guid.NewGuid(); var first = await Body(await Send("/api/billing/invoices", Draft(request))); var retry = await Body(await Send("/api/billing/invoices", Draft(request)));
        Assert.Equal(first.GetProperty("id").GetGuid(), retry.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/billing/invoices", Draft(request, quantity: 2))).StatusCode);
        var receiptRequest = Guid.NewGuid(); var payment = await Payment(100, requestId: receiptRequest); var repeat = await Payment(100, requestId: receiptRequest);
        Assert.Equal(payment.GetProperty("number").GetString(), repeat.GetProperty("number").GetString());
        var issued = await Issue(first); var allocationRequest = Guid.NewGuid(); var allocation = new { invoiceId = issued.GetProperty("id").GetGuid(), requestId = allocationRequest, amount = 50, invoiceVersion = issued.GetProperty("version").GetGuid(), paymentVersion = payment.GetProperty("version").GetGuid() };
        await Body(await Send($"/api/billing/payments/{payment.GetProperty("id").GetGuid()}/allocate", allocation));
        await Body(await Send($"/api/billing/payments/{payment.GetProperty("id").GetGuid()}/allocate", allocation));
        Assert.Equal(600m, (await Get($"/api/billing/invoices/{issued.GetProperty("id").GetGuid()}")).GetProperty("due").GetDecimal());
    }

    [Fact]
    public async Task Cross_branch_access_and_cross_client_allocations_are_rejected()
    {
        var invoice = await Issued(); var advance = await Payment(100);
        var other = await Body(await Send("/api/operations/clients", new { name = "Another client", phone = "7000000077" }));
        var wrong = await Body(await Send("/api/billing/payments", new { clientId = other.GetProperty("id").GetGuid(), requestId = Guid.NewGuid(), amount = 100 }));
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/billing/payments/{wrong.GetProperty("id").GetGuid()}/allocate", new { invoiceId = invoice.GetProperty("id").GetGuid(), requestId = Guid.NewGuid(), amount = 100, invoiceVersion = invoice.GetProperty("version").GetGuid(), paymentVersion = wrong.GetProperty("version").GetGuid() })).StatusCode);
        await Select(DevelopmentSeed.RiversideId);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/billing/invoices/{invoice.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/billing/payments/{advance.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send("/api/billing/invoices", Draft())).StatusCode);
    }

    [Fact]
    public async Task Receptionist_can_collect_but_corrections_require_owner_and_csrf()
    {
        var invoice = await Issued(); await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        var receipt = await Payment(100, invoice);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send($"/api/billing/payments/{receipt.GetProperty("id").GetGuid()}/reverse", new { version = receipt.GetProperty("version").GetGuid(), reason = "Not permitted" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send($"/api/billing/invoices/{invoice.GetProperty("id").GetGuid()}/void", new { version = invoice.GetProperty("version").GetGuid(), reason = "Not permitted" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 100 })).StatusCode);
    }

    [Fact]
    public async Task Validation_overpayment_and_stale_versions_do_not_change_balances()
    {
        var invoice = await Issued(); var id = invoice.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 1.001 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 1, method = "UPI" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/billing/invoices", Draft(quantity: 1001))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("/api/billing/invoices", Draft(discount: 101))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 651, invoiceId = id, invoiceVersion = invoice.GetProperty("version").GetGuid() })).StatusCode);
        await Payment(100, invoice);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 100, invoiceId = id, invoiceVersion = invoice.GetProperty("version").GetGuid() })).StatusCode);
        Assert.Equal(550m, (await Get($"/api/billing/invoices/{id}")).GetProperty("due").GetDecimal());
    }

    [Fact]
    public async Task Concurrent_collections_cannot_overpay_and_invoice_numbers_are_unique()
    {
        var invoice = await Issued(); var id = invoice.GetProperty("id").GetGuid();
        var tasks = Enumerable.Range(0, 2).Select(_ => Send("/api/billing/payments", new { clientId, requestId = Guid.NewGuid(), amount = 500, invoiceId = id, invoiceVersion = invoice.GetProperty("version").GetGuid() }));
        var results = await Task.WhenAll(tasks); Assert.Single(results, x => x.StatusCode == HttpStatusCode.Created); Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        var second = await Issued(); Assert.NotEqual(invoice.GetProperty("number").GetString(), second.GetProperty("number").GetString());
        Assert.Equal(150m, (await Get($"/api/billing/invoices/{id}")).GetProperty("due").GetDecimal());
    }

    [Fact]
    public async Task Completed_appointment_uses_its_snapshots_and_cannot_be_billed_twice()
    {
        var provider = (await Get("/api/operations/lookups")).GetProperty("employees").EnumerateArray().Single(x => x.GetProperty("kind").GetString() == "Provider").GetProperty("id").GetGuid();
        var booking = await Body(await Send("/api/operations/appointments", new { clientId, requestId = Guid.NewGuid(), items = new[] { new { serviceId, providerId = provider, startsAt = "2030-01-07T10:00:00+05:30" } } }));
        var id = booking.GetProperty("id").GetGuid();
        object Request() => new { clientId, requestId = Guid.NewGuid(), appointmentId = id, lines = Array.Empty<object>() };
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/billing/invoices", Request())).StatusCode);
        booking = await Body(await Send($"/api/operations/appointments/{id}/status", new { status = "CheckedIn", version = booking.GetProperty("version").GetGuid() }));
        await Body(await Send($"/api/operations/appointments/{id}/status", new { status = "Completed", version = booking.GetProperty("version").GetGuid() }));
        var draft = await Body(await Send("/api/billing/invoices", Request())); Assert.Equal("Sam Rivera", draft.GetProperty("lines")[0].GetProperty("providerName").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/billing/invoices", Request())).StatusCode);
        await Issue(draft);
    }

    [Fact]
    public async Task Rounding_uses_two_decimal_units_and_zero_value_invoices_are_paid()
    {
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<SalonDbContext>().Services.Where(x => x.Id == serviceId).ExecuteUpdateAsync(x => x.SetProperty(s => s.Price, 0.335m));
        var draft = await Body(await Send("/api/billing/invoices", Draft(quantity: 3, tax: 10))); Assert.Equal(1.02m, draft.GetProperty("subtotal").GetDecimal()); Assert.Equal(1.12m, draft.GetProperty("total").GetDecimal());
        var free = await Issue(await Body(await Send("/api/billing/invoices", Draft(discount: 100)))); Assert.Equal("Paid", free.GetProperty("paymentStatus").GetString());
        Assert.Equal(0, (await Get("/api/billing/dues")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Draft_edits_require_current_version_and_filters_find_persisted_records()
    {
        var draft = await Body(await Send("/api/billing/invoices", Draft())); var id = draft.GetProperty("id").GetGuid();
        var input = Draft(draft.GetProperty("requestId").GetGuid(), draft.GetProperty("version").GetGuid(), quantity: 2);
        var edited = await Body(await Send($"/api/billing/invoices/{id}", input, HttpMethod.Put)); Assert.Equal(1300m, edited.GetProperty("total").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await Send($"/api/billing/invoices/{id}", input, HttpMethod.Put)).StatusCode);
        await Issue(edited);
        Assert.Equal(1, (await Get($"/api/billing/invoices?status=Due&clientId={clientId}&q=Maya&pageSize=1")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await Get("/api/billing/invoices?status=Paid")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Concurrent_advance_allocations_cannot_spend_the_same_credit_twice()
    {
        var first = await Issued(); var second = await Issued(); var advance = await Payment(500);
        var tasks = new[] { first, second }.Select(invoice => Send($"/api/billing/payments/{advance.GetProperty("id").GetGuid()}/allocate", new {
            invoiceId = invoice.GetProperty("id").GetGuid(), requestId = Guid.NewGuid(), amount = 400,
            invoiceVersion = invoice.GetProperty("version").GetGuid(), paymentVersion = advance.GetProperty("version").GetGuid() }));
        var results = await Task.WhenAll(tasks); Assert.Single(results, x => x.IsSuccessStatusCode); Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        var summary = await Get("/api/billing/summary"); Assert.Equal(100m, summary.GetProperty("advanceCredit").GetDecimal()); Assert.Equal(900m, summary.GetProperty("outstanding").GetDecimal());
    }

    [Fact]
    public async Task Due_dates_use_invoice_balances_and_reject_backdated_issue_terms()
    {
        var draft = await Body(await Send("/api/billing/invoices", new { clientId, requestId = Guid.NewGuid(), lines = new[] { new { serviceId, quantity = 1 } }, dueOn = "2000-01-01" }));
        Assert.Equal(HttpStatusCode.BadRequest, (await Send($"/api/billing/invoices/{draft.GetProperty("id").GetGuid()}/issue", new { version = draft.GetProperty("version").GetGuid() })).StatusCode);
        var issued = await Issued(); await Payment(100, issued);
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<SalonDbContext>().Invoices.Where(x => x.Id == issued.GetProperty("id").GetGuid()).ExecuteUpdateAsync(x => x.SetProperty(i => i.DueOn, new DateOnly(2000, 1, 1)));
        Assert.Equal(550m, (await Get("/api/billing/summary")).GetProperty("overdue").GetDecimal());
    }

    [Fact]
    public async Task Phase2_database_upgrades_additively()
    {
        var path = Path.Combine(Path.GetTempPath(), $"salon-phase2-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new SalonDbContext(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite($"Data Source={path};Pooling=False", o => o.MigrationsAssembly("SalonManagement.SqliteMigrations")).Options);
            var phase2 = db.Database.GetMigrations().Last(x => x.EndsWith("ExplicitOperationKeys"));
            await db.GetService<IMigrator>().MigrateAsync(phase2);
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Branches (Id,Code,Name,Address,TimeZoneId,CurrencyCode,IsActive,ScheduleRevision,CreatedAtUtc) VALUES ('33333333-3333-4333-8333-333333333333','PHASE2','Preserved phase two','Local address','Asia/Kolkata','INR',1,42,'2026-01-01');");
            await db.Database.MigrateAsync(); var branch = await db.Branches.SingleAsync();
            Assert.Equal("Preserved phase two", branch.Name); Assert.Equal(42, branch.ScheduleRevision); Assert.Equal(0, branch.InvoiceSequence); Assert.Equal(0, await db.Invoices.CountAsync());
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task Unicode_receipt_notes_survive_storage_and_retry()
    {
        var notes = new string('界', 998) + "🙂";
        var input = new { clientId, requestId = Guid.NewGuid(), amount = 100, method = "Cash", notes };
        var first = await Body(await Send("/api/billing/payments", input));
        var retry = await Body(await Send("/api/billing/payments", input));
        Assert.Equal(first.GetProperty("id").GetGuid(), retry.GetProperty("id").GetGuid());
        Assert.Equal(notes, (await Get($"/api/billing/payments/{first.GetProperty("id").GetGuid()}")).GetProperty("notes").GetString());
    }
}
