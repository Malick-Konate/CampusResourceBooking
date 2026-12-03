using CampusResourceBooking.Api.Models;
using System.Security.Claims;

namespace CampusResourceBooking.Api.Services
{
    // The caller, as described by the claims in their JWT
    public sealed record CurrentUser(string UserId, string Email, string FullName);

    public static class ClaimsPrincipalExtensions
    {
        public static CurrentUser? ToCurrentUser(this ClaimsPrincipal principal)
        {
            var userId = principal.FindFirst(AuthClaims.UserId)?.Value;
            if (string.IsNullOrWhiteSpace(userId)) return null;

            var email = principal.FindFirst(AuthClaims.Email)?.Value ?? string.Empty;
            var name = principal.FindFirst(AuthClaims.Name)?.Value ?? email;

            return new CurrentUser(userId, email, name);
        }
    }
}
