using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using SalonManagement.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<SalonDbContext>((services, o) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var provider = config["Database:Provider"];
    var connection = config.GetConnectionString("Salon");
    if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Configure ConnectionStrings:Salon.");
    if (provider == "Sqlite")
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
            throw new InvalidOperationException("SQLite is reserved for Development and Testing. Configure SQL Server for deployment.");
        var sqliteConnection = new SqliteConnectionStringBuilder(connection);
        if (!Path.IsPathRooted(sqliteConnection.DataSource))
            sqliteConnection.DataSource = Path.Combine(environment.ContentRootPath, sqliteConnection.DataSource);
        Directory.CreateDirectory(Path.GetDirectoryName(sqliteConnection.DataSource)!);
        o.UseSqlite(sqliteConnection.ConnectionString, sql => sql.MigrationsAssembly("SalonManagement.SqliteMigrations"));
    }
    else if (provider == "SqlServer") o.UseSqlServer(connection, sql => sql.MigrationsAssembly("SalonManagement.Api"));
    else throw new InvalidOperationException("Database:Provider must be Sqlite or SqlServer.");
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 12;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<SalonDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "Salon.Session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = false;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
    o.Events.OnValidatePrincipal = async c =>
    {
        var db = c.HttpContext.RequestServices.GetRequiredService<SalonDbContext>();
        var manager = c.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
        var user = await manager.ValidateSecurityStampAsync(c.Principal);
        var id = c.Principal?.FindFirstValue("workspace_session");
        if (user is null || !user.IsActive || await db.Employees.AnyAsync(x => x.AccountUserId == user.Id && !x.IsActive) || !Guid.TryParse(id, out var sessionId)
            || !await db.WorkspaceSessions.AnyAsync(x => x.Id == sessionId && x.UserId == user.Id && x.ExpiresAtUtc > DateTime.UtcNow))
        {
            c.RejectPrincipal();
            await c.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "Salon.Antiforgery";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("login", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    if (app.Configuration["Database:Provider"] == "Sqlite") await DevelopmentDatabase.UpgradeSqliteAsync(db);
    else await db.Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("DevelopmentSeed:Enabled"))
        await DevelopmentSeed.RunAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
            app.Configuration["DevelopmentSeed:Password"] ?? throw new InvalidOperationException("Development seed password is required."));
    app.MapOpenApi();
}

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    if (context.Request.Path.StartsWithSegments("/api")) context.Response.Headers.CacheControl = "no-store";
    await next(context);
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(context.Request.Method)
        && !HttpMethods.IsHead(context.Request.Method) && !HttpMethods.IsOptions(context.Request.Method))
    {
        try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException)
        {
            await Results.Problem(statusCode: 400, title: "Your form has expired. Refresh and try again.").ExecuteAsync(context);
            return;
        }
    }
    await next(context);
});

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy", service = "SalonManagement.Api" }));
app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
    Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));

app.MapPost("/api/auth/login", async (LoginRequest input, HttpContext context,
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, SalonDbContext db) =>
{
    var errors = new List<ValidationResult>();
    if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
        return Results.Problem(statusCode: 400, title: "Enter an email or username and password.");
    var identifier = input.Email.Trim();
    var user = await users.FindByNameAsync(identifier) ?? await users.FindByEmailAsync(identifier);
    if (user is null || !user.IsActive || await db.Employees.AnyAsync(x => x.AccountUserId == user.Id && !x.IsActive))
        return Results.Problem(statusCode: 401, title: "Email/username or password is incorrect, or the account is temporarily locked.");
    var result = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
    if (!result.Succeeded)
        return Results.Problem(statusCode: 401, title: "Email/username or password is incorrect, or the account is temporarily locked.");
    // Signing in again replaces and revokes the previous browser session.
    if (Guid.TryParse(context.User.FindFirstValue("workspace_session"), out var oldId))
    {
        var previousUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        await db.WorkspaceSessions.Where(x => x.Id == oldId && x.UserId == previousUserId).ExecuteDeleteAsync();
    }
    var session = new WorkspaceSession { Id = Guid.NewGuid(), UserId = user.Id,
        CreatedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddHours(8) };
    db.WorkspaceSessions.Add(session);
    db.AuditEvents.Add(new AuditEvent { UserId = user.Id, Action = "auth.login" });
    await db.SaveChangesAsync();
    var principal = await signIn.CreateUserPrincipalAsync(user);
    ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim("workspace_session", session.Id.ToString()));
    await context.SignInAsync(IdentityConstants.ApplicationScheme, principal,
        new AuthenticationProperties { IsPersistent = false, ExpiresUtc = session.ExpiresAtUtc });
    return Results.Ok(new { message = "Signed in." });
}).RequireRateLimiting("login");

var secured = app.MapGroup("/api").RequireAuthorization();
secured.MapGet("/auth/me", async (HttpContext context, SalonDbContext db, UserManager<ApplicationUser> users) =>
{
    var user = (await users.GetUserAsync(context.User))!;
    var session = await GetSession(context, db);
    var branch = await AssignedBranches(db, user.Id).FirstOrDefaultAsync(x => x.Id == session.SelectedBranchId);
    return Results.Ok(new SessionDto(new UserDto(user.Id, user.DisplayName, user.Email!,
        (await users.GetRolesAsync(user)).ToArray()), branch is null ? null : ToDto(branch), session.ExpiresAtUtc));
});
secured.MapGet("/branches", async (HttpContext context, SalonDbContext db) =>
    Results.Ok((await AssignedBranches(db, context.User.FindFirstValue(ClaimTypes.NameIdentifier)!).OrderBy(x => x.Name).ToListAsync()).Select(ToDto)));
secured.MapPost("/session/branch", async (SelectBranchRequest input, HttpContext context, SalonDbContext db) =>
{
    var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    var branch = await AssignedBranches(db, userId).FirstOrDefaultAsync(x => x.Id == input.BranchId);
    if (branch is null) return Results.Problem(statusCode: 403, title: "You do not have access to this branch.");
    var session = await GetSession(context, db);
    session.SelectedBranchId = branch.Id;
    db.AuditEvents.Add(new AuditEvent { UserId = userId, BranchId = branch.Id, Action = "workspace.branch-selected" });
    await db.SaveChangesAsync();
    return Results.Ok(ToDto(branch));
});
secured.MapGet("/workspace", async (HttpContext context, SalonDbContext db) =>
{
    var session = await GetSession(context, db);
    if (session.SelectedBranchId is null)
        return Results.Problem(statusCode: 409, title: "Select a branch to open your workspace.");
    // Never trust a stored selection as authorization: recheck current assignments and active status.
    var branch = await AssignedBranches(db, session.UserId).FirstOrDefaultAsync(x => x.Id == session.SelectedBranchId);
    return branch is null ? Results.Problem(statusCode: 403, title: "Branch access is no longer available.")
        : Results.Ok(new WorkspaceDto(ToDto(branch), "foundation", "Your workspace is ready. Operational modules will arrive in the next phases."));
});
secured.MapPost("/auth/logout", async (HttpContext context, SalonDbContext db) =>
{
    var session = await GetSession(context, db);
    db.WorkspaceSessions.Remove(session);
    db.AuditEvents.Add(new AuditEvent { UserId = session.UserId, BranchId = session.SelectedBranchId, Action = "auth.logout" });
    await db.SaveChangesAsync();
    await context.SignOutAsync(IdentityConstants.ApplicationScheme);
    return Results.NoContent();
});

app.MapOperations();
app.MapBilling();
app.MapStock();
app.MapProducts();
app.MapPurchases();
app.MapVendors();
app.MapConsumption();
app.MapReports();
app.MapExpenses();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api") || !HttpMethods.IsGet(context.Request.Method))
    { context.Response.StatusCode = 404; return; }
    var index = Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "index.html");
    if (!File.Exists(index)) { context.Response.StatusCode = 404; return; }
    context.Response.ContentType = "text/html";
    await context.Response.SendFileAsync(index);
});
app.Run();

static Task<WorkspaceSession> GetSession(HttpContext context, SalonDbContext db) =>
    db.WorkspaceSessions.SingleAsync(x => x.Id == Guid.Parse(context.User.FindFirstValue("workspace_session")!));

static IQueryable<Branch> AssignedBranches(SalonDbContext db, string userId) =>
    db.UserBranches.Where(x => x.UserId == userId && x.Branch.IsActive)
        .Select(x => x.Branch);

static BranchDto ToDto(Branch branch) => new(branch.Id, branch.Code, branch.Name, branch.Address,
    branch.TimeZoneId, branch.CurrencyCode);

public partial class Program;
