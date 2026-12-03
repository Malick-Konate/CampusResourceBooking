namespace CampusResourceBooking.Api.Models
{
    // Claim names written into (and read back from) the JWT
    public static class AuthClaims
    {
        public const string UserId = "userId";
        public const string Email = "email";
        public const string Name = "name";
        public const string Role = "role";
    }
}
