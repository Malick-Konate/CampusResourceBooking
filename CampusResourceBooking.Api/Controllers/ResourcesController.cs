using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ResourcesController : ApiControllerBase
    {
        private readonly IResourceService _resourceService;

        public ResourcesController(IResourceService resourceService)
        {
            _resourceService = resourceService;
        }

        // GET /api/resources?search=hall&category=Event Hall&date=2026-12-05
        [HttpGet]
        [ProducesResponseType(typeof(List<ResourceDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get([FromQuery] string? search, [FromQuery] string? category, [FromQuery] DateOnly? date)
        {
            var resources = await _resourceService.SearchAsync(search, category, date);
            return Ok(resources);
        }

        // GET /api/resources/categories (for the filter dropdown)
        [HttpGet("categories")]
        [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories()
        {
            return Ok(await _resourceService.GetCategoriesAsync());
        }

        // GET /api/resources/5?date=2026-12-05 (availability is included only when a date is given)
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResourceDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id, [FromQuery] DateOnly? date)
        {
            var result = await _resourceService.GetByIdAsync(id, date);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }

        // GET /api/resources/5/availability?date=2026-12-05 (defaults to today, UTC)
        [HttpGet("{id:int}/availability")]
        [ProducesResponseType(typeof(AvailabilityDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetAvailability(int id, [FromQuery] DateOnly? date)
        {
            var day = date ?? DateOnly.FromDateTime(DateTime.UtcNow);

            var result = await _resourceService.GetAvailabilityAsync(id, day);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }
    }
}
