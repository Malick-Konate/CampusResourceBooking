using CampusResourceBooking.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusResourceBooking.Web.Data;
public static class IdentitySeeder
{
    public static readonly string[] ReservedEmails = ["admin@campus.test", "alice@campus.test", "bob@campus.test", "chloe@campus.test"];
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[]
        {
            "Member",
            "Admin"
        }

        )
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        if (!config.GetValue<bool>("DemoUsers:Enabled"))
            return;
        var names = new[]
        {
            "Campus Admin",
            "Alice Tremblay",
            "Bob Gagnon",
            "Chloe Roy"
        };
        for (var i = 0; i < ReservedEmails.Length; i++)
        {
            var email = ReservedEmails[i];
            var id = $"a1000000-0000-0000-0000-{i + 1:D12}";
            var user = await users.FindByIdAsync(id);
            var existing = await users.FindByEmailAsync(email);
            if (existing != null && existing.Id != id)
                throw new InvalidOperationException("Demo account email has an unexpected ID.");
            if (user == null)
            {
                var password = config[i == 0 ? "DemoUsers:AdminPassword" : "DemoUsers:Password"];
                if (string.IsNullOrWhiteSpace(password))
                    throw new InvalidOperationException("Configure demo account passwords outside source control.");
                user = new ApplicationUser
                {
                    Id = id,
                    UserName = email,
                    Email = email,
                    FullName = names[i],
                    EmailConfirmed = true,
                    LockoutEnabled = true
                };
                Check(await users.CreateAsync(user, password));
            }

            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Demo account ID has an unexpected email.");
            if (!await users.IsInRoleAsync(user, "Member"))
                Check(await users.AddToRoleAsync(user, "Member"));
            if (i == 0 && !await users.IsInRoleAsync(user, "Admin"))
                Check(await users.AddToRoleAsync(user, "Admin"));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
