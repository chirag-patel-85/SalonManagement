using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SalonManagement.Api;
using SalonManagement.Infrastructure;
using Xunit;

namespace SalonManagement.Api.Tests;

public sealed class OperationsFlowTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new();
    private HttpClient client = null!;
    private const string Root = "/api/operations";
    public async Task InitializeAsync()
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignIn("owner@salon.local");
        await Select(DevelopmentSeed.CentralId);
    }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null)
    {
        var token = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("token").GetString());
        return await client.SendAsync(request);
    }
    private async Task SignIn(string email) => Assert.Equal(HttpStatusCode.OK, (await Send("/api/auth/login", new { email, password = "LocalDemo!2026" })).StatusCode);
    private async Task Select(Guid branch) => Assert.Equal(HttpStatusCode.OK, (await Send("/api/session/branch", new { branchId = branch })).StatusCode);
    private async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(Root + path);
    private static async Task<JsonElement> Body(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.Created)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {expected}, got {response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }
    private async Task<(Guid Service, Guid Provider, Guid Client)> Fixtures()
    {
        var lookups = await Get("/lookups");
        var clients = await Get("/clients?active=true");
        return (lookups.GetProperty("services")[0].GetProperty("id").GetGuid(),
            lookups.GetProperty("employees").EnumerateArray().First(x => x.GetProperty("kind").GetString() == "Provider").GetProperty("id").GetGuid(),
            clients.GetProperty("items")[0].GetProperty("id").GetGuid());
    }
    private static object Booking(Guid service, Guid provider, Guid clientId, string time = "2030-01-07T10:00:00+05:30", Guid? request = null) =>
        new { clientId, requestId = request ?? Guid.NewGuid(), source = "Phone", notes = "Test booking", items = new[] { new { serviceId = service, providerId = provider, startsAt = time } } };

    [Fact]
    public async Task Services_categories_employees_and_clients_persist_and_validate_versions()
    {
        var category = await Body(await Send(Root + "/categories", new { name = "Skin" }));
        var categoryId = category.GetProperty("id").GetGuid();
        var service = await Body(await Send(Root + "/services", new { name = "Facial", code = "facial", categoryId, durationMinutes = 60, price = 900, membershipPrice = 800 }));
        Assert.Equal("FACIAL", service.GetProperty("code").GetString());
        var id = service.GetProperty("id").GetGuid();
        Assert.Equal("Facial", (await Get($"/services/{id}")).GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/services/{id}", new { name = "Facial", code = "FACIAL", categoryId, durationMinutes = 60, price = 950, membershipPrice = 800, version = Guid.NewGuid() }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/services", new { name = "Invalid", code = "BAD", categoryId, durationMinutes = 0, price = -1, membershipPrice = 0 })).StatusCode);
        var employee = await Body(await Send(Root + "/employees", new { name = "New provider", code = "NEW", kind = "Provider", phone = "7000000099", startMinute = 600, endMinute = 1080, workingDays = "1,2,3,4,5" }));
        Assert.Equal("New provider", (await Get($"/employees/{employee.GetProperty("id").GetGuid()}")).GetProperty("name").GetString());
        var savedClient = await Body(await Send(Root + "/clients", new { name = "Nora", phone = "+91 70000 00990", email = "nora@example.test" }));
        Assert.Equal("917000000990", savedClient.GetProperty("normalizedPhone").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/clients", new { name = "Duplicate", phone = "917000000990" })).StatusCode);
        var list = await Get("/services?q=Facial&pageSize=1");
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        Assert.Single(list.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Branch_records_and_foreign_keys_cannot_cross_branch_boundaries()
    {
        var fixtures = await Fixtures();
        await Select(DevelopmentSeed.RiversideId);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Root + $"/clients/{fixtures.Client}")).StatusCode);
        var local = await Fixtures();
        Assert.Equal(HttpStatusCode.NotFound, (await Send(Root + "/appointments", Booking(fixtures.Service, local.Provider, local.Client))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(Root + "/appointments", Booking(local.Service, fixtures.Provider, local.Client))).StatusCode);
    }

    [Fact]
    public async Task Receptionist_can_manage_front_desk_but_cannot_change_master_data()
    {
        await SignIn("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root + "/categories", new { name = "Not permitted" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root + "/employees", new { name = "Not permitted", code = "NO", kind = "Staff", phone = "7000000013" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Send(Root + "/clients", new { name = "Front desk client", phone = "7000000013" })).StatusCode);
    }

    [Fact]
    public async Task Enquiry_conversion_reuses_a_client_and_preserves_link_and_followup()
    {
        var enquiry = await Body(await Send(Root + "/enquiries", new { name = "Maya", phone = "7000000001", subject = "Hair consultation", followUpOn = "2030-01-08", temperature = "Hot" }));
        var id = enquiry.GetProperty("id").GetGuid();
        var converted = await Body(await Send(Root + $"/enquiries/{id}/convert", new { version = enquiry.GetProperty("version").GetGuid() }), HttpStatusCode.OK);
        Assert.Equal("Converted", converted.GetProperty("enquiry").GetProperty("status").GetString());
        Assert.Equal(1, (await Get("/clients")).GetProperty("total").GetInt32());
        var history = await Get($"/clients/{converted.GetProperty("client").GetProperty("id").GetGuid()}/history");
        Assert.Single(history.GetProperty("enquiries").EnumerateArray());
        Assert.Equal(1, (await Get("/enquiries?status=Converted&temperature=Hot")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Booking_uses_server_prices_and_calendar_converts_branch_dates()
    {
        var f = await Fixtures();
        var service = await Get($"/services/{f.Service}");
        var booking = await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)));
        Assert.Equal(service.GetProperty("price").GetDecimal(), booking.GetProperty("total").GetDecimal());
        Assert.Equal("2030-01-07T04:30:00Z", booking.GetProperty("startsAtUtc").GetString());
        var calendar = await Get("/calendar?from=2030-01-07&to=2030-01-08");
        Assert.Equal(1, calendar.GetProperty("total").GetInt32());
        Assert.Equal(0, (await Get("/calendar?from=2030-01-06&to=2030-01-07")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Root + "/calendar?from=2030-01-01&to=2031-01-01")).StatusCode);
        var history = await Get($"/clients/{f.Client}/history"); Assert.Single(history.GetProperty("appointments").EnumerateArray());
    }

    [Fact]
    public async Task Overlaps_are_rejected_but_adjacent_times_are_allowed_and_cancel_frees_time()
    {
        var f = await Fixtures();
        var first = await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, "2030-01-07T10:05:00+05:30"))).StatusCode);
        var end = first.GetProperty("endsAtUtc").GetString()!;
        Assert.Equal(HttpStatusCode.Created, (await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, end))).StatusCode);
        await Body(await Send(Root + $"/appointments/{first.GetProperty("id").GetGuid()}/status", new { status = "Cancelled", version = first.GetProperty("version").GetGuid() }), HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.Created, (await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client))).StatusCode);
    }

    [Fact]
    public async Task Parallel_booking_requests_cannot_double_book_a_provider()
    {
        var f = await Fixtures();
        var outcomes = await Task.WhenAll(Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)), Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)));
        Assert.Single(outcomes, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(outcomes, x => x.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Working_hours_status_transitions_and_stale_updates_are_enforced()
    {
        var f = await Fixtures();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, "2030-01-07T02:00:00+05:30"))).StatusCode);
        var booking = await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)));
        var id = booking.GetProperty("id").GetGuid(); var version = booking.GetProperty("version").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/appointments/{id}/status", new { status = "Completed", version })).StatusCode);
        var checkedIn = await Body(await Send(Root + $"/appointments/{id}/status", new { status = "CheckedIn", version }), HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/appointments/{id}/status", new { status = "Cancelled", version })).StatusCode);
        var completed = await Body(await Send(Root + $"/appointments/{id}/status", new { status = "Completed", version = checkedIn.GetProperty("version").GetGuid() }), HttpStatusCode.OK);
        Assert.Equal("Completed", completed.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Booking_retry_is_idempotent_and_existing_snapshot_survives_service_changes()
    {
        var f = await Fixtures(); var request = Guid.NewGuid();
        var first = await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, request: request)));
        var retry = await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, request: request)), HttpStatusCode.OK);
        Assert.Equal(first.GetProperty("id").GetGuid(), retry.GetProperty("id").GetGuid());
        var service = await Get($"/services/{f.Service}");
        await Body(await Send(Root + $"/services/{f.Service}", new { name = "Renamed", code = service.GetProperty("code").GetString(), categoryId = service.GetProperty("categoryId").GetGuid(), durationMinutes = 90, price = 2000, membershipPrice = 1800, version = service.GetProperty("version").GetGuid() }, HttpMethod.Put), HttpStatusCode.OK);
        var restored = await Get($"/appointments/{first.GetProperty("id").GetGuid()}");
        Assert.Equal(first.GetProperty("total").GetDecimal(), restored.GetProperty("total").GetDecimal());
        Assert.NotEqual("Renamed", restored.GetProperty("items")[0].GetProperty("serviceName").GetString());
    }

    [Fact]
    public async Task Provider_cannot_be_archived_while_future_bookings_remain()
    {
        var f = await Fixtures();
        await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client)));
        var provider = await Get($"/employees/{f.Provider}");
        var body = new { name = "Sam Rivera", code = "SAM", kind = "Provider", phone = "7000000011", isActive = false, startMinute = 540, endMinute = 1200, workingDays = "1,2,3,4,5,6,7", version = provider.GetProperty("version").GetGuid() };
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/employees/{f.Provider}", body, HttpMethod.Put)).StatusCode);
    }

    [Fact]
    public async Task Legacy_phase1_sqlite_upgrades_without_erasing_branch_data()
    {
        var path = Path.Combine(Path.GetTempPath(), $"salon-legacy-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new SalonDbContext(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite($"Data Source={path};Pooling=False", o => o.MigrationsAssembly("SalonManagement.SqliteMigrations")).Options);
            await db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().First());
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Branches (Id,Code,Name,Address,TimeZoneId,CurrencyCode,IsActive,CreatedAtUtc) VALUES ('33333333-3333-4333-8333-333333333333','LEGACY','Preserved branch','Local address','Asia/Kolkata','INR',1,'2026-01-01'); DROP TABLE __EFMigrationsHistory;");
            await DevelopmentDatabase.UpgradeSqliteAsync(db);
            Assert.Equal("Preserved branch", (await db.Branches.SingleAsync()).Name);
            var upgraded = await db.Branches.SingleAsync(); Assert.Equal(480, upgraded.StartMinute); Assert.Equal(1200, upgraded.EndMinute); Assert.Equal("Salon Workspace", upgraded.SalonName);
            Assert.Equal(0, await db.Appointments.CountAsync());
            Assert.Equal(db.Database.GetMigrations().Count(), (await db.Database.GetAppliedMigrationsAsync()).Count());
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task Multi_service_booking_can_be_rescheduled_and_preserves_record_on_conflict()
    {
        var f = await Fixtures(); var requestId = Guid.NewGuid();
        var booking = await Body(await Send(Root + "/appointments", new { clientId = f.Client, requestId,
            items = new[] { new { serviceId = f.Service, providerId = f.Provider, startsAt = "2030-01-07T10:00:00+05:30" },
                new { serviceId = f.Service, providerId = f.Provider, startsAt = "2030-01-07T11:00:00+05:30" } } }));
        Assert.Equal(2, booking.GetProperty("items").GetArrayLength());
        var id = booking.GetProperty("id").GetGuid();
        var updated = await Body(await Send(Root + $"/appointments/{id}", new { clientId = f.Client, requestId, version = booking.GetProperty("version").GetGuid(),
            items = new[] { new { serviceId = f.Service, providerId = f.Provider, startsAt = "2030-01-07T14:00:00+05:30" } } }, HttpMethod.Put), HttpStatusCode.OK);
        Assert.Single(updated.GetProperty("items").EnumerateArray());
        await Body(await Send(Root + "/appointments", Booking(f.Service, f.Provider, f.Client, "2030-01-07T10:00:00+05:30")));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/appointments/{id}", new { clientId = f.Client, requestId, version = updated.GetProperty("version").GetGuid(),
            items = new[] { new { serviceId = f.Service, providerId = f.Provider, startsAt = "2030-01-07T10:00:00+05:30" } } }, HttpMethod.Put)).StatusCode);
        Assert.Equal(updated.GetProperty("startsAtUtc").GetString(), (await Get($"/appointments/{id}")).GetProperty("startsAtUtc").GetString());
    }
}
