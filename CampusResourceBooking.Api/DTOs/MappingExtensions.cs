using CampusResourceBooking.Api.Models;

namespace CampusResourceBooking.Api.DTOs
{
    public static class MappingExtensions
    {
        public static ResourceDto ToDto(this Resource resource)
        {
            return new ResourceDto
            {
                Id = resource.Id,
                Name = resource.Name,
                Description = resource.Description,
                Category = resource.Category,
                Location = resource.Location,
                Capacity = resource.Capacity,
                ImageUrl = resource.ImageUrl
            };
        }

        public static ResourceDetailDto ToDetailDto(this Resource resource, AvailabilityDto? availability)
        {
            return new ResourceDetailDto
            {
                Id = resource.Id,
                Name = resource.Name,
                Description = resource.Description,
                Category = resource.Category,
                Location = resource.Location,
                Capacity = resource.Capacity,
                ImageUrl = resource.ImageUrl,
                Availability = availability
            };
        }

        public static BookingDto ToDto(this Booking booking, string? resourceName = null)
        {
            return new BookingDto
            {
                Id = booking.Id,
                ResourceId = booking.ResourceId,
                ResourceName = resourceName ?? booking.Resource?.Name ?? string.Empty,
                UserId = booking.UserId,
                UserEmail = booking.UserEmail,
                UserFullName = booking.UserFullName,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                Status = booking.Status,
                Notes = booking.Notes,
                CreatedAt = booking.CreatedAt,
                ReviewedAt = booking.ReviewedAt,
                ReviewedBy = booking.ReviewedBy,
                RejectionReason = booking.RejectionReason,
                CancelledAt = booking.CancelledAt
            };
        }

        public static CalendarEventDto ToCalendarEvent(this Booking booking)
        {
            var resourceName = booking.Resource?.Name ?? string.Empty;
            return new CalendarEventDto
            {
                BookingId = booking.Id,
                ResourceId = booking.ResourceId,
                ResourceName = resourceName,
                Title = $"{resourceName} - {booking.UserFullName}",
                Start = booking.StartTime,
                End = booking.EndTime,
                Status = booking.Status
            };
        }
    }
}
