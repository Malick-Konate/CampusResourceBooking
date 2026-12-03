using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Api.DTOs
{
    public class ResourceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string? ImageUrl { get; set; }
    }

    // Resource + free/busy information for one day (only filled when ?date= is supplied)
    public class ResourceDetailDto : ResourceDto
    {
        public AvailabilityDto? Availability { get; set; }
    }

    // Body for POST /api/admin/resources and PUT /api/admin/resources/{id}
    public class ResourceRequest
    {
        [Required(ErrorMessage = "The resource name is required.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "The name must be between 2 and 150 characters.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "The description cannot exceed 2000 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "The category is required.")]
        [StringLength(80, ErrorMessage = "The category cannot exceed 80 characters.")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "The location is required.")]
        [StringLength(150, ErrorMessage = "The location cannot exceed 150 characters.")]
        public string Location { get; set; } = string.Empty;

        [Range(1, 100000, ErrorMessage = "The capacity must be between 1 and 100000.")]
        public int Capacity { get; set; }

        [StringLength(500, ErrorMessage = "The image URL cannot exceed 500 characters.")]
        [Url(ErrorMessage = "The image URL is not a valid URL.")]
        public string? ImageUrl { get; set; }
    }

    public record TimeSlotDto(DateTime Start, DateTime End);

    public class AvailabilityDto
    {
        public int ResourceId { get; set; }
        public DateOnly Date { get; set; }
        public List<TimeSlotDto> BusySlots { get; set; } = new();
        public List<TimeSlotDto> FreeSlots { get; set; } = new();
    }
}
