using CampusResourceBooking.Api.Controllers;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;

namespace CampusResourceBooking.Api.Tests
{
    public class AuthTests
    {
        private const string ClientKey = "test-client-key";

        private static IConfiguration CreateConfig() => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-that-is-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpiryMinutes"] = "30",
                ["Auth:ClientKey"] = ClientKey
            })
            .Build();

        private static AuthController CreateController(IConfiguration config, string? clientKey)
        {
            var controller = new AuthController(new JwtTokenGenerator(config), config, NullLogger<AuthController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };

            if (clientKey != null)
                controller.Request.Headers[AuthController.ClientKeyHeader] = clientKey;

            return controller;
        }

        private static TokenRequest NewRequest(params string[] roles) => new()
        {
            UserId = "user-1",
            Email = "user@campus.test",
            FullName = "Test User",
            Roles = roles.ToList()
        };

        [Fact]
        public void Token_WithoutTheClientKey_ReturnsUnauthorized()
        {
            var controller = CreateController(CreateConfig(), clientKey: null);

            var result = controller.Token(NewRequest("Member"));

            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public void Token_WithAWrongClientKey_ReturnsUnauthorized()
        {
            var controller = CreateController(CreateConfig(), clientKey: "wrong-key");

            var result = controller.Token(NewRequest("Member"));

            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public void Token_WithAnUnknownRole_ReturnsBadRequestProblem()
        {
            var controller = CreateController(CreateConfig(), ClientKey);

            var result = controller.Token(NewRequest("SuperUser"));

            var problem = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        }

        [Fact]
        public async Task Token_ForAnAdmin_IssuesATokenThatValidatesAndCarriesBothRoles()
        {
            var config = CreateConfig();
            var controller = CreateController(config, ClientKey);

            var result = controller.Token(NewRequest("admin"));

            var ok = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<TokenResponse>(ok.Value);
            Assert.True(response.ExpiresAt > DateTime.UtcNow);

            // Validate with the exact same rules the API uses for incoming requests
            var validation = await new JsonWebTokenHandler()
                .ValidateTokenAsync(response.Token, JwtSettings.CreateValidationParameters(config));

            Assert.True(validation.IsValid);

            var principal = new ClaimsPrincipal(validation.ClaimsIdentity);
            Assert.True(principal.IsInRole(Roles.Admin));
            Assert.True(principal.IsInRole(Roles.Member)); // an admin is also a member
            Assert.Equal("user-1", principal.FindFirst(AuthClaims.UserId)?.Value);
            Assert.Equal("Test User", principal.FindFirst(AuthClaims.Name)?.Value);
        }

        [Fact]
        public async Task Token_ForAMember_DoesNotCarryTheAdminRole()
        {
            var config = CreateConfig();
            var controller = CreateController(config, ClientKey);

            var ok = Assert.IsType<OkObjectResult>(controller.Token(NewRequest("Member")));
            var response = Assert.IsType<TokenResponse>(ok.Value);

            var validation = await new JsonWebTokenHandler()
                .ValidateTokenAsync(response.Token, JwtSettings.CreateValidationParameters(config));

            var principal = new ClaimsPrincipal(validation.ClaimsIdentity);
            Assert.True(principal.IsInRole(Roles.Member));
            Assert.False(principal.IsInRole(Roles.Admin));
        }

        [Fact]
        public async Task Token_SignedWithADifferentKey_FailsValidation()
        {
            var config = CreateConfig();
            var controller = CreateController(config, ClientKey);
            var ok = Assert.IsType<OkObjectResult>(controller.Token(NewRequest("Member")));
            var response = Assert.IsType<TokenResponse>(ok.Value);

            var otherConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "a-completely-different-signing-key-also-32-bytes",
                    ["Jwt:Issuer"] = "test-issuer",
                    ["Jwt:Audience"] = "test-audience"
                })
                .Build();

            var validation = await new JsonWebTokenHandler()
                .ValidateTokenAsync(response.Token, JwtSettings.CreateValidationParameters(otherConfig));

            Assert.False(validation.IsValid);
        }
    }
}
