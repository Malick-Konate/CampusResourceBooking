using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;

namespace CampusResourceBooking.Api.Services
{
    // Turns a day's approved bookings into busy and free time slots (UTC day: 00:00 to 24:00)
    public static class AvailabilityCalculator
    {
        public static (DateTime Start, DateTime End) DayBounds(DateOnly date)
        {
            var start = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            return (start, start.AddDays(1));
        }

        public static AvailabilityDto Calculate(int resourceId, DateOnly date, IEnumerable<Booking> bookings)
        {
            var (dayStart, dayEnd) = DayBounds(date);

            var busy = new List<(DateTime Start, DateTime End)>();

            var relevant = bookings
                .Where(b => b.Status == BookingStatus.Approved &&
                            BookingRules.Overlaps(b.StartTime, b.EndTime, dayStart, dayEnd))
                .OrderBy(b => b.StartTime);

            foreach (var booking in relevant)
            {
                // Clip bookings that start before or end after this day
                var start = booking.StartTime < dayStart ? dayStart : booking.StartTime;
                var end = booking.EndTime > dayEnd ? dayEnd : booking.EndTime;

                if (busy.Count > 0 && start <= busy[^1].End)
                {
                    // Touching or overlapping the previous busy block: merge them
                    var last = busy[^1];
                    busy[^1] = (last.Start, end > last.End ? end : last.End);
                }
                else
                {
                    busy.Add((start, end));
                }
            }

            var free = new List<TimeSlotDto>();
            var cursor = dayStart;
            foreach (var block in busy)
            {
                if (block.Start > cursor) free.Add(new TimeSlotDto(cursor, block.Start));
                cursor = block.End;
            }
            if (cursor < dayEnd) free.Add(new TimeSlotDto(cursor, dayEnd));

            return new AvailabilityDto
            {
                ResourceId = resourceId,
                Date = date,
                BusySlots = busy.Select(b => new TimeSlotDto(b.Start, b.End)).ToList(),
                FreeSlots = free
            };
        }

        // A resource is "available" on a date if at least one free gap is long enough to book
        public static bool IsAvailable(DateOnly date, IEnumerable<Booking> bookings)
        {
            var availability = Calculate(0, date, bookings);
            return availability.FreeSlots.Any(s => s.End - s.Start >= BookingRules.MinimumDuration);
        }
    }
}
