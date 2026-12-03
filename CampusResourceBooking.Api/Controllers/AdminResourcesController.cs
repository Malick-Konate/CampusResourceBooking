using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    [ApiController]
    [Route("api/admin/resources")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminResourcesController : ApiControllerBase
    {
        private readonly IResourceService _resourceService;

        public AdminResourcesController(IResourceService resourceService)
        {
            _resourceService = resourceService;
        }

        // POST /api/admin/resources
        [HttpPost]
        [ProducesResponseType(typeof(ResourceDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] ResourceRequest request)
        {
            var resource = await _resourceService.CreateAsync(request);

            return CreatedAtAction(nameof(ResourcesController.GetById), "Resources", new { id = resource.Id }, resource);
        }

        // PUT /api/admin/resources/5
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ResourceDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(int id, [FromBody] ResourceRequest request)
        {
            var result = await _resourceService.UpdateAsync(id, request);
            if (!result.Succeeded) return ErrorResult(result);

            return Ok(result.Value);
        }

        // DELETE /api/admin/resources/5
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _resourceService.DeleteAsync(id);
            if (!result.Succeeded) return ErrorResult(result);

            return NoContent();
        }
    }
}
