using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;

namespace CampusResourceBooking.Api.Tests
{
    public class AvailabilityCalculatorTests
    {
        private static readonly DateOnly Day = new(2026, 12, 5);

        private static DateTime At(int day, int hour, int minute = 0)
            => new(2026, 12, day, hour, minute, 0, DateTimeKind.Utc);

        private static Booking Approved(DateTime start, DateTime end, BookingStatus status = BookingStatus.Approved)
            => new() { ResourceId = 1, StartTime = start, EndTime = end, Status = status };

        [Fact]
        public void Calculate_WithNoBookings_ReturnsTheWholeDayAsFree()
        {
            var result = AvailabilityCalculator.Calculate(1, Day, Array.Empty<Booking>());

            Assert.Empty(result.BusySlots);
            var free = Assert.Single(result.FreeSlots);
            Assert.Equal(At(5, 0), free.Start);
            Assert.Equal(At(6, 0), free.End);
        }

        [Fact]
        public void Calculate_WithOneBooking_SplitsTheDayIntoTwoFreeSlots()
        {
            var result = AvailabilityCalculator.Calculate(1, Day, new[] { Approved(At(5, 10), At(5, 12)) });

            var busy = Assert.Single(result.BusySlots);
            Assert.Equal(At(5, 10), busy.Start);
            Assert.Equal(At(5, 12), busy.End);

            Assert.Equal(2, result.FreeSlots.Count);
            Assert.Equal(At(5, 0), result.FreeSlots[0].Start);
            Assert.Equal(At(5, 10), result.FreeSlots[0].End);
            Assert.Equal(At(5, 12), result.FreeSlots[1].Start);
            Assert.Equal(At(6, 0), result.FreeSlots[1].End);
        }

        [Fact]
        public void Calculate_MergesTouchingAndOverlappingBookingsIntoOneBusySlot()
        {
            var bookings = new[]
            {
                Approved(At(5, 10), At(5, 12)),
                Approved(At(5, 12), At(5, 14)),
                Approved(At(5, 13), At(5, 15))
            };

            var result = AvailabilityCalculator.Calculate(1, Day, bookings);

            var busy = Assert.Single(result.BusySlots);
            Assert.Equal(At(5, 10), busy.Start);
            Assert.Equal(At(5, 15), busy.End);
        }

        [Fact]
        public void Calculate_ClipsBookingsThatCrossMidnight()
        {
            // Starts on the 4th at 22:00 and ends on the 5th at 02:00
            var result = AvailabilityCalculator.Calculate(1, Day, new[] { Approved(At(4, 22), At(5, 2)) });

            var busy = Assert.Single(result.BusySlots);
            Assert.Equal(At(5, 0), busy.Start);
            Assert.Equal(At(5, 2), busy.End);
        }

        [Fact]
        public void Calculate_IgnoresBookingsThatAreNotApproved()
        {
            var bookings = new[]
            {
                Approved(At(5, 10), At(5, 12), BookingStatus.Pending),
                Approved(At(5, 13), At(5, 15), BookingStatus.Rejected),
                Approved(At(5, 16), At(5, 18), BookingStatus.Cancelled)
            };

            var result = AvailabilityCalculator.Calculate(1, Day, bookings);

            Assert.Empty(result.BusySlots);
            Assert.Single(result.FreeSlots);
        }

        [Fact]
        public void IsAvailable_ReturnsFalse_WhenTheWholeDayIsBooked()
        {
            var bookings = new[]
            {
                Approved(At(5, 0), At(5, 12)),
                Approved(At(5, 12), At(6, 0))
            };

            Assert.False(AvailabilityCalculator.IsAvailable(Day, bookings));
        }

        [Fact]
        public void IsAvailable_ReturnsFalse_WhenOnlyASlotShorterThanTheMinimumIsLeft()
        {
            // Free gap of only 20 minutes at the end of the day
            var bookings = new[]
            {
                Approved(At(5, 0), At(5, 12)),
                Approved(At(5, 12), At(5, 23, 40))
            };

            Assert.False(AvailabilityCalculator.IsAvailable(Day, bookings));
        }

        [Fact]
        public void IsAvailable_ReturnsTrue_WhenThereIsAFreeSlot()
        {
            Assert.True(AvailabilityCalculator.IsAvailable(Day, new[] { Approved(At(5, 10), At(5, 12)) }));
        }
    }
}
