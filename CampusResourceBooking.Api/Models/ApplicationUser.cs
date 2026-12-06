using Microsoft.AspNetCore.Identity;

namespace CampusResourceBooking.Api.Models
{
    // The API now owns the user accounts (ASP.NET Identity). Email, password hash, lockout
    // and roles come from IdentityUser; we only add the display name.
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
