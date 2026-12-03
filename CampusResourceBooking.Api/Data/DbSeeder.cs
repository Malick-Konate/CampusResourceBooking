using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Api.Data
{
    // FR-12: seed data (24 event-ticketing resources + sample bookings). Safe to run on every startup.
    public static class DbSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, DateTime utcNow)
        {
            if (await context.Resources.AnyAsync()) return;

            var resources = new List<Resource>
            {
                // Auditoriums
                R("Grand Auditorium", "Auditorium", "Main Building, Level 1", 800, "Tiered 800-seat auditorium with a full stage, pro lighting and a sound booth. Ideal for keynotes and concerts.", utcNow),
                R("Science Auditorium", "Auditorium", "Science Wing", 350, "Raked seating, dual projectors and recording equipment for lectures and film screenings.", utcNow),
                R("Arts Auditorium", "Auditorium", "Fine Arts Building", 250, "Intimate auditorium with a grand piano and acoustic panelling for recitals.", utcNow),
                R("Engineering Lecture Theatre", "Auditorium", "Engineering Building", 180, "Modern lecture theatre with lecture capture and wireless presentation.", utcNow),

                // Seminar rooms
                R("Seminar Room A101", "Seminar Room", "Building A, Floor 1", 40, "Flexible seminar room with movable tables and a smart board.", utcNow),
                R("Seminar Room A102", "Seminar Room", "Building A, Floor 1", 40, "Seminar room suited to workshops and panel Q&A sessions.", utcNow),
                R("Seminar Room B201", "Seminar Room", "Building B, Floor 2", 30, "Bright room with large windows and a ceiling projector.", utcNow),
                R("Seminar Room B202", "Seminar Room", "Building B, Floor 2", 30, "Quiet room for small talks, info sessions and club meetings.", utcNow),
                R("Library Seminar Room", "Seminar Room", "Library, Floor 3", 25, "Reservable room next to the stacks with whiteboard walls.", utcNow),
                R("Graduate Seminar Suite", "Seminar Room", "Graduate Centre", 20, "Boardroom-style suite for networking and research events.", utcNow),

                // Event halls
                R("Founders Hall", "Event Hall", "Heritage Building", 500, "Historic hall with banquet or theatre-style layouts and a catering kitchen.", utcNow),
                R("Student Union Ballroom", "Event Hall", "Student Union, Level 2", 400, "Large ballroom with a stage, dance floor and bar service access.", utcNow),
                R("Sports Complex Arena", "Event Hall", "Sports Complex", 1200, "Indoor arena for large events, fairs and tournaments.", utcNow),
                R("Atrium Event Space", "Event Hall", "Main Building Atrium", 300, "Open glass atrium for receptions, exhibitions and pop-up shows.", utcNow),
                R("Convocation Hall", "Event Hall", "Administration Building", 600, "Formal hall used for ceremonies, galas and award nights.", utcNow),

                // Outdoor venues
                R("Central Quad Lawn", "Outdoor Venue", "Central Quad", 1500, "Open lawn for festivals and outdoor movie nights (weather permitting).", utcNow),
                R("Campus Amphitheatre", "Outdoor Venue", "North Campus", 700, "Stepped outdoor amphitheatre with a covered stage.", utcNow),
                R("Rooftop Terrace", "Outdoor Venue", "Student Union, Rooftop", 120, "Rooftop terrace with city views for mixers and receptions.", utcNow),

                // Theatre and studios
                R("Black Box Theatre", "Theatre & Studio", "Fine Arts Building", 150, "Flexible black box with a lighting grid, perfect for student productions.", utcNow),
                R("Recording Studio", "Theatre & Studio", "Media Centre", 30, "Sound-treated studio for podcasts, live-streams and recordings.", utcNow),
                R("Dance Studio", "Theatre & Studio", "Sports Complex", 60, "Sprung-floor studio with mirrors and a sound system.", utcNow),

                // Meeting rooms
                R("Boardroom", "Meeting Room", "Administration Building", 20, "Executive boardroom with video conferencing.", utcNow),
                R("Committee Room 1", "Meeting Room", "Student Union, Level 1", 14, "Small room for committee and planning meetings.", utcNow),
                R("Committee Room 2", "Meeting Room", "Student Union, Level 1", 14, "Small room for club executives and event organisers.", utcNow)
            };

            context.Resources.AddRange(resources);
            await context.SaveChangesAsync();

            var today = DateTime.SpecifyKind(utcNow.Date, DateTimeKind.Utc);
            DateTime At(int dayOffset, int hour) => today.AddDays(dayOffset).AddHours(hour);

            Booking B(Resource resource, SeedUser user, int dayOffset, int startHour, int endHour,
                      BookingStatus status, string notes, string? rejectionReason = null) => new()
            {
                ResourceId = resource.Id,
                UserId = user.Id,
                UserEmail = user.Email,
                UserFullName = user.FullName,
                StartTime = At(dayOffset, startHour),
                EndTime = At(dayOffset, endHour),
                Status = status,
                Notes = notes,
                CreatedAt = utcNow.AddDays(-1),
                ReviewedAt = (status == BookingStatus.Approved || status == BookingStatus.Rejected) ? utcNow.AddHours(-6) : null,
                ReviewedBy = (status == BookingStatus.Approved || status == BookingStatus.Rejected) ? SeedUsers.Admin.Email : null,
                RejectionReason = rejectionReason
            };

            var bookings = new List<Booking>
            {
                B(resources[0], SeedUsers.Alice, 3, 10, 14, BookingStatus.Approved, "Welcome Week keynote"),
                B(resources[0], SeedUsers.Bob, 3, 18, 21, BookingStatus.Approved, "Film night"),
                // Overlaps the approved keynote: approving it must fail with 409 (nice demo of FR-4)
                B(resources[0], SeedUsers.Bob, 3, 11, 12, BookingStatus.Pending, "Sound check"),
                B(resources[1], SeedUsers.Chloe, 5, 9, 12, BookingStatus.Pending, "Guest lecture series"),
                B(resources[2], SeedUsers.Alice, 5, 13, 15, BookingStatus.Pending, "Piano recital"),
                B(resources[4], SeedUsers.Chloe, 7, 14, 16, BookingStatus.Approved, "Robotics club workshop"),
                B(resources[10], SeedUsers.Bob, 2, 9, 17, BookingStatus.Rejected, "Career fair", "The hall is closed for maintenance that day."),
                B(resources[3], SeedUsers.Alice, 10, 10, 12, BookingStatus.Approved, "Orientation session"),
                // History, so 'my bookings' and the calendar have older data
                B(resources[3], SeedUsers.Alice, -10, 10, 12, BookingStatus.Approved, "Study group seminar"),
                B(resources[11], SeedUsers.Chloe, -4, 18, 22, BookingStatus.Approved, "Autumn social")
            };

            context.Bookings.AddRange(bookings);
            await context.SaveChangesAsync();
        }

        private static Resource R(string name, string category, string location, int capacity, string description, DateTime createdAt)
        {
            return new Resource
            {
                Name = name,
                Category = category,
                Location = location,
                Capacity = capacity,
                Description = description,
                CreatedAt = createdAt
            };
        }
    }
}
