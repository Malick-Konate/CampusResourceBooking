using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusResourceBooking.Api.Data
{
    // Creates the Member and Admin roles and, only when a password is configured, the demo accounts.
    //
    //   Seed:AdminPassword        -> creates the admin (Seed:AdminEmail, default admin@campus.test)
    //   Seed:DemoMemberPassword   -> creates alice, bob and chloe
    //
    // Passwords come from user-secrets or environment variables (Seed__AdminPassword), never from source control.
    // Leave both unset on Azure and create the real admin with a strong password of your own.
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    Check(await roleManager.CreateAsync(new IdentityRole(role)), $"create role {role}");
            }

            var adminPassword = config["Seed:AdminPassword"];
            if (!string.IsNullOrWhiteSpace(adminPassword))
            {
                var adminEmail = config["Seed:AdminEmail"];
                var admin = string.IsNullOrWhiteSpace(adminEmail)
                    ? SeedUsers.Admin
                    : SeedUsers.Admin with { Email = adminEmail.Trim() };

                await EnsureUserAsync(userManager, logger, admin, adminPassword, new[] { Roles.Member, Roles.Admin });
            }
            else
            {
                logger.LogInformation("Seed:AdminPassword is not set: no admin account was created.");
            }

            var memberPassword = config["Seed:DemoMemberPassword"];
            if (!string.IsNullOrWhiteSpace(memberPassword))
            {
                foreach (var member in SeedUsers.All.Where(u => u.Role == Roles.Member))
                {
                    await EnsureUserAsync(userManager, logger, member, memberPassword, new[] { Roles.Member });
                }
            }
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            ILogger logger,
            SeedUser seed,
            string password,
            string[] roles)
        {
            var user = await userManager.FindByIdAsync(seed.Id);

            if (user == null)
            {
                // An account with this email already exists under a different id (for example someone
                // registered it by hand): leave it alone instead of changing its roles.
                if (await userManager.FindByEmailAsync(seed.Email) != null)
                {
                    logger.LogWarning("Seed account {Email} was skipped: the email is already used by another account", seed.Email);
                    return;
                }

                user = new ApplicationUser
                {
                    Id = seed.Id,
                    UserName = seed.Email,
                    Email = seed.Email,
                    EmailConfirmed = true,
                    FullName = seed.FullName
                };

                Check(await userManager.CreateAsync(user, password), $"create seed account {seed.Email}");
                logger.LogInformation("Seed account {Email} created", seed.Email);
            }

            foreach (var role in roles)
            {
                if (!await userManager.IsInRoleAsync(user, role))
                    Check(await userManager.AddToRoleAsync(user, role), $"add {seed.Email} to {role}");
            }
        }

        private static void Check(IdentityResult result, string action)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }
}
