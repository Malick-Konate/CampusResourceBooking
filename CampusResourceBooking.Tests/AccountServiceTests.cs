using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;

namespace CampusResourceBooking.Api.Tests
{
    public class AccountServiceTests : IDisposable
    {
        private const string Password = IdentityTestHost.StrongPassword;

        private readonly TestDatabase _db = new();
        private readonly IdentityTestHost _host;
        private readonly AccountService _service;

        public AccountServiceTests()
        {
            _host = new IdentityTestHost(_db);
            _service = _host.CreateAccountService();
        }

        public void Dispose()
        {
            _host.Dispose();
            _db.Dispose();
        }

        private static RegisterRequest Register(string email = "new.member@campus.test", string password = Password)
            => new() { FullName = "New Member", Email = email, Password = password };

        private static LoginRequest Login(string email, string password)
            => new() { Email = email, Password = password };

        // ------------------------------------------------------------ Register

        [Fact]
        public async Task Register_WithValidData_CreatesAMemberAccount()
        {
            await _host.EnsureRolesAsync();

            var result = await _service.RegisterAsync(Register());

            Assert.True(result.Succeeded);
            Assert.Equal(new[] { Roles.Member }, result.Value!.Roles);

            var user = await _host.UserManager.FindByEmailAsync("new.member@campus.test");
            Assert.NotNull(user);
            Assert.Equal("New Member", user!.FullName);
            Assert.True(await _host.UserManager.IsInRoleAsync(user, Roles.Member));
            Assert.False(await _host.UserManager.IsInRoleAsync(user, Roles.Admin));
        }

        [Fact]
        public async Task Register_StoresAHashedPassword_NotThePlainText()
        {
            await _host.EnsureRolesAsync();

            await _service.RegisterAsync(Register());

            var user = await _host.UserManager.FindByEmailAsync("new.member@campus.test");
            Assert.NotNull(user!.PasswordHash);
            Assert.DoesNotContain(Password, user.PasswordHash);
        }

        [Fact]
        public async Task Register_WithAnEmailThatIsAlreadyUsed_ReturnsConflict_EvenWithDifferentCasing()
        {
            await _host.EnsureRolesAsync();
            await _service.RegisterAsync(Register("dup@campus.test"));

            var again = await _service.RegisterAsync(Register("DUP@Campus.test"));

            Assert.Equal(ServiceError.Conflict, again.Error);
        }

        [Fact]
        public async Task Register_WithAWeakPassword_ReturnsInvalid_AndCreatesNoAccount()
        {
            await _host.EnsureRolesAsync();

            var result = await _service.RegisterAsync(Register(password: "password"));

            Assert.Equal(ServiceError.Invalid, result.Error);
            Assert.Null(await _host.UserManager.FindByEmailAsync("new.member@campus.test"));
        }

        // ------------------------------------------------------------ Login

        [Fact]
        public async Task Login_WithCorrectCredentials_ReturnsATokenThatTheApiAcceptsAndCarriesTheMemberRole()
        {
            var user = await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var result = await _service.LoginAsync(Login("alice@campus.test", Password));

            Assert.True(result.Succeeded);
            Assert.Equal(user.Id, result.Value!.UserId);
            Assert.True(result.Value.ExpiresAt > DateTime.UtcNow);

            // Validate with the exact same rules the API uses for incoming requests
            var validation = await new JsonWebTokenHandler()
                .ValidateTokenAsync(result.Value.Token, JwtSettings.CreateValidationParameters(_host.Config));

            Assert.True(validation.IsValid);

            var principal = new ClaimsPrincipal(validation.ClaimsIdentity);
            Assert.True(principal.IsInRole(Roles.Member));
            Assert.False(principal.IsInRole(Roles.Admin));
            Assert.Equal(user.Id, principal.FindFirst(AuthClaims.UserId)?.Value);
            Assert.Equal("alice@campus.test", principal.FindFirst(AuthClaims.Email)?.Value);
            Assert.Equal("Test alice@campus.test", principal.FindFirst(AuthClaims.Name)?.Value);
        }

        [Fact]
        public async Task Login_ForAnAdmin_AlsoCarriesTheMemberRole()
        {
            await _host.AddUserAsync("admin@campus.test", Password, Roles.Admin);

            var result = await _service.LoginAsync(Login("admin@campus.test", Password));

            Assert.True(result.Succeeded);
            Assert.Contains(Roles.Admin, result.Value!.Roles);
            Assert.Contains(Roles.Member, result.Value.Roles);
        }

        [Fact]
        public async Task Login_IsCaseInsensitiveOnTheEmail()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var result = await _service.LoginAsync(Login("ALICE@campus.test", Password));

            Assert.True(result.Succeeded);
        }

        [Fact]
        public async Task Login_WithAWrongPassword_ReturnsUnauthorized()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var result = await _service.LoginAsync(Login("alice@campus.test", "Wr0ng!Password"));

            Assert.Equal(ServiceError.Unauthorized, result.Error);
        }

        [Fact]
        public async Task Login_WithAnUnknownEmail_ReturnsTheSameMessageAsAWrongPassword()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var unknown = await _service.LoginAsync(Login("nobody@campus.test", Password));
            var wrongPassword = await _service.LoginAsync(Login("alice@campus.test", "Wr0ng!Password"));

            Assert.Equal(ServiceError.Unauthorized, unknown.Error);
            Assert.Equal(wrongPassword.Message, unknown.Message);
        }

        [Fact]
        public async Task Login_LocksTheAccountAfterFiveFailedAttempts_EvenForTheCorrectPassword()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            for (var attempt = 0; attempt < 5; attempt++)
            {
                var failed = await _service.LoginAsync(Login("alice@campus.test", "Wr0ng!Password"));
                Assert.Equal(ServiceError.Unauthorized, failed.Error);
            }

            var locked = await _service.LoginAsync(Login("alice@campus.test", Password));

            Assert.Equal(ServiceError.LockedOut, locked.Error);
        }

        [Fact]
        public async Task Login_ForAnAccountWithoutARole_ReturnsForbidden()
        {
            await _host.AddUserAsync("norole@campus.test", Password);

            var result = await _service.LoginAsync(Login("norole@campus.test", Password));

            Assert.Equal(ServiceError.Forbidden, result.Error);
        }

        [Fact]
        public async Task Token_ValidatedWithADifferentSigningKey_IsRejected()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);
            var result = await _service.LoginAsync(Login("alice@campus.test", Password));

            using var otherHost = new IdentityTestHost(_db, new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "a-completely-different-signing-key-also-32-bytes"
            });

            var validation = await new JsonWebTokenHandler()
                .ValidateTokenAsync(result.Value!.Token, JwtSettings.CreateValidationParameters(otherHost.Config));

            Assert.False(validation.IsValid);
        }
    }
}
