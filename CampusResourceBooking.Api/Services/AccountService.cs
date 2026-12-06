using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CampusResourceBooking.Api.Services
{
    public class AccountService : IAccountService
    {
        private const string BadCredentialsMessage = "Invalid email or password.";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJwtTokenGenerator _tokenGenerator;
        private readonly ILogger<AccountService> _logger;

        public AccountService(
            UserManager<ApplicationUser> userManager,
            IJwtTokenGenerator tokenGenerator,
            ILogger<AccountService> logger)
        {
            _userManager = userManager;
            _tokenGenerator = tokenGenerator;
            _logger = logger;
        }

        public async Task<ServiceResult<UserDto>> RegisterAsync(RegisterRequest request)
        {
            var email = request.Email.Trim();
            var fullName = request.FullName.Trim();

            if (fullName.Length < 2)
                return ServiceResult<UserDto>.Fail(ServiceError.Invalid, "The full name must be at least 2 characters.");

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName
            };

            var created = await _userManager.CreateAsync(user, request.Password);
            if (!created.Succeeded)
                return IdentityFailure<UserDto>(created);

            // Everyone who registers is a Member. Admins are only created by the seeder.
            var roleResult = await _userManager.AddToRoleAsync(user, Roles.Member);
            if (!roleResult.Succeeded)
            {
                // Don't leave a half-created account behind
                await _userManager.DeleteAsync(user);
                _logger.LogError("Registration rolled back: could not assign the Member role");
                return IdentityFailure<UserDto>(roleResult);
            }

            _logger.LogInformation("New member {UserId} registered", user.Id);

            return ServiceResult<UserDto>.Ok(new UserDto
            {
                Id = user.Id,
                Email = email,
                FullName = fullName,
                Roles = new List<string> { Roles.Member }
            });
        }

        public async Task<ServiceResult<TokenResponse>> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());

            // Same message for "unknown email" and "wrong password" so the API doesn't reveal which emails exist
            if (user == null)
            {
                _logger.LogWarning("Sign-in refused: unknown email");
                return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthorized, BadCredentialsMessage);
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                _logger.LogWarning("Sign-in refused for user {UserId}: account is locked out", user.Id);
                return ServiceResult<TokenResponse>.Fail(ServiceError.LockedOut,
                    "Too many failed sign-in attempts. Please try again in a few minutes.");
            }

            if (!await _userManager.CheckPasswordAsync(user, request.Password))
            {
                // Counts the failure and locks the account after too many of them
                await _userManager.AccessFailedAsync(user);
                _logger.LogWarning("Sign-in refused for user {UserId}: wrong password", user.Id);
                return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthorized, BadCredentialsMessage);
            }

            await _userManager.ResetAccessFailedCountAsync(user);

            var roles = (await _userManager.GetRolesAsync(user)).ToList();
            if (roles.Count == 0)
            {
                _logger.LogWarning("Sign-in refused for user {UserId}: the account has no role", user.Id);
                return ServiceResult<TokenResponse>.Fail(ServiceError.Forbidden,
                    "Your account has no role. Please contact an administrator.");
            }

            // An Admin can do everything a Member can
            if (roles.Contains(Roles.Admin) && !roles.Contains(Roles.Member))
                roles.Add(Roles.Member);

            var email = user.Email ?? string.Empty;
            var fullName = string.IsNullOrWhiteSpace(user.FullName) ? email : user.FullName;

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(AuthClaims.UserId, user.Id),
                new Claim(AuthClaims.Email, email),
                new Claim(AuthClaims.Name, fullName)
            };
            foreach (var role in roles)
            {
                claims.Add(new Claim(AuthClaims.Role, role));
            }

            var token = _tokenGenerator.GenerateToken(claims);

            _logger.LogInformation("JWT issued for user {UserId} with roles {Roles}", user.Id, string.Join(",", roles));

            return ServiceResult<TokenResponse>.Ok(new TokenResponse
            {
                Token = token.Token,
                ExpiresAt = token.ExpiresAt,
                UserId = user.Id,
                Email = email,
                FullName = fullName,
                Roles = roles
            });
        }

        // Turns Identity's error list into one readable message
        private static ServiceResult<T> IdentityFailure<T>(IdentityResult result)
        {
            if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                                       or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return ServiceResult<T>.Fail(ServiceError.Conflict, "An account with this email already exists.");
            }

            return ServiceResult<T>.Fail(ServiceError.Invalid,
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
