using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusResourceBooking.Api.Tests
{
    public class ResourceServiceTests : IDisposable
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly TestDatabase _db = new();
        private readonly TestTimeProvider _time = new(Now);

        public void Dispose() => _db.Dispose();

        private static DateTime At(int day, int hour)
            => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

        private ResourceService CreateService(ApplicationDbContext context)
            => new(context, _time, NullLogger<ResourceService>.Instance);

        private int AddResource(string name, string category)
        {
            using var context = _db.CreateContext();
            var resource = new Resource
            {
                Name = name,
                Description = name + " description",
                Category = category,
                Location = "Campus",
                Capacity = 50,
                CreatedAt = Now.UtcDateTime
            };
            context.Resources.Add(resource);
            context.SaveChanges();
            return resource.Id;
        }

        private void AddBooking(int resourceId, DateTime start, DateTime end, BookingStatus status)
        {
            using var context = _db.CreateContext();
            context.Bookings.Add(new Booking
            {
                ResourceId = resourceId,
                UserId = "user-alice",
                UserEmail = "alice@campus.test",
                UserFullName = "Alice",
                StartTime = start,
                EndTime = end,
                Status = status,
                CreatedAt = Now.UtcDateTime
            });
            context.SaveChanges();
        }

        private static ResourceRequest NewRequest(string name = "New Hall") => new()
        {
            Name = name,
            Description = "A brand new hall",
            Category = "Event Hall",
            Location = "North Campus",
            Capacity = 200
        };

        [Fact]
        public async Task Search_ByName_ReturnsOnlyMatchingResources()
        {
            AddResource("Grand Auditorium", "Auditorium");
            AddResource("Founders Hall", "Event Hall");
            using var context = _db.CreateContext();

            var results = await CreateService(context).SearchAsync("hall", null, null);

            var single = Assert.Single(results);
            Assert.Equal("Founders Hall", single.Name);
        }

        [Fact]
        public async Task Search_ByCategory_ReturnsOnlyThatCategory()
        {
            AddResource("Grand Auditorium", "Auditorium");
            AddResource("Science Auditorium", "Auditorium");
            AddResource("Founders Hall", "Event Hall");
            using var context = _db.CreateContext();

            var results = await CreateService(context).SearchAsync(null, "Auditorium", null);

            Assert.Equal(2, results.Count);
            Assert.All(results, r => Assert.Equal("Auditorium", r.Category));
        }

        [Fact]
        public async Task Search_ByDate_ExcludesResourcesThatAreFullyBooked()
        {
            var busyId = AddResource("Busy Hall", "Event Hall");
            AddResource("Free Hall", "Event Hall");
            AddBooking(busyId, At(5, 0), At(5, 12), BookingStatus.Approved);
            AddBooking(busyId, At(5, 12), At(6, 0), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var results = await CreateService(context).SearchAsync(null, null, new DateOnly(2026, 12, 5));

            var single = Assert.Single(results);
            Assert.Equal("Free Hall", single.Name);
        }

        [Fact]
        public async Task Search_ByDate_IgnoresPendingBookings()
        {
            var id = AddResource("Hall", "Event Hall");
            AddBooking(id, At(5, 0), At(5, 12), BookingStatus.Pending);
            AddBooking(id, At(5, 12), At(6, 0), BookingStatus.Pending);
            using var context = _db.CreateContext();

            var results = await CreateService(context).SearchAsync(null, null, new DateOnly(2026, 12, 5));

            Assert.Single(results);
        }

        [Fact]
        public async Task GetCategories_ReturnsDistinctSortedCategories()
        {
            AddResource("A", "Seminar Room");
            AddResource("B", "Auditorium");
            AddResource("C", "Seminar Room");
            using var context = _db.CreateContext();

            var categories = await CreateService(context).GetCategoriesAsync();

            Assert.Equal(new[] { "Auditorium", "Seminar Room" }, categories);
        }

        [Fact]
        public async Task GetById_WithADate_IncludesAvailability()
        {
            var id = AddResource("Hall", "Event Hall");
            AddBooking(id, At(5, 10), At(5, 12), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetByIdAsync(id, new DateOnly(2026, 12, 5));

            Assert.True(result.Succeeded);
            Assert.NotNull(result.Value!.Availability);
            Assert.Single(result.Value.Availability!.BusySlots);
        }

        [Fact]
        public async Task GetById_WithoutADate_HasNoAvailability()
        {
            var id = AddResource("Hall", "Event Hall");
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetByIdAsync(id, null);

            Assert.True(result.Succeeded);
            Assert.Null(result.Value!.Availability);
        }

        [Fact]
        public async Task GetById_ForAMissingResource_ReturnsNotFound()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetByIdAsync(404, null);

            Assert.Equal(ServiceError.NotFound, result.Error);
        }

        [Fact]
        public async Task Create_SavesTheResource()
        {
            using var context = _db.CreateContext();

            var created = await CreateService(context).CreateAsync(NewRequest());

            Assert.True(created.Id > 0);
            using var verify = _db.CreateContext();
            Assert.Equal("New Hall", verify.Resources.Single(r => r.Id == created.Id).Name);
        }

        [Fact]
        public async Task Update_ChangesTheResource_AndReturnsNotFoundForUnknownIds()
        {
            var id = AddResource("Old Name", "Event Hall");
            using var context = _db.CreateContext();
            var service = CreateService(context);

            var updated = await service.UpdateAsync(id, NewRequest("Renamed Hall"));
            var missing = await service.UpdateAsync(999, NewRequest());

            Assert.True(updated.Succeeded);
            Assert.Equal("Renamed Hall", updated.Value!.Name);
            Assert.Equal(ServiceError.NotFound, missing.Error);
        }

        [Fact]
        public async Task Delete_WhenThereAreUpcomingActiveBookings_ReturnsConflictAndKeepsTheResource()
        {
            var id = AddResource("Hall", "Event Hall");
            AddBooking(id, At(10, 10), At(10, 12), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var result = await CreateService(context).DeleteAsync(id);

            Assert.Equal(ServiceError.Conflict, result.Error);
            using var verify = _db.CreateContext();
            Assert.True(verify.Resources.Any(r => r.Id == id));
        }

        [Fact]
        public async Task Delete_WhenOnlyHistoricalBookingsExist_RemovesTheResourceAndItsBookings()
        {
            var id = AddResource("Hall", "Event Hall");
            AddBooking(id, At(1, 8), At(1, 10), BookingStatus.Approved);     // already finished
            AddBooking(id, At(10, 10), At(10, 12), BookingStatus.Cancelled); // cancelled
            using var context = _db.CreateContext();

            var result = await CreateService(context).DeleteAsync(id);

            Assert.True(result.Succeeded);
            using var verify = _db.CreateContext();
            Assert.False(verify.Resources.Any(r => r.Id == id));
            Assert.False(verify.Bookings.Any(b => b.ResourceId == id));
        }

        [Fact]
        public async Task Delete_AnUnknownResource_ReturnsNotFound()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).DeleteAsync(404);

            Assert.Equal(ServiceError.NotFound, result.Error);
        }
    }
}
