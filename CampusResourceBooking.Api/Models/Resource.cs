namespace CampusResourceBooking.Api.Models
{
    public class Resource
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // e.g. Auditorium, Seminar Room, Event Hall...
        public string Category { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; }

        // Concurrency token: bumped every time a booking on this resource is approved.
        // If two admins approve overlapping bookings at the same moment, the second
        // SaveChanges fails with DbUpdateConcurrencyException instead of double-booking.
        public int ApprovalVersion { get; set; }

        public List<Booking> Bookings { get; set; } = new();
    }
}
