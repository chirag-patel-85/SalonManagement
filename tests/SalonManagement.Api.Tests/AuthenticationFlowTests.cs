using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SalonManagement.Infrastructure;
using Xunit;

namespace SalonManagement.Api.Tests;

public sealed class SalonFactory : WebApplicationFactory<Program>
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"salon-test-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Sqlite",
            ["ConnectionStrings:Salon"] = $"Data Source={database};Pooling=False",
            ["DevelopmentSeed:Enabled"] = "true",
            ["DevelopmentSeed:Password"] = "LocalDemo!2026"
        }));
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(database)) File.Delete(database);
    }
}

public sealed class AuthenticationFlowTests : IDisposable
{
    private readonly SalonFactory factory = new();
    private readonly HttpClient client;
    public AuthenticationFlowTests() => client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    public void Dispose() { client.Dispose(); factory.Dispose(); }

    private async Task<HttpResponseMessage> Post(string path, object body)
    {
        var token = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("token").GetString());
        return await client.SendAsync(request);
    }
    private Task<HttpResponseMessage> Login(string email = "owner@salon.local", string password = "LocalDemo!2026") =>
        Post("/api/auth/login", new { email, password });

    [Fact]
    public async Task Added_admin_username_can_sign_in_as_owner_and_access_assigned_branches()
    {
        Assert.Equal(HttpStatusCode.OK, (await Login("admin", "Admin@123")).StatusCode);
        var session = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Contains("Owner", session.GetProperty("user").GetProperty("roles").EnumerateArray().Select(x => x.GetString()));
        var branches = await client.GetFromJsonAsync<JsonElement>("/api/branches");
        Assert.Equal(2, branches.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.CentralId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/reports/history")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_requests_return_401_without_html_redirects()
    {
        foreach (var path in new[] { "/api/auth/me", "/api/branches", "/api/workspace" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Login_requires_csrf_and_correct_credentials()
    {
        var missingCsrf = await client.PostAsJsonAsync("/api/auth/login", new { email = "owner@salon.local", password = "LocalDemo!2026" });
        Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(password: "incorrect-password")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login()).StatusCode);
    }

    [Fact]
    public async Task Branch_selection_is_required_persists_and_can_be_changed()
    {
        Assert.Equal(HttpStatusCode.OK, (await Login()).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync("/api/workspace")).StatusCode);
        var branches = await client.GetFromJsonAsync<JsonElement>("/api/branches");
        Assert.Equal(2, branches.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.CentralId })).StatusCode);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal(DevelopmentSeed.CentralId, me.GetProperty("selectedBranch").GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.RiversideId })).StatusCode);
        var workspace = await client.GetFromJsonAsync<JsonElement>("/api/workspace");
        Assert.Equal(DevelopmentSeed.RiversideId, workspace.GetProperty("branch").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Receptionist_cannot_select_an_unassigned_branch()
    {
        Assert.Equal(HttpStatusCode.OK, (await Login("reception@salon.local")).StatusCode);
        var branches = await client.GetFromJsonAsync<JsonElement>("/api/branches");
        Assert.Single(branches.EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.RiversideId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/api/session/branch", new { branchId = Guid.NewGuid() })).StatusCode);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal(JsonValueKind.Null, me.GetProperty("selectedBranch").ValueKind);
    }

    [Fact]
    public async Task Revoked_branch_access_is_checked_on_every_workspace_request()
    {
        Assert.Equal(HttpStatusCode.OK, (await Login("reception@salon.local")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.CentralId })).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
            await db.UserBranches.Where(x => x.BranchId == DevelopmentSeed.CentralId && x.User.Email == "reception@salon.local").ExecuteDeleteAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/workspace")).StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_session_even_if_its_cookie_is_replayed()
    {
        var response = await Login();
        var cookie = response.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("Salon.Session=")).Split(';')[0];
        Assert.Equal(HttpStatusCode.NoContent, (await Post("/api/auth/logout", new { })).StatusCode);
        using var replay = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
        replay.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Expired_session_is_rejected()
    {
        await Login();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
            await db.WorkspaceSessions.ExecuteUpdateAsync(x => x.SetProperty(s => s.ExpiresAtUtc, DateTime.UtcNow.AddMinutes(-1)));
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Inactive_branches_are_hidden_and_cannot_be_selected()
    {
        await Login();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
            await db.Branches.Where(x => x.Id == DevelopmentSeed.RiversideId).ExecuteUpdateAsync(x => x.SetProperty(b => b.IsActive, false));
        }
        var branches = await client.GetFromJsonAsync<JsonElement>("/api/branches");
        Assert.Single(branches.EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/api/session/branch", new { branchId = DevelopmentSeed.RiversideId })).StatusCode);
    }

    [Fact]
    public async Task Invalid_input_returns_400_and_unknown_api_routes_return_404()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/api/auth/login", new { email = "", password = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/not-a-route")).StatusCode);
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(password: "incorrect-password")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login()).StatusCode);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("security-stamp")]
    public async Task Account_changes_invalidate_an_existing_session(string change)
    {
        Assert.Equal(HttpStatusCode.OK, (await Login()).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByEmailAsync("owner@salon.local"))!;
            if (change == "disabled") { user.IsActive = false; Assert.True((await users.UpdateAsync(user)).Succeeded); }
            else Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Authenticated_mutations_still_require_a_csrf_token()
    {
        Assert.Equal(HttpStatusCode.OK, (await Login()).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/session/branch", new { branchId = DevelopmentSeed.CentralId })).StatusCode);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal(JsonValueKind.Null, me.GetProperty("selectedBranch").ValueKind);
    }
}
