using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        public const string ClientKeyHeader = "X-Api-Key";

        private readonly IJwtTokenGenerator _tokenGenerator;
        private readonly IConfiguration _config;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IJwtTokenGenerator tokenGenerator, IConfiguration config, ILogger<AuthController> logger)
        {
            _tokenGenerator = tokenGenerator;
            _config = config;
            _logger = logger;
        }

        // Trusted endpoint used by the MVC app. ASP.NET Identity (in the MVC app) has already
        // authenticated the user; the MVC app proves who it is with the shared client key and
        // asks the API for a JWT carrying that user's id and roles.
        [HttpPost("token")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Token([FromBody] TokenRequest request)
        {
            var expectedKey = _config["Auth:ClientKey"];
            Request.Headers.TryGetValue(ClientKeyHeader, out var providedKey);

            if (string.IsNullOrEmpty(expectedKey) || !KeysMatch(expectedKey, providedKey.ToString()))
            {
                _logger.LogWarning("Token request rejected: missing or invalid client key");
                return Unauthorized();
            }

            // Only accept the roles the system knows about (case-insensitive), normalised to their canonical spelling
            var roles = new List<string>();
            foreach (var role in request.Roles)
            {
                var canonical = Roles.All.FirstOrDefault(r => r.Equals(role?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (canonical == null)
                    return Problem(
                        detail: $"Unknown role '{role}'. Valid roles are: {string.Join(", ", Roles.All)}.",
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Invalid role");

                if (!roles.Contains(canonical)) roles.Add(canonical);
            }

            // An Admin can do everything a Member can
            if (roles.Contains(Roles.Admin) && !roles.Contains(Roles.Member))
                roles.Add(Roles.Member);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, request.UserId),
                new Claim(AuthClaims.UserId, request.UserId),
                new Claim(AuthClaims.Email, request.Email),
                new Claim(AuthClaims.Name, string.IsNullOrWhiteSpace(request.FullName) ? request.Email : request.FullName)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(AuthClaims.Role, role));
            }

            var result = _tokenGenerator.GenerateToken(claims);

            _logger.LogInformation("JWT issued for user {UserId} with roles {Roles}", request.UserId, string.Join(",", roles));

            return Ok(new TokenResponse { Token = result.Token, ExpiresAt = result.ExpiresAt });
        }

        // Constant-time comparison so the key can't be guessed through response timing
        private static bool KeysMatch(string expected, string provided)
        {
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(provided));
        }
    }
}
