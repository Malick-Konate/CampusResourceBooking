using System.Security.Claims;

namespace CampusResourceBooking.Api.Models
{
    public record JwtTokenResult(string Token, DateTime ExpiresAt);

    public interface IJwtTokenGenerator
    {
        // Takes the user's claims (userId, email, name, roles...) and returns the signed token
        JwtTokenResult GenerateToken(IEnumerable<Claim> claims);
    }
}
