using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SalonManagement.Infrastructure;
using Xunit;
namespace SalonManagement.Api.Tests;

public sealed class ManagementTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new(); private HttpClient client = null!;
    private const string Root = "/api/operations/manage";
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aGNkAAAAASUVORK5CYII=";
    public async Task InitializeAsync() { client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<JsonElement> Get(string path) => await Body(await client.GetAsync(path));
    private async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null)
    {
        var csrf = await Get("/api/auth/csrf"); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) }; request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Body(HttpResponseMessage response) { var text = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {text}"); return JsonDocument.Parse(text).RootElement.Clone(); }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Logout() => Assert.Equal(HttpStatusCode.NoContent, (await Send("/api/auth/logout", new { })).StatusCode);
    private async Task Select(Guid branch) => await Body(await Send("/api/session/branch", new { branchId = branch }));
    private static JsonObject Node(JsonElement x) => JsonNode.Parse(x.GetRawText())!.AsObject();
    private async Task<JsonElement> Service() => (await Get("/api/operations/services")).GetProperty("items")[0];
    private async Task<JsonElement> Provider() => (await Get(Root + "/providers")).GetProperty("items")[0];
    private static object Coupon(string code = "SAVE", decimal discount = 10, string type = "Percent", Guid? version = null) => new { code, discount, discountType = type, minimumBillAmount = 100, maximumDiscountAmount = 150, couponsPerUser = 2, validUntil = "2035-12-31", rewardPoints = 5, version };
    private static object Membership(decimal discount = 10, string type = "Percent", string condition = "AND") => new { name = "Silver", price = 1000, durationDays = 365, rewardPointsOnPurchase = 10, serviceDiscount = discount, serviceDiscountType = type, productDiscount = 5, productDiscountType = "Percent", packageDiscount = 50, packageDiscountType = "Fixed", rewardPointsBoost = 2, minimumRewardPoints = 10, condition, minimumBilledAmount = 100 };
    private static Guid Id(JsonElement x) => x.GetProperty("id").GetGuid();
    private static Guid Version(JsonElement x) => x.GetProperty("version").GetGuid();
    private async Task<JsonElement> Settings() => await Get(Root + "/settings");

    [Fact]
    public async Task Existing_branch_upgrade_initializes_hours_without_overwriting_valid_profiles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"salon-management-upgrade-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = new SalonDbContext(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite($"Data Source={path};Pooling=False", x => x.MigrationsAssembly("SalonManagement.SqliteMigrations")).Options);
            var management = db.Database.GetMigrations().Single(x => x.EndsWith("_ManagementModules"));
            await db.GetService<IMigrator>().MigrateAsync(management);
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Branches (Id,Code,Name,Address,TimeZoneId,CurrencyCode,IsActive,CreatedAtUtc,ScheduleRevision,InvoiceSequence,ReceiptSequence,ProfileVersion,SalonName,Phone,Email,Website,GstNumber,StartMinute,EndMinute,LogoContentType) VALUES ('33333333-3333-4333-8333-333333333333','OLD','Existing branch','Local','Asia/Kolkata','INR',1,'2026-01-01',0,0,0,'00000000-0000-0000-0000-000000000000','','','','','',0,0,'');");
            await db.Database.MigrateAsync(); var branch = await db.Branches.SingleAsync();
            Assert.Equal(480, branch.StartMinute); Assert.Equal(1200, branch.EndMinute); Assert.Equal("Salon Workspace", branch.SalonName); Assert.Equal("Existing branch", branch.Name);
            branch.SalonName = "Operator name"; branch.StartMinute = 600; branch.EndMinute = 1140; await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("UPDATE Branches SET SalonName = 'Operator name', StartMinute = 600, EndMinute = 1140 WHERE Code = 'OLD';");
            await db.Database.MigrateAsync(); db.ChangeTracker.Clear(); branch = await db.Branches.SingleAsync(); Assert.Equal("Operator name", branch.SalonName); Assert.Equal(600, branch.StartMinute);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task Coupons_validate_terms_reserve_codes_and_reject_stale_updates()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/coupons", Coupon(discount: 101))).StatusCode);
        var created = await Body(await Send(Root + "/coupons", Coupon("save_10"))); Assert.Equal("SAVE_10", created.GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/coupons", Coupon("SAVE_10"))).StatusCode);
        var updated = await Body(await Send(Root + $"/coupons/{Id(created)}", Coupon("SAVE_10", 100.50m, "Fixed", Version(created)), HttpMethod.Put)); Assert.Equal(100.50m, updated.GetProperty("discount").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/coupons/{Id(created)}", Coupon(version: Version(created)), HttpMethod.Put)).StatusCode);
        var deleted = await Body(await Send(Root + $"/coupons/{Id(created)}/delete", new { version = Version(updated) })); Assert.False(deleted.GetProperty("isActive").GetBoolean());
        await Body(await Send(Root + $"/coupons/{Id(created)}/restore", new { version = Version(deleted) })); Assert.Equal(1, (await Get(Root + "/coupons?q=SAVE&active=true&sort=Discount&descending=true&pageSize=1")).GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Memberships_store_all_discounts_thresholds_and_boosts()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/memberships", Membership(101))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/memberships", Membership(condition: "INVALID"))).StatusCode);
        var row = await Body(await Send(Root + "/memberships", Membership(condition: "OR"))); Assert.Equal("OR", row.GetProperty("condition").GetString()); Assert.Equal(2, row.GetProperty("rewardPointsBoost").GetDecimal()); Assert.Equal(50, row.GetProperty("packageDiscount").GetDecimal());
        var input = Node(row); input["name"] = "Gold"; input["serviceDiscountType"] = "Fixed"; input["serviceDiscount"] = 200;
        await Body(await Send(Root + $"/memberships/{Id(row)}", input, HttpMethod.Put)); var list = await Get(Root + "/memberships?q=Gold&sort=ServiceDiscount"); Assert.Equal(1, list.GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task Reminders_validate_templates_and_have_reversible_active_state()
    {
        var service = await Service(); var input = new { serviceId = Id(service), intervalDays = 30, message = "{name}, visit {salon_name}." };
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/reminders", new { serviceId = Id(service), intervalDays = 0, message = "{unknown}" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/reminders", new { serviceId = Id(service), intervalDays = 30, message = "{unknown}" })).StatusCode);
        var created = await Body(await Send(Root + "/reminders", input)); Assert.Equal(service.GetProperty("name").GetString(), created.GetProperty("serviceName").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/reminders", input)).StatusCode);
        var inactive = await Body(await Send(Root + $"/reminders/{Id(created)}/inactive", new { version = Version(created) }));
        Assert.Equal(1, (await Get(Root + "/reminders?active=false&sort=IntervalDays")).GetProperty("total").GetInt32());
        await Body(await Send(Root + $"/reminders/{Id(created)}/activate", new { version = Version(inactive) })); Assert.False((await Get(Root + "/reminders/due")).GetProperty("deliveryConfigured").GetBoolean());
    }
    private async Task<JsonElement> Booking(DateTimeOffset startsAt)
    {
        var service = await Service(); var provider = await Provider(); var person = (await Get("/api/operations/clients")).GetProperty("items")[0];
        return await Body(await Send("/api/operations/appointments", new { clientId = Id(person), requestId = Guid.NewGuid(), source = "Phone", items = new[] { new { serviceId = Id(service), providerId = Id(provider), startsAt } } }));
    }
    [Fact]
    public async Task Due_preview_uses_completed_visits_and_renders_only_known_placeholders()
    {
        var service = await Service(); await Body(await Send(Root + "/reminders", new { serviceId = Id(service), intervalDays = 5, message = "Hello {name} from {salon_name}" }));
        var booking = await Booking(new DateTimeOffset(2020, 1, 6, 10, 0, 0, TimeSpan.FromHours(5.5))); var id = Id(booking);
        var checkedIn = await Body(await Send($"/api/operations/appointments/{id}/status", new { status = "CheckedIn", version = Version(booking) }));
        await Body(await Send($"/api/operations/appointments/{id}/status", new { status = "Completed", version = Version(checkedIn) }));
        var due = await Get(Root + "/reminders/due?asOf=2020-01-20"); Assert.Single(due.GetProperty("items").EnumerateArray()); Assert.DoesNotContain("{name}", due.GetProperty("items")[0].GetProperty("message").GetString());
    }
    [Fact]
    public async Task Salary_records_are_idempotent_filterable_and_recoverable_with_export()
    {
        var employee = await Provider(); var requestId = Guid.NewGuid(); var input = new { employeeId = Id(employee), paidOn = "2026-12-31", salaryType = "Salary", amount = 20000.50m, comments = "=literal", requestId };
        var row = await Body(await Send(Root + "/salaries", input)); Assert.Equal(Id(row), Id(await Body(await Send(Root + "/salaries", input))));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/salaries", new { employeeId = Id(employee), paidOn = "2026-12-31", salaryType = "Salary", amount = 1, comments = "different", requestId })).StatusCode);
        await Body(await Send(Root + "/salaries", new { employeeId = Id(employee), paidOn = "2026-12-31", salaryType = "Deduction", amount = 100.25m, comments = "", requestId = Guid.NewGuid() }));
        var list = await Get(Root + "/salaries?active=true&kind=Provider&from=2026-12-31&to=2026-12-31&pageSize=1&sort=Amount&descending=true"); Assert.Equal(2, list.GetProperty("total").GetInt32()); Assert.Equal(19900.25m, list.GetProperty("totalAmount").GetDecimal());
        var export = await client.GetAsync(Root + "/salaries/export?format=xlsx&active=true"); Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", export.Content.Headers.ContentType!.MediaType); Assert.True((await export.Content.ReadAsByteArrayAsync()).Length > 0);
        var backup = await Get(Root + "/salaries/export?format=json"); Assert.Equal(2, backup.GetProperty("items").GetArrayLength());
        var removed = await Body(await Send(Root + $"/salaries/{Id(row)}/delete", new { version = Version(row) })); Assert.Equal(-100.25m, (await Get(Root + "/salaries?active=true")).GetProperty("totalAmount").GetDecimal());
        await Body(await Send(Root + $"/salaries/{Id(row)}/restore", new { version = Version(removed) }));
    }
    [Fact]
    public async Task Salary_rejects_invalid_precision_types_and_cross_branch_employees()
    {
        var provider = await Provider();
        foreach (var input in new[] { new { amount = 1.001m, salaryType = "Salary" }, new { amount = -1m, salaryType = "Salary" }, new { amount = 1m, salaryType = "Unknown" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + "/salaries", new { employeeId = Id(provider), paidOn = "2026-12-31", input.amount, input.salaryType, comments = "", requestId = Guid.NewGuid() })).StatusCode);
        await Select(DevelopmentSeed.RiversideId); Assert.Equal(HttpStatusCode.NotFound, (await Send(Root + "/salaries", new { employeeId = Id(provider), paidOn = "2026-12-31", amount = 10, salaryType = "Salary", comments = "", requestId = Guid.NewGuid() })).StatusCode);
    }
    [Fact]
    public async Task Settings_save_independent_sections_and_reject_stale_versions()
    {
        var initial = (await Settings()).GetProperty("settings"); Assert.Equal(Guid.Empty, Version(initial));
        var reminders = await Body(await Send(Root + "/settings/reminders", new { remindersEnabled = true, birthday = true, anniversary = false, appointments = true, pendingPayments = true, packageExpiry = false, version = Version(initial) }, HttpMethod.Put));
        Assert.True(reminders.GetProperty("settings").GetProperty("birthday").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/settings/rewards", new { redeemPoints = 10, redeemPrice = 1, maximumRedeemPoints = 3000, version = Version(initial) }, HttpMethod.Put)).StatusCode);
        var rewards = await Body(await Send(Root + "/settings/rewards", new { redeemPoints = 20, redeemPrice = 2.50m, maximumRedeemPoints = 1000, version = Version(reminders.GetProperty("settings")) }, HttpMethod.Put));
        Assert.True(rewards.GetProperty("settings").GetProperty("birthday").GetBoolean()); Assert.Equal(2.50m, rewards.GetProperty("settings").GetProperty("redeemPrice").GetDecimal());
    }
    [Fact]
    public async Task Holidays_block_bookings_and_cannot_close_existing_future_appointments()
    {
        var initial = (await Settings()).GetProperty("settings"); var date = "2035-01-08";
        var holidays = await Body(await Send(Root + "/settings/holidays", new { version = Version(initial), holidays = new[] { new { date, description = "Closed" } } }, HttpMethod.Put));
        var provider = await Provider(); var service = await Service(); var person = (await Get("/api/operations/clients")).GetProperty("items")[0]; var input = new { clientId = Id(person), requestId = Guid.NewGuid(), source = "Phone", items = new[] { new { serviceId = Id(service), providerId = Id(provider), startsAt = "2035-01-08T10:00:00+05:30" } } };
        Assert.Equal(HttpStatusCode.Conflict, (await Send("/api/operations/appointments", input)).StatusCode);
        var cleared = await Body(await Send(Root + "/settings/holidays", new { version = Version(holidays.GetProperty("settings")), holidays = Array.Empty<object>() }, HttpMethod.Put));
        await Body(await Send("/api/operations/appointments", input));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/settings/holidays", new { version = Version(cleared.GetProperty("settings")), holidays = new[] { new { date, description = "Conflict" } } }, HttpMethod.Put)).StatusCode);
        Assert.Empty((await Settings()).GetProperty("holidays").EnumerateArray());
    }
    [Fact]
    public async Task Branch_profiles_are_assigned_only_versioned_and_enforce_working_hours()
    {
        var branches = await Get(Root + "/branches"); Assert.Equal(2, branches.GetArrayLength()); var selected = branches.EnumerateArray().Single(x => x.GetProperty("selected").GetBoolean()); var input = Node(selected); input["salonName"] = "Local Salon"; input["phone"] = "9000000000";
        var saved = await Body(await Send(Root + "/branch", input, HttpMethod.Put)); Assert.Equal("Local Salon", saved.GetProperty("salonName").GetString()); Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/branch", input, HttpMethod.Put)).StatusCode);
        var logo = await Body(await Send(Root + "/branch/logo", new { fileName = "logo.png", contentType = "image/png", content = Png, version = Version(saved) })); Assert.True(logo.GetProperty("hasLogo").GetBoolean()); Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Root + "/branch/logo")).StatusCode);
        await Booking(new DateTimeOffset(2035, 1, 8, 10, 0, 0, TimeSpan.FromHours(5.5))); input = Node(logo); input["startMinute"] = 720;
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + "/branch", input, HttpMethod.Put)).StatusCode);
    }
    [Fact]
    public async Task Provider_profiles_commissions_and_documents_are_private_and_persistent()
    {
        var provider = await Provider(); var input = Node(provider); input["profile"] = JsonNode.Parse("""{"serviceCommission":15,"productCommission":5,"monthlySalary":20000,"providerType":"Stylist","emergencyPhone":"9000000000","emergencyPerson":"Test Contact","address":"Local address","gender":"Other","attendanceId":"LOCAL-1"}""");
        await Body(await Send($"/api/operations/employees/{Id(provider)}", input, HttpMethod.Put)); provider = await Get(Root + $"/providers/{Id(provider)}"); Assert.Equal(20000, provider.GetProperty("profile").GetProperty("monthlySalary").GetDecimal());
        var service = await Service(); var commission = await Body(await Send(Root + $"/providers/{Id(provider)}/commissions", new { serviceId = Id(service), percent = 22.5m, version = Version(provider) }, HttpMethod.Put));
        var file = await Body(await Send(Root + $"/providers/{Id(provider)}/documents/Photo", new { fileName = "photo.png", contentType = "image/png", content = Png, version = Version(commission) }));
        Assert.Equal(Convert.FromBase64String(Png), await client.GetByteArrayAsync(Root + $"/providers/{Id(provider)}/documents/Photo"));
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root + $"/providers/{Id(provider)}/documents/Id", new { fileName = "bad.svg", contentType = "image/svg+xml", content = Convert.ToBase64String("<svg/>"u8.ToArray()), version = Version(file) })).StatusCode);
        Assert.Equal(1, (await Get(Root + $"/providers/{Id(provider)}/commissions")).GetProperty("items").GetArrayLength());
        var backup = await Get(Root + "/providers/export?format=json&active=true"); Assert.Equal("salon.providers.v1", backup.GetProperty("schema").GetString()); Assert.Equal(1, backup.GetProperty("commissions").GetArrayLength()); Assert.Equal(20000, backup.GetProperty("items")[0].GetProperty("profile").GetProperty("monthlySalary").GetDecimal()); Assert.False(backup.GetProperty("items")[0].TryGetProperty("accountUserId", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Root + "/providers/export?format=xlsx&active=true")).StatusCode);
        await Select(DevelopmentSeed.RiversideId); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Root + $"/providers/{Id(provider)}/documents/Photo")).StatusCode);
        await Select(DevelopmentSeed.CentralId); await Logout(); await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Root + "/providers")).StatusCode); var publicDetails = await Get($"/api/operations/employees/{Id(provider)}"); Assert.False(publicDetails.TryGetProperty("monthlySalary", out _)); Assert.False(publicDetails.TryGetProperty("profile", out _));
    }
    [Fact]
    public async Task Provider_accounts_can_only_view_own_schedule_and_disable_with_the_profile()
    {
        var provider = await Provider(); var account = await Body(await Send(Root + $"/providers/{Id(provider)}/account", new { email = "provider@salon.local", username = "provider-local", password = "LocalDemo!2026", confirmPassword = "LocalDemo!2026", version = Version(provider) })); Assert.Equal("ServiceProvider", account.GetProperty("role").GetString());
        await Logout(); await Login("provider@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Empty((await Get("/api/operations/my-schedule")).GetProperty("items").EnumerateArray());
        foreach (var path in new[] { "/api/operations/clients", "/api/operations/lookups", "/api/billing/summary", Root + "/settings", Root + "/salaries" }) Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send("/api/session/branch", new { branchId = DevelopmentSeed.RiversideId })).StatusCode);
        await Logout(); await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId); provider = await Get(Root + $"/providers/{Id(provider)}"); var input = Node(provider); input["isActive"] = false;
        await Body(await Send($"/api/operations/employees/{Id(provider)}", input, HttpMethod.Put)); await Logout();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send("/api/auth/login", new { email = "provider@salon.local", password = "LocalDemo!2026" })).StatusCode);
    }
    [Fact]
    public async Task All_management_endpoints_require_owner_and_csrf()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Root + "/coupons", Coupon())).StatusCode);
        await Logout(); await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        foreach (var path in new[] { "coupons", "memberships", "reminders", "salaries", "providers", "branches", "settings", "salaries/export", "providers/export" }) Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Root + "/" + path)).StatusCode);
    }
}
