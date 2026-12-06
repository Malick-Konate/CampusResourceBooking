using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusResourceBooking.Api.Services
{
    public static class IdentityServiceCollectionExtensions
    {
        // One place that configures Identity, used by Program.cs and by the tests.
        // AddIdentityCore (not AddIdentity) because the API has no cookies or login pages:
        // it checks the password itself and hands out a JWT.
        public static IServiceCollection AddCampusIdentity(this IServiceCollection services)
        {
            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // Defaults also require an uppercase letter, a lowercase letter, a digit and a symbol
                options.Password.RequiredLength = 8;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

            return services;
        }
    }
}
