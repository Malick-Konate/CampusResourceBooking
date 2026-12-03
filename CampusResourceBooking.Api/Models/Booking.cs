namespace CampusResourceBooking.Api.Models
{
    public class Booking
    {
        public int Id { get; set; }

        public int ResourceId { get; set; }

        public Resource? Resource { get; set; }

        // The MVC app owns the Identity store, so we keep the user id from the JWT
        // plus a snapshot of the name/email for admin screens and the calendar.
        public string UserId { get; set; } = string.Empty;

        public string UserEmail { get; set; } = string.Empty;

        public string UserFullName { get; set; } = string.Empty;

        // All times are UTC
        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public string? ReviewedBy { get; set; }

        public string? RejectionReason { get; set; }

        public DateTime? CancelledAt { get; set; }
    }
}
