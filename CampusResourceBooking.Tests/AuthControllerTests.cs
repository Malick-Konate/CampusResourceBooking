using CampusResourceBooking.Api.Controllers;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Tests
{
    public class AuthControllerTests : IDisposable
    {
        private const string Password = IdentityTestHost.StrongPassword;

        private readonly TestDatabase _db = new();
        private readonly IdentityTestHost _host;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _host = new IdentityTestHost(_db);
            _controller = new AuthController(_host.CreateAccountService());
        }

        public void Dispose()
        {
            _host.Dispose();
            _db.Dispose();
        }

        [Fact]
        public async Task Token_WithValidCredentials_Returns200WithTheTokenAndUserDetails()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var result = await _controller.Token(new LoginRequest { Email = "alice@campus.test", Password = Password });

            var ok = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<TokenResponse>(ok.Value);
            Assert.False(string.IsNullOrWhiteSpace(response.Token));
            Assert.Equal("alice@campus.test", response.Email);
            Assert.Contains(Roles.Member, response.Roles);
        }

        [Fact]
        public async Task Token_WithAWrongPassword_Returns401()
        {
            await _host.AddUserAsync("alice@campus.test", Password, Roles.Member);

            var result = await _controller.Token(new LoginRequest { Email = "alice@campus.test", Password = "Wr0ng!Password" });

            var problem = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
        }

        [Fact]
        public async Task Register_WithValidData_Returns201()
        {
            await _host.EnsureRolesAsync();

            var result = await _controller.Register(new RegisterRequest
            {
                FullName = "New Member",
                Email = "new@campus.test",
                Password = Password
            });

            var created = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
            Assert.IsType<UserDto>(created.Value);
        }

        [Fact]
        public async Task Register_WithAnEmailThatExists_Returns409()
        {
            await _host.AddUserAsync("taken@campus.test", Password, Roles.Member);

            var result = await _controller.Register(new RegisterRequest
            {
                FullName = "Someone Else",
                Email = "taken@campus.test",
                Password = Password
            });

            var problem = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
        }
    }
}
