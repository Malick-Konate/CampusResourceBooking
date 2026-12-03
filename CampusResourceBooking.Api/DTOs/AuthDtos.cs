using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Api.DTOs
{
    // Sent by the MVC app (after ASP.NET Identity has signed the user in) to get a JWT
    public class TokenRequest
    {
        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [StringLength(200)]
        public string? FullName { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one role (Member or Admin) is required.")]
        public List<string> Roles { get; set; } = new();
    }

    public class TokenResponse
    {
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }
}
