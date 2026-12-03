using CampusResourceBooking.Api.DTOs;
using CampusResourceBooking.Api.Models;

namespace CampusResourceBooking.Api.Services
{
    public interface IBookingService
    {
        // Member operations
        Task<ServiceResult<BookingDto>> CreateAsync(CurrentUser user, CreateBookingRequest request);

        Task<List<BookingDto>> GetMineAsync(string userId, BookingStatus? status);

        Task<ServiceResult<BookingDto>> GetByIdAsync(int id, string userId, bool isAdmin);

        Task<ServiceResult> CancelAsync(int id, string userId);

        // Admin operations
        Task<List<BookingDto>> GetAllAsync(BookingStatus? status, int? resourceId);

        Task<ServiceResult<BookingDto>> ApproveAsync(int id, CurrentUser admin);

        Task<ServiceResult<BookingDto>> RejectAsync(int id, CurrentUser admin, string? reason);

        Task<ServiceResult<List<CalendarEventDto>>> GetCalendarAsync(DateTime? from, DateTime? to);
    }
}
