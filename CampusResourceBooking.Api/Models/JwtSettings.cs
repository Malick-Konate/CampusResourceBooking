using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace CampusResourceBooking.Api.Models
{
    // Single place that builds the token validation rules (used by Program.cs and the tests)
    public static class JwtSettings
    {
        public static TokenValidationParameters CreateValidationParameters(IConfiguration config)
        {
            return new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = config["Jwt:Issuer"],
                ValidAudience = config["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),

                // Claims are kept with their short names (no long-URI mapping), so tell
                // ASP.NET which ones hold the user name and the roles. Without this,
                // [Authorize(Roles = "Admin")] would never match.
                NameClaimType = AuthClaims.Name,
                RoleClaimType = AuthClaims.Role,
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        }
    }
}
