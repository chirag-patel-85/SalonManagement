using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

public static class DevelopmentSeed
{
    public static readonly Guid CentralId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    public static readonly Guid RiversideId = Guid.Parse("22222222-2222-4222-8222-222222222222");

    public static async Task RunAsync(SalonDbContext db, UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles, string password)
    {
        foreach (var role in new[] { Roles.Owner, Roles.Receptionist })
            if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new IdentityRole(role)));

        foreach (var branch in new[]
        {
            new Branch { Id = CentralId, Code = "CENTRAL", Name = "Central Studio", Address = "12 Studio Avenue, Ahmedabad" },
            new Branch { Id = RiversideId, Code = "RIVERSIDE", Name = "Riverside Studio", Address = "48 River Road, Ahmedabad" }
        })
            if (!await db.Branches.AnyAsync(x => x.Id == branch.Id)) db.Branches.Add(branch);
        await db.SaveChangesAsync();

        await AddUser("owner@salon.local", "Alex Morgan", Roles.Owner, [CentralId, RiversideId]);
        await AddUser("reception@salon.local", "Jamie Taylor", Roles.Receptionist, [CentralId]);
        await AddUser("admin@salon.local", "Admin", Roles.Owner, [CentralId, RiversideId], "admin", "Admin@123");
        foreach (var branchId in new[] { CentralId, RiversideId })
        {
            if (!await db.ServiceCategories.AnyAsync(x => x.BranchId == branchId))
            {
                var category = new ServiceCategory { BranchId = branchId, Name = "Hair", NormalizedName = "HAIR" };
                db.ServiceCategories.Add(category);
                db.Services.AddRange(
                    new SalonService { BranchId = branchId, CategoryId = category.Id, Name = "Signature haircut", Code = "HAIR-CUT", DurationMinutes = 45, Price = 650, MembershipPrice = 600 },
                    new SalonService { BranchId = branchId, CategoryId = category.Id, Name = "Blow dry", Code = "BLOW-DRY", DurationMinutes = 30, Price = 450, MembershipPrice = 400 });
            }
            if (!await db.Employees.AnyAsync(x => x.BranchId == branchId))
                db.Employees.AddRange(
                    new Employee { BranchId = branchId, Name = "Sam Rivera", Code = "SAM", Kind = "Provider", Phone = "7000000011", Speciality = "Hair styling", StartMinute = 540, EndMinute = 1200, WorkingDays = "1,2,3,4,5,6,7" },
                    new Employee { BranchId = branchId, Name = "Jordan Morgan", Code = "JORDAN", Kind = "Staff", Phone = "7000000012", Department = "Front desk", WorkingDays = "1,2,3,4,5,6,7" });
            if (!await db.Clients.AnyAsync(x => x.BranchId == branchId))
                db.Clients.Add(new Client { BranchId = branchId, Name = "Maya Shah", Phone = "7000000001", NormalizedPhone = "7000000001", Source = "Walk-in" });
            await db.SaveChangesAsync();
        }

        async Task AddUser(string email, string displayName, string role, Guid[] branchIds, string? username = null, string? seedPassword = null)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = username ?? email, Email = email, DisplayName = displayName, EmailConfirmed = true };
                if (seedPassword is null) Ensure(await users.CreateAsync(user, password));
                else
                {
                    // Explicit user-requested local demo credential. Keep the normal
                    // account/password-change policy; never reset an existing account.
                    user.PasswordHash = users.PasswordHasher.HashPassword(user, seedPassword);
                    Ensure(await users.CreateAsync(user));
                }
            }
            if (!await users.IsInRoleAsync(user, role)) Ensure(await users.AddToRoleAsync(user, role));
            foreach (var branchId in branchIds)
                if (!await db.UserBranches.AnyAsync(x => x.UserId == user.Id && x.BranchId == branchId))
                    db.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branchId });
            await db.SaveChangesAsync();
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
    }
}
