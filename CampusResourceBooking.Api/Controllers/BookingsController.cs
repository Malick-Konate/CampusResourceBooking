using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = Roles.MemberOrAdmin)]
    public class BookingsController : ApiControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        // POST /api/bookings
        [HttpPost]
        [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Create([FromBody] CreateBookingRequest request)
        {
            var user = GetCurrentUser();
            if (user == null) return Unauthorized();

            var result = await _bookingService.CreateAsync(user, request);
            if (!result.Succeeded) return ErrorResult(result);

            return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
        }

        // GET /api/bookings/mine?status=Pending
        [HttpGet("mine")]
        [ProducesResponseType(typeof(List<BookingDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Mine([FromQuery] BookingStatus? status)
        {
            var user = GetCurrentUser();
            if (user == null) return Unauthorized();

            return Ok(await _bookingService.GetMineAsync(user.UserId, status));
        }

        // GET /api/bookings/12 (owner, or an admin)
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var user = GetCurrentUser();
            if (user == null) return Unauthorized();

            var result = await _bookingService.GetByIdAsync(id, user.UserId, User.IsInRole(Roles.Admin));
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }

        // DELETE /api/bookings/12 (owner only; approved bookings need 24h notice)
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Cancel(int id)
        {
            var user = GetCurrentUser();
            if (user == null) return Unauthorized();

            var result = await _bookingService.CancelAsync(id, user.UserId);
            if (!result.Succeeded) return ErrorResult(result);

            return NoContent();
        }
    }
}
