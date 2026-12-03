using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;

namespace CampusResourceBooking.Api.Tests
{
    public class BookingRulesTests
    {
        // "Now" for every test: 1 Dec 2026, 12:00 UTC
        private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        private static DateTime At(int day, int hour, int minute = 0)
            => new(2026, 12, day, hour, minute, 0, DateTimeKind.Utc);

        private static Booking MakeBooking(
            int id, int resourceId, DateTime start, DateTime end,
            BookingStatus status = BookingStatus.Approved, string userId = "user-1")
            => new()
            {
                Id = id,
                ResourceId = resourceId,
                StartTime = start,
                EndTime = end,
                Status = status,
                UserId = userId
            };

        // ------------------------------------------------------------ Overlap / conflict detection

        [Fact]
        public void Overlaps_ReturnsTrue_WhenRangesPartiallyOverlap()
        {
            Assert.True(BookingRules.Overlaps(At(10, 10), At(10, 12), At(10, 11), At(10, 13)));
        }

        [Fact]
        public void Overlaps_ReturnsTrue_WhenOneRangeContainsTheOther()
        {
            Assert.True(BookingRules.Overlaps(At(10, 9), At(10, 17), At(10, 11), At(10, 12)));
        }

        [Fact]
        public void Overlaps_ReturnsTrue_ForIdenticalRanges()
        {
            Assert.True(BookingRules.Overlaps(At(10, 10), At(10, 12), At(10, 10), At(10, 12)));
        }

        [Fact]
        public void Overlaps_ReturnsFalse_ForBackToBackRanges()
        {
            // One ends exactly when the next starts: allowed
            Assert.False(BookingRules.Overlaps(At(10, 10), At(10, 12), At(10, 12), At(10, 14)));
            Assert.False(BookingRules.Overlaps(At(10, 12), At(10, 14), At(10, 10), At(10, 12)));
        }

        [Fact]
        public void Overlaps_ReturnsFalse_ForSeparateRanges()
        {
            Assert.False(BookingRules.Overlaps(At(10, 8), At(10, 9), At(10, 15), At(10, 16)));
        }

        [Fact]
        public void HasConflict_ReturnsTrue_WhenAnApprovedBookingOverlaps()
        {
            var existing = new[] { MakeBooking(1, 5, At(10, 10), At(10, 12)) };

            Assert.True(BookingRules.HasConflict(existing, 5, At(10, 11), At(10, 13)));
        }

        [Theory]
        [InlineData(BookingStatus.Pending)]
        [InlineData(BookingStatus.Rejected)]
        [InlineData(BookingStatus.Cancelled)]
        public void HasConflict_ReturnsFalse_WhenOverlappingBookingIsNotApproved(BookingStatus status)
        {
            var existing = new[] { MakeBooking(1, 5, At(10, 10), At(10, 12), status) };

            Assert.False(BookingRules.HasConflict(existing, 5, At(10, 11), At(10, 13)));
        }

        [Fact]
        public void HasConflict_ReturnsFalse_ForADifferentResource()
        {
            var existing = new[] { MakeBooking(1, 5, At(10, 10), At(10, 12)) };

            Assert.False(BookingRules.HasConflict(existing, 6, At(10, 10), At(10, 12)));
        }

        [Fact]
        public void HasConflict_ReturnsFalse_WhenTheOnlyOverlapIsTheExcludedBooking()
        {
            var existing = new[] { MakeBooking(7, 5, At(10, 10), At(10, 12)) };

            Assert.False(BookingRules.HasConflict(existing, 5, At(10, 10), At(10, 12), excludeBookingId: 7));
        }

        // ------------------------------------------------------------ Time range validation

        [Fact]
        public void ValidateTimeRange_Allows_AValidFutureRange()
        {
            var result = BookingRules.ValidateTimeRange(At(2, 10), At(2, 12), Now);

            Assert.True(result.IsAllowed);
        }

        [Theory]
        [InlineData(10, 9)]   // ends before it starts
        [InlineData(10, 10)]  // zero length
        public void ValidateTimeRange_Rejects_EndNotAfterStart(int startHour, int endHour)
        {
            var result = BookingRules.ValidateTimeRange(At(2, startHour), At(2, endHour), Now);

            Assert.False(result.IsAllowed);
            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        [Fact]
        public void ValidateTimeRange_Rejects_StartInThePast()
        {
            var result = BookingRules.ValidateTimeRange(At(1, 9), At(1, 10), Now);

            Assert.False(result.IsAllowed);
            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        [Fact]
        public void ValidateTimeRange_Rejects_BookingsShorterThanThirtyMinutes()
        {
            var result = BookingRules.ValidateTimeRange(At(2, 10), At(2, 10, 29), Now);

            Assert.False(result.IsAllowed);
        }

        [Fact]
        public void ValidateTimeRange_Rejects_BookingsLongerThanTwelveHours()
        {
            var result = BookingRules.ValidateTimeRange(At(2, 8), At(2, 20, 1), Now);

            Assert.False(result.IsAllowed);
        }

        [Fact]
        public void ValidateTimeRange_Allows_ExactlyTwelveHours()
        {
            var result = BookingRules.ValidateTimeRange(At(2, 8), At(2, 20), Now);

            Assert.True(result.IsAllowed);
        }

        // ------------------------------------------------------------ Cancellation rule (24h notice)

        [Fact]
        public void CanCancel_Allows_ApprovedBooking_WithMoreThan24HoursNotice()
        {
            var booking = MakeBooking(1, 5, At(3, 12), At(3, 14), BookingStatus.Approved);

            Assert.True(BookingRules.CanCancel(booking, "user-1", Now).IsAllowed);
        }

        [Fact]
        public void CanCancel_Allows_ApprovedBooking_ExactlyAtTheBoundary()
        {
            // Now is 1 Dec 12:00, booking starts 2 Dec 12:00 = exactly 24h notice
            var booking = MakeBooking(1, 5, At(2, 12), At(2, 14), BookingStatus.Approved);

            Assert.True(BookingRules.CanCancel(booking, "user-1", Now).IsAllowed);
        }

        [Fact]
        public void CanCancel_Rejects_ApprovedBooking_WithLessThan24HoursNotice()
        {
            // 23h59m notice
            var booking = MakeBooking(1, 5, At(2, 11, 59), At(2, 14), BookingStatus.Approved);

            var result = BookingRules.CanCancel(booking, "user-1", Now);

            Assert.False(result.IsAllowed);
            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        [Fact]
        public void CanCancel_Allows_PendingBooking_EvenWithShortNotice()
        {
            var booking = MakeBooking(1, 5, At(1, 15), At(1, 16), BookingStatus.Pending);

            Assert.True(BookingRules.CanCancel(booking, "user-1", Now).IsAllowed);
        }

        [Fact]
        public void CanCancel_Rejects_ADifferentUser_WithForbidden()
        {
            var booking = MakeBooking(1, 5, At(5, 12), At(5, 14), BookingStatus.Approved, "user-1");

            var result = BookingRules.CanCancel(booking, "someone-else", Now);

            Assert.False(result.IsAllowed);
            Assert.Equal(ServiceError.Forbidden, result.Error);
        }

        [Theory]
        [InlineData(BookingStatus.Cancelled)]
        [InlineData(BookingStatus.Rejected)]
        public void CanCancel_Rejects_BookingsThatAreAlreadyClosed(BookingStatus status)
        {
            var booking = MakeBooking(1, 5, At(5, 12), At(5, 14), status);

            var result = BookingRules.CanCancel(booking, "user-1", Now);

            Assert.False(result.IsAllowed);
            Assert.Equal(ServiceError.Invalid, result.Error);
        }
    }
}
