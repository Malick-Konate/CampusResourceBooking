using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/admin/calendar")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminCalendarController : ApiControllerBase
    {
        private readonly IBookingService _bookingService;

        public AdminCalendarController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        // GET /api/admin/calendar?from=2026-12-01&to=2027-01-01
        // 'from' is inclusive, 'to' is exclusive. Defaults to the current month. Max range: 62 days.
        [HttpGet]
        [ProducesResponseType(typeof(List<CalendarEventDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Get([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var result = await _bookingService.GetCalendarAsync(from, to);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }
    }
}
