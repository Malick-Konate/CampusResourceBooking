using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusResourceBooking.Api.Tests
{
    public class BookingServiceTests : IDisposable
    {
        // "Now" for every test: 1 Dec 2026, 12:00 UTC
        private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly TestDatabase _db = new();
        private readonly TestTimeProvider _time = new(Now);

        private readonly CurrentUser _alice = new("user-alice", "alice@campus.test", "Alice");
        private readonly CurrentUser _bob = new("user-bob", "bob@campus.test", "Bob");
        private readonly CurrentUser _admin = new("user-admin", "admin@campus.test", "Admin");

        public void Dispose() => _db.Dispose();

        private static DateTime At(int day, int hour)
            => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

        private BookingService CreateService(ApplicationDbContext context)
            => new(context, _time, NullLogger<BookingService>.Instance);

        private int AddResource(string name = "Grand Auditorium")
        {
            using var context = _db.CreateContext();
            var resource = new Resource
            {
                Name = name,
                Description = "Test resource",
                Category = "Auditorium",
                Location = "Main Building",
                Capacity = 100,
                CreatedAt = Now.UtcDateTime
            };
            context.Resources.Add(resource);
            context.SaveChanges();
            return resource.Id;
        }

        private int AddBooking(int resourceId, DateTime start, DateTime end, BookingStatus status, string userId = "user-alice")
        {
            using var context = _db.CreateContext();
            var booking = new Booking
            {
                ResourceId = resourceId,
                UserId = userId,
                UserEmail = userId + "@campus.test",
                UserFullName = userId,
                StartTime = start,
                EndTime = end,
                Status = status,
                CreatedAt = Now.UtcDateTime
            };
            context.Bookings.Add(booking);
            context.SaveChanges();
            return booking.Id;
        }

        private Booking LoadBooking(int id)
        {
            using var context = _db.CreateContext();
            return context.Bookings.AsNoTracking().Single(b => b.Id == id);
        }

        private static CreateBookingRequest Request(int resourceId, DateTime start, DateTime end)
            => new() { ResourceId = resourceId, StartTime = start, EndTime = end, Notes = "Test" };

        // ------------------------------------------------------------ Create

        [Fact]
        public async Task Create_WithValidRequest_CreatesAPendingBooking()
        {
            var resourceId = AddResource();
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(resourceId, At(5, 10), At(5, 12)));

            Assert.True(result.Succeeded);
            Assert.Equal(BookingStatus.Pending, result.Value!.Status);
            Assert.Equal("Grand Auditorium", result.Value.ResourceName);
            Assert.Equal("user-alice", result.Value.UserId);
            Assert.Equal(DateTimeKind.Utc, LoadBooking(result.Value.Id).StartTime.Kind);
        }

        [Fact]
        public async Task Create_ForAnUnknownResource_ReturnsNotFound()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(999, At(5, 10), At(5, 12)));

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceError.NotFound, result.Error);
        }

        [Fact]
        public async Task Create_WhenOverlappingAnApprovedBooking_ReturnsConflict()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Approved, "user-bob");
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(resourceId, At(5, 11), At(5, 13)));

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceError.Conflict, result.Error);
        }

        [Fact]
        public async Task Create_WhenOnlyOverlappingAPendingBooking_Succeeds()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Pending, "user-bob");
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(resourceId, At(5, 11), At(5, 13)));

            Assert.True(result.Succeeded);
        }

        [Fact]
        public async Task Create_BackToBackWithAnApprovedBooking_Succeeds()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Approved, "user-bob");
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(resourceId, At(5, 12), At(5, 14)));

            Assert.True(result.Succeeded);
        }

        [Fact]
        public async Task Create_WithAStartTimeInThePast_ReturnsInvalid()
        {
            var resourceId = AddResource();
            using var context = _db.CreateContext();

            var result = await CreateService(context).CreateAsync(_alice, Request(resourceId, At(1, 8), At(1, 10)));

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        // ------------------------------------------------------------ Read

        [Fact]
        public async Task GetMine_ReturnsOnlyTheCurrentUsersBookings()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 11), BookingStatus.Pending, "user-alice");
            AddBooking(resourceId, At(6, 10), At(6, 11), BookingStatus.Approved, "user-alice");
            AddBooking(resourceId, At(7, 10), At(7, 11), BookingStatus.Approved, "user-bob");
            using var context = _db.CreateContext();

            var mine = await CreateService(context).GetMineAsync("user-alice", null);

            Assert.Equal(2, mine.Count);
            Assert.All(mine, b => Assert.Equal("user-alice", b.UserId));
        }

        [Fact]
        public async Task GetMine_CanFilterByStatus()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 11), BookingStatus.Pending, "user-alice");
            AddBooking(resourceId, At(6, 10), At(6, 11), BookingStatus.Approved, "user-alice");
            using var context = _db.CreateContext();

            var approved = await CreateService(context).GetMineAsync("user-alice", BookingStatus.Approved);

            var single = Assert.Single(approved);
            Assert.Equal(BookingStatus.Approved, single.Status);
        }

        [Fact]
        public async Task GetById_ForAnotherUsersBooking_IsForbiddenForMembersButAllowedForAdmins()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 11), BookingStatus.Pending, "user-alice");
            using var context = _db.CreateContext();
            var service = CreateService(context);

            var asBob = await service.GetByIdAsync(bookingId, "user-bob", isAdmin: false);
            var asAdmin = await service.GetByIdAsync(bookingId, "user-admin", isAdmin: true);

            Assert.Equal(ServiceError.Forbidden, asBob.Error);
            Assert.True(asAdmin.Succeeded);
        }

        // ------------------------------------------------------------ Cancel

        [Fact]
        public async Task Cancel_ByTheOwner_WithEnoughNotice_SetsStatusToCancelled()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var result = await CreateService(context).CancelAsync(bookingId, "user-alice");

            Assert.True(result.Succeeded);
            var saved = LoadBooking(bookingId);
            Assert.Equal(BookingStatus.Cancelled, saved.Status);
            Assert.NotNull(saved.CancelledAt);
        }

        [Fact]
        public async Task Cancel_AnApprovedBookingWithin24Hours_ReturnsInvalidAndKeepsTheStatus()
        {
            var resourceId = AddResource();
            // Starts 2 Dec 10:00 => only 22h notice
            var bookingId = AddBooking(resourceId, At(2, 10), At(2, 12), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var result = await CreateService(context).CancelAsync(bookingId, "user-alice");

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceError.Invalid, result.Error);
            Assert.Equal(BookingStatus.Approved, LoadBooking(bookingId).Status);
        }

        [Fact]
        public async Task Cancel_ByAnotherUser_ReturnsForbidden()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Approved, "user-alice");
            using var context = _db.CreateContext();

            var result = await CreateService(context).CancelAsync(bookingId, "user-bob");

            Assert.Equal(ServiceError.Forbidden, result.Error);
            Assert.Equal(BookingStatus.Approved, LoadBooking(bookingId).Status);
        }

        [Fact]
        public async Task Cancel_AnUnknownBooking_ReturnsNotFound()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).CancelAsync(12345, "user-alice");

            Assert.Equal(ServiceError.NotFound, result.Error);
        }

        // ------------------------------------------------------------ Approve / reject

        [Fact]
        public async Task Approve_APendingBooking_SetsApprovedAndRecordsTheReviewer()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Pending);
            using var context = _db.CreateContext();

            var result = await CreateService(context).ApproveAsync(bookingId, _admin);

            Assert.True(result.Succeeded);
            var saved = LoadBooking(bookingId);
            Assert.Equal(BookingStatus.Approved, saved.Status);
            Assert.Equal("admin@campus.test", saved.ReviewedBy);
            Assert.NotNull(saved.ReviewedAt);
        }

        [Fact]
        public async Task Approve_WhenItOverlapsAnApprovedBooking_ReturnsConflictAndStaysPending()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Approved, "user-bob");
            var pendingId = AddBooking(resourceId, At(5, 11), At(5, 13), BookingStatus.Pending, "user-alice");
            using var context = _db.CreateContext();

            var result = await CreateService(context).ApproveAsync(pendingId, _admin);

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceError.Conflict, result.Error);
            Assert.Equal(BookingStatus.Pending, LoadBooking(pendingId).Status);
        }

        [Fact]
        public async Task Approve_TwoOverlappingPendingBookings_OnlyTheFirstSucceeds()
        {
            var resourceId = AddResource();
            var first = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Pending, "user-alice");
            var second = AddBooking(resourceId, At(5, 11), At(5, 13), BookingStatus.Pending, "user-bob");

            using (var context = _db.CreateContext())
            {
                Assert.True((await CreateService(context).ApproveAsync(first, _admin)).Succeeded);
            }

            using (var context = _db.CreateContext())
            {
                var result = await CreateService(context).ApproveAsync(second, _admin);
                Assert.Equal(ServiceError.Conflict, result.Error);
            }
        }

        [Fact]
        public async Task Approve_ABookingThatIsNotPending_ReturnsInvalid()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Rejected);
            using var context = _db.CreateContext();

            var result = await CreateService(context).ApproveAsync(bookingId, _admin);

            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        [Fact]
        public async Task Reject_APendingBooking_SetsRejectedWithTheReason()
        {
            var resourceId = AddResource();
            var bookingId = AddBooking(resourceId, At(5, 10), At(5, 12), BookingStatus.Pending);
            using var context = _db.CreateContext();

            var result = await CreateService(context).RejectAsync(bookingId, _admin, "Room under maintenance");

            Assert.True(result.Succeeded);
            var saved = LoadBooking(bookingId);
            Assert.Equal(BookingStatus.Rejected, saved.Status);
            Assert.Equal("Room under maintenance", saved.RejectionReason);
        }

        [Fact]
        public async Task ResourceApprovalVersion_DetectsTwoApprovalsHappeningAtTheSameTime()
        {
            // Simulates two admins approving bookings for the same resource at the same moment:
            // both load the resource, both bump its version, only the first save may win.
            var resourceId = AddResource();
            using var contextOne = _db.CreateContext();
            using var contextTwo = _db.CreateContext();

            var resourceOne = await contextOne.Resources.FirstAsync(r => r.Id == resourceId);
            var resourceTwo = await contextTwo.Resources.FirstAsync(r => r.Id == resourceId);

            resourceOne.ApprovalVersion++;
            resourceTwo.ApprovalVersion++;

            await contextOne.SaveChangesAsync();
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => contextTwo.SaveChangesAsync());
        }

        // ------------------------------------------------------------ Admin list + calendar

        [Fact]
        public async Task GetAll_CanFilterByStatus()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 11), BookingStatus.Pending);
            AddBooking(resourceId, At(6, 10), At(6, 11), BookingStatus.Approved);
            using var context = _db.CreateContext();

            var pending = await CreateService(context).GetAllAsync(BookingStatus.Pending, null);

            Assert.Single(pending);
        }

        [Fact]
        public async Task GetCalendar_ReturnsPendingAndApproved_ButNotRejectedOrCancelled_InsideTheRange()
        {
            var resourceId = AddResource();
            AddBooking(resourceId, At(5, 10), At(5, 11), BookingStatus.Pending);
            AddBooking(resourceId, At(6, 10), At(6, 11), BookingStatus.Approved);
            AddBooking(resourceId, At(7, 10), At(7, 11), BookingStatus.Rejected);
            AddBooking(resourceId, At(8, 10), At(8, 11), BookingStatus.Cancelled);
            AddBooking(resourceId, At(20, 10), At(20, 11), BookingStatus.Approved); // outside the range
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetCalendarAsync(At(1, 0), At(15, 0));

            Assert.True(result.Succeeded);
            Assert.Equal(2, result.Value!.Count);
            Assert.All(result.Value, e => Assert.Equal("Grand Auditorium", e.ResourceName));
        }

        [Fact]
        public async Task GetCalendar_WithARangeLongerThan62Days_ReturnsInvalid()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetCalendarAsync(At(1, 0), At(1, 0).AddDays(90));

            Assert.Equal(ServiceError.Invalid, result.Error);
        }

        [Fact]
        public async Task GetCalendar_WhenToIsBeforeFrom_ReturnsInvalid()
        {
            using var context = _db.CreateContext();

            var result = await CreateService(context).GetCalendarAsync(At(10, 0), At(5, 0));

            Assert.Equal(ServiceError.Invalid, result.Error);
        }
    }
}
