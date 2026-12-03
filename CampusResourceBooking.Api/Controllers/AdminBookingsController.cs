using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/admin/bookings")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminBookingsController : ApiControllerBase
    {
        private readonly IBookingService _bookingService;

        public AdminBookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        // GET /api/admin/bookings?status=Pending&resourceId=3
        [HttpGet]
        [ProducesResponseType(typeof(List<BookingDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] BookingStatus? status, [FromQuery] int? resourceId)
        {
            return Ok(await _bookingService.GetAllAsync(status, resourceId));
        }

        // POST /api/admin/bookings/12/approve
        [HttpPost("{id:int}/approve")]
        [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Approve(int id)
        {
            var admin = GetCurrentUser();
            if (admin == null) return Unauthorized();

            var result = await _bookingService.ApproveAsync(id, admin);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }

        // POST /api/admin/bookings/12/reject   (body is optional: { "reason": "..." })
        [HttpPost("{id:int}/reject")]
        [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectBookingRequest? request)
        {
            var admin = GetCurrentUser();
            if (admin == null) return Unauthorized();

            var result = await _bookingService.RejectAsync(id, admin, request?.Reason);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }
    }
}
