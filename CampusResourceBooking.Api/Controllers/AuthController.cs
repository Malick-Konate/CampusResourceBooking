using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ApiControllerBase
    {
        private readonly IAccountService _accountService;

        public AuthController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        // POST /api/auth/register
        // Creates a Member account. The MVC app forwards the registration form here.
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var result = await _accountService.RegisterAsync(request);
            if (!result.Succeeded) return ErrorResult(result);

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        // POST /api/auth/token
        // Email + password in, JWT out. The MVC app calls this when a user signs in and then
        // sends the token as "Authorization: Bearer ..." on every other request.
        [HttpPost("token")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Token([FromBody] LoginRequest request)
        {
            var result = await _accountService.LoginAsync(request);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }
    }
}
