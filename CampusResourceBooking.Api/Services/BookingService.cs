using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Api.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<BookingService> _logger;

        public BookingService(ApplicationDbContext context, TimeProvider timeProvider, ILogger<BookingService> logger)
        {
            _context = context;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        // ---------------------------------------------------------------- Members

        public async Task<ServiceResult<BookingDto>> CreateAsync(CurrentUser user, CreateBookingRequest request)
        {
            var start = DateTimeHelper.ToUtc(request.StartTime);
            var end = DateTimeHelper.ToUtc(request.EndTime);

            var timeCheck = BookingRules.ValidateTimeRange(start, end, UtcNow);
            if (!timeCheck.IsAllowed)
                return ServiceResult<BookingDto>.Fail(timeCheck.Error, timeCheck.Message!);

            var resource = await _context.Resources.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.ResourceId);
            if (resource == null)
                return ServiceResult<BookingDto>.Fail(ServiceError.NotFound,
                    $"Resource {request.ResourceId} was not found.");

            // Early feedback: refuse requests that already collide with an approved booking.
            // (The final guarantee is enforced again when an admin approves.)
            var approvedOverlapping = await _context.Bookings.AsNoTracking()
                .Where(b => b.ResourceId == resource.Id &&
                            b.Status == BookingStatus.Approved &&
                            b.StartTime < end &&
                            b.EndTime > start)
                .ToListAsync();

            if (BookingRules.HasConflict(approvedOverlapping, resource.Id, start, end))
                return ServiceResult<BookingDto>.Fail(ServiceError.Conflict,
                    "This resource is already booked for part of the requested time.");

            var booking = new Booking
            {
                ResourceId = resource.Id,
                UserId = user.UserId,
                UserEmail = user.Email,
                UserFullName = user.FullName,
                StartTime = start,
                EndTime = end,
                Status = BookingStatus.Pending,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedAt = UtcNow
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Booking {BookingId} requested for resource {ResourceId} by user {UserId} ({Start} - {End})",
                booking.Id, booking.ResourceId, booking.UserId, start, end);

            return ServiceResult<BookingDto>.Ok(booking.ToDto(resource.Name));
        }

        public async Task<List<BookingDto>> GetMineAsync(string userId, BookingStatus? status)
        {
            var query = _context.Bookings.AsNoTracking()
                .Include(b => b.Resource)
                .Where(b => b.UserId == userId);

            if (status.HasValue)
                query = query.Where(b => b.Status == status.Value);

            var bookings = await query.OrderByDescending(b => b.StartTime).ToListAsync();

            return bookings.Select(b => b.ToDto()).ToList();
        }

        public async Task<ServiceResult<BookingDto>> GetByIdAsync(int id, string userId, bool isAdmin)
        {
            var booking = await _context.Bookings.AsNoTracking()
                .Include(b => b.Resource)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return ServiceResult<BookingDto>.Fail(ServiceError.NotFound, $"Booking {id} was not found.");

            if (!isAdmin && booking.UserId != userId)
                return ServiceResult<BookingDto>.Fail(ServiceError.Forbidden, "You can only view your own bookings.");

            return ServiceResult<BookingDto>.Ok(booking.ToDto());
        }

        public async Task<ServiceResult> CancelAsync(int id, string userId)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null)
                return ServiceResult.Fail(ServiceError.NotFound, $"Booking {id} was not found.");

            var now = UtcNow;
            var rule = BookingRules.CanCancel(booking, userId, now);
            if (!rule.IsAllowed)
            {
                _logger.LogWarning("Cancellation of booking {BookingId} by user {UserId} refused: {Reason}",
                    id, userId, rule.Message);
                return ServiceResult.Fail(rule.Error, rule.Message!);
            }

            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Booking {BookingId} cancelled by user {UserId}", id, userId);

            return ServiceResult.Ok();
        }

        // ---------------------------------------------------------------- Admin

        public async Task<List<BookingDto>> GetAllAsync(BookingStatus? status, int? resourceId)
        {
            var query = _context.Bookings.AsNoTracking().Include(b => b.Resource).AsQueryable();

            if (status.HasValue)
                query = query.Where(b => b.Status == status.Value);

            if (resourceId.HasValue)
                query = query.Where(b => b.ResourceId == resourceId.Value);

            var bookings = await query.OrderBy(b => b.StartTime).ToListAsync();

            return bookings.Select(b => b.ToDto()).ToList();
        }

        public async Task<ServiceResult<BookingDto>> ApproveAsync(int id, CurrentUser admin)
        {
            var booking = await _context.Bookings
                .Include(b => b.Resource)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null || booking.Resource == null)
                return ServiceResult<BookingDto>.Fail(ServiceError.NotFound, $"Booking {id} was not found.");

            if (booking.Status != BookingStatus.Pending)
                return ServiceResult<BookingDto>.Fail(ServiceError.Invalid,
                    $"Only pending bookings can be approved (this one is {booking.Status}).");

            var now = UtcNow;
            if (booking.StartTime <= now)
                return ServiceResult<BookingDto>.Fail(ServiceError.Invalid,
                    "This booking has already started and can no longer be approved.");

            // FR-4: re-check for conflicts at approval time
            var approvedOverlapping = await _context.Bookings.AsNoTracking()
                .Where(b => b.ResourceId == booking.ResourceId &&
                            b.Status == BookingStatus.Approved &&
                            b.Id != booking.Id &&
                            b.StartTime < booking.EndTime &&
                            b.EndTime > booking.StartTime)
                .ToListAsync();

            if (BookingRules.HasConflict(approvedOverlapping, booking.ResourceId, booking.StartTime, booking.EndTime, booking.Id))
            {
                _logger.LogWarning("Approval of booking {BookingId} blocked: overlaps an approved booking", id);
                return ServiceResult<BookingDto>.Fail(ServiceError.Conflict,
                    "Cannot approve: this booking overlaps an already approved booking for the same resource.");
            }

            booking.Status = BookingStatus.Approved;
            booking.ReviewedAt = now;
            booking.ReviewedBy = admin.Email;

            // Concurrency guard: touching the resource's version means that if another admin
            // approves a booking for the same resource at the same time, only one save wins.
            booking.Resource.ApprovalVersion++;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Concurrent approval detected for resource {ResourceId} (booking {BookingId})",
                    booking.ResourceId, id);
                return ServiceResult<BookingDto>.Fail(ServiceError.Conflict,
                    "Another booking for this resource was approved at the same moment. Please refresh and try again.");
            }

            _logger.LogInformation("Booking {BookingId} approved by {Admin}", id, admin.Email);

            return ServiceResult<BookingDto>.Ok(booking.ToDto());
        }

        public async Task<ServiceResult<BookingDto>> RejectAsync(int id, CurrentUser admin, string? reason)
        {
            var booking = await _context.Bookings
                .Include(b => b.Resource)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return ServiceResult<BookingDto>.Fail(ServiceError.NotFound, $"Booking {id} was not found.");

            if (booking.Status != BookingStatus.Pending)
                return ServiceResult<BookingDto>.Fail(ServiceError.Invalid,
                    $"Only pending bookings can be rejected (this one is {booking.Status}).");

            booking.Status = BookingStatus.Rejected;
            booking.ReviewedAt = UtcNow;
            booking.ReviewedBy = admin.Email;
            booking.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

            await _context.SaveChangesAsync();

            _logger.LogInformation("Booking {BookingId} rejected by {Admin}", id, admin.Email);

            return ServiceResult<BookingDto>.Ok(booking.ToDto());
        }

        // 'from' is inclusive, 'to' is exclusive. Defaults to the current month.
        public async Task<ServiceResult<List<CalendarEventDto>>> GetCalendarAsync(DateTime? from, DateTime? to)
        {
            var today = UtcNow;
            var rangeStart = from.HasValue
                ? DateTimeHelper.ToUtc(from.Value)
                : new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var rangeEnd = to.HasValue
                ? DateTimeHelper.ToUtc(to.Value)
                : rangeStart.AddMonths(1);

            if (rangeEnd <= rangeStart)
                return ServiceResult<List<CalendarEventDto>>.Fail(ServiceError.Invalid,
                    "'to' must be later than 'from'.");

            if (rangeEnd - rangeStart > BookingRules.MaximumCalendarRange)
                return ServiceResult<List<CalendarEventDto>>.Fail(ServiceError.Invalid,
                    $"The calendar range cannot exceed {BookingRules.MaximumCalendarRange.TotalDays:0} days.");

            var bookings = await _context.Bookings.AsNoTracking()
                .Include(b => b.Resource)
                .Where(b => b.StartTime < rangeEnd &&
                            b.EndTime > rangeStart &&
                            (b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending))
                .OrderBy(b => b.StartTime)
                .ToListAsync();

            return ServiceResult<List<CalendarEventDto>>.Ok(bookings.Select(b => b.ToCalendarEvent()).ToList());
        }
    }
}
