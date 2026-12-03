using CampusResourceBooking.Api.Models;
using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Api.DTOs
{
    public class CreateBookingRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "A valid resource is required.")]
        public int ResourceId { get; set; }

        // ISO 8601, interpreted as UTC when no offset is given
        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        [StringLength(500, ErrorMessage = "The notes cannot exceed 500 characters.")]
        public string? Notes { get; set; }
    }

    public class RejectBookingRequest
    {
        [StringLength(500, ErrorMessage = "The reason cannot exceed 500 characters.")]
        public string? Reason { get; set; }
    }

    public class BookingDto
    {
        public int Id { get; set; }
        public int ResourceId { get; set; }
        public string ResourceName { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public BookingStatus Status { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewedBy { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime? CancelledAt { get; set; }
    }

    public class CalendarEventDto
    {
        public int BookingId { get; set; }
        public int ResourceId { get; set; }
        public string ResourceName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public BookingStatus Status { get; set; }
    }
}
