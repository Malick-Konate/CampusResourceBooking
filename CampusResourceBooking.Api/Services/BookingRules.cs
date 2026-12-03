using CampusResourceBooking.Api.Models;

namespace CampusResourceBooking.Api.Services
{
    // The business rules, written as pure functions so they are easy to unit test.
    public static class BookingRules
    {
        // FR-5: an approved booking can only be cancelled with at least 24h notice.
        // Pending requests can be withdrawn at any time (nothing is reserved yet).
        public static readonly TimeSpan MinimumCancellationNotice = TimeSpan.FromHours(24);

        public static readonly TimeSpan MinimumDuration = TimeSpan.FromMinutes(30);

        public static readonly TimeSpan MaximumDuration = TimeSpan.FromHours(12);

        public static readonly TimeSpan MaximumCalendarRange = TimeSpan.FromDays(62);

        // Two ranges overlap when each one starts before the other ends.
        // Back-to-back bookings (one ends at 12:00, the next starts at 12:00) do NOT overlap.
        public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        {
            return startA < endB && startB < endA;
        }

        // FR-4: conflict detection. Only APPROVED bookings block a resource.
        public static bool HasConflict(
            IEnumerable<Booking> existingBookings,
            int resourceId,
            DateTime start,
            DateTime end,
            int? excludeBookingId = null)
        {
            return existingBookings.Any(b =>
                b.ResourceId == resourceId &&
                b.Status == BookingStatus.Approved &&
                b.Id != excludeBookingId &&
                Overlaps(b.StartTime, b.EndTime, start, end));
        }

        public static RuleResult ValidateTimeRange(DateTime start, DateTime end, DateTime nowUtc)
        {
            if (end <= start)
                return RuleResult.Denied(ServiceError.Invalid, "The end time must be after the start time.");

            if (start <= nowUtc)
                return RuleResult.Denied(ServiceError.Invalid, "The booking must start in the future.");

            var duration = end - start;

            if (duration < MinimumDuration)
                return RuleResult.Denied(ServiceError.Invalid,
                    $"A booking must last at least {MinimumDuration.TotalMinutes:0} minutes.");

            if (duration > MaximumDuration)
                return RuleResult.Denied(ServiceError.Invalid,
                    $"A booking cannot last more than {MaximumDuration.TotalHours:0} hours.");

            return RuleResult.Allowed();
        }

        public static RuleResult CanCancel(Booking booking, string userId, DateTime nowUtc)
        {
            if (booking.UserId != userId)
                return RuleResult.Denied(ServiceError.Forbidden, "You can only cancel your own bookings.");

            if (booking.Status == BookingStatus.Cancelled)
                return RuleResult.Denied(ServiceError.Invalid, "This booking is already cancelled.");

            if (booking.Status == BookingStatus.Rejected)
                return RuleResult.Denied(ServiceError.Invalid, "A rejected booking cannot be cancelled.");

            if (booking.Status == BookingStatus.Approved &&
                booking.StartTime - nowUtc < MinimumCancellationNotice)
            {
                return RuleResult.Denied(ServiceError.Invalid,
                    $"Approved bookings can only be cancelled at least {MinimumCancellationNotice.TotalHours:0} hours before they start.");
            }

            return RuleResult.Allowed();
        }
    }
}
