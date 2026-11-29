using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Cinema.Identity.Data;

internal static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, bool isNewDatabase)
    {
        var admin = services.GetRequiredService<IOptions<DefaultAdminOptions>>().Value;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(role)), $"create role '{role}'");
            }
        }

        var user = await userManager.FindByEmailAsync(admin.Email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = admin.Id,
                UserName = admin.Email,
                Email = admin.Email,
                EmailConfirmed = true,
                Profile = new UserIdentity
                {
                    UserId = admin.Id,
                    DisplayName = admin.DisplayName,
                    FirstName = admin.FirstName,
                    LastName = admin.LastName,
                    CreatedBy = admin.Id,
                    CreatedDateTime = DateTime.UtcNow,
                },
            };
            EnsureSucceeded(await userManager.CreateAsync(user, admin.Password), $"create the default admin '{admin.Email}'");
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, AppRoles.Admin), $"add '{admin.Email}' to the {AppRoles.Admin} role");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Could not {action}: {result.ErrorMessage()}");
        }
    }
}
