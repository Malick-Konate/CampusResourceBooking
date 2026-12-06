using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Api.DTOs
{
    // POST /api/auth/register
    public class RegisterRequest
    {
        [Required(ErrorMessage = "The full name is required.")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "The full name must be between 2 and 200 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "The email is required.")]
        [EmailAddress(ErrorMessage = "The email is not valid.")]
        [StringLength(256, ErrorMessage = "The email cannot exceed 256 characters.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "The password is required.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "The password must be between 8 and 128 characters.")]
        public string Password { get; set; } = string.Empty;
    }

    // POST /api/auth/token
    public class LoginRequest
    {
        [Required(ErrorMessage = "The email is required.")]
        [EmailAddress(ErrorMessage = "The email is not valid.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "The password is required.")]
        [StringLength(128)]
        public string Password { get; set; } = string.Empty;
    }

    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
    }

    // The JWT plus the user's details, so the MVC app can show the name and roles
    // without having to decode the token itself.
    public class TokenResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
    }
}
