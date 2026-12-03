using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Api.Services
{
    public class ResourceService : IResourceService
    {
        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ResourceService> _logger;

        public ResourceService(ApplicationDbContext context, TimeProvider timeProvider, ILogger<ResourceService> logger)
        {
            _context = context;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        public async Task<List<ResourceDto>> SearchAsync(string? search, string? category, DateOnly? date)
        {
            var query = _context.Resources.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(r => r.Name.ToLower().Contains(term) || r.Description.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var cat = category.Trim();
                query = query.Where(r => r.Category.ToLower() == cat.ToLower());
            }

            var resources = await query.OrderBy(r => r.Name).ToListAsync();

            if (date.HasValue && resources.Count > 0)
            {
                // One query for all approved bookings touching that day, then filter in memory
                var (dayStart, dayEnd) = AvailabilityCalculator.DayBounds(date.Value);
                var ids = resources.Select(r => r.Id).ToList();

                var bookings = await _context.Bookings
                    .AsNoTracking()
                    .Where(b => ids.Contains(b.ResourceId) &&
                                b.Status == BookingStatus.Approved &&
                                b.StartTime < dayEnd &&
                                b.EndTime > dayStart)
                    .ToListAsync();

                var byResource = bookings.ToLookup(b => b.ResourceId);

                resources = resources
                    .Where(r => AvailabilityCalculator.IsAvailable(date.Value, byResource[r.Id]))
                    .ToList();
            }

            return resources.Select(r => r.ToDto()).ToList();
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            return await _context.Resources
                .AsNoTracking()
                .Select(r => r.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();
        }

        public async Task<ServiceResult<ResourceDetailDto>> GetByIdAsync(int id, DateOnly? date)
        {
            var resource = await _context.Resources.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (resource == null)
                return ServiceResult<ResourceDetailDto>.Fail(ServiceError.NotFound, $"Resource {id} was not found.");

            AvailabilityDto? availability = null;
            if (date.HasValue)
                availability = await BuildAvailabilityAsync(resource.Id, date.Value);

            return ServiceResult<ResourceDetailDto>.Ok(resource.ToDetailDto(availability));
        }

        public async Task<ServiceResult<AvailabilityDto>> GetAvailabilityAsync(int id, DateOnly date)
        {
            var exists = await _context.Resources.AsNoTracking().AnyAsync(r => r.Id == id);
            if (!exists)
                return ServiceResult<AvailabilityDto>.Fail(ServiceError.NotFound, $"Resource {id} was not found.");

            return ServiceResult<AvailabilityDto>.Ok(await BuildAvailabilityAsync(id, date));
        }

        public async Task<ResourceDto> CreateAsync(ResourceRequest request)
        {
            var resource = new Resource
            {
                Name = request.Name.Trim(),
                Description = request.Description?.Trim() ?? string.Empty,
                Category = request.Category.Trim(),
                Location = request.Location.Trim(),
                Capacity = request.Capacity,
                ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
                CreatedAt = UtcNow
            };

            _context.Resources.Add(resource);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Resource {ResourceId} '{ResourceName}' created", resource.Id, resource.Name);

            return resource.ToDto();
        }

        public async Task<ServiceResult<ResourceDto>> UpdateAsync(int id, ResourceRequest request)
        {
            var resource = await _context.Resources.FirstOrDefaultAsync(r => r.Id == id);
            if (resource == null)
                return ServiceResult<ResourceDto>.Fail(ServiceError.NotFound, $"Resource {id} was not found.");

            resource.Name = request.Name.Trim();
            resource.Description = request.Description?.Trim() ?? string.Empty;
            resource.Category = request.Category.Trim();
            resource.Location = request.Location.Trim();
            resource.Capacity = request.Capacity;
            resource.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();

            await _context.SaveChangesAsync();

            _logger.LogInformation("Resource {ResourceId} updated", resource.Id);

            return ServiceResult<ResourceDto>.Ok(resource.ToDto());
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            var resource = await _context.Resources.FirstOrDefaultAsync(r => r.Id == id);
            if (resource == null)
                return ServiceResult.Fail(ServiceError.NotFound, $"Resource {id} was not found.");

            // Don't silently destroy upcoming reservations: the admin must reject/cancel them first.
            // Finished or cancelled bookings are history and are deleted along with the resource.
            var now = UtcNow;
            var hasActiveBookings = await _context.Bookings.AnyAsync(b =>
                b.ResourceId == id &&
                (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved) &&
                b.EndTime > now);

            if (hasActiveBookings)
                return ServiceResult.Fail(ServiceError.Conflict,
                    "This resource still has pending or approved upcoming bookings. Reject or cancel them before deleting it.");

            _context.Resources.Remove(resource);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Resource {ResourceId} deleted", id);

            return ServiceResult.Ok();
        }

        private async Task<AvailabilityDto> BuildAvailabilityAsync(int resourceId, DateOnly date)
        {
            var (dayStart, dayEnd) = AvailabilityCalculator.DayBounds(date);

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.ResourceId == resourceId &&
                            b.Status == BookingStatus.Approved &&
                            b.StartTime < dayEnd &&
                            b.EndTime > dayStart)
                .ToListAsync();

            return AvailabilityCalculator.Calculate(resourceId, date, bookings);
        }
    }
}
