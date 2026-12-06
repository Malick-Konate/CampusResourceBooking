using System.Security.Claims;
using CampusResourceBooking.Web.Models;

namespace CampusResourceBooking.Web.Services;
public interface ITokenService
{
    Task<string> GetTokenAsync(ClaimsPrincipal principal);
}

public interface IApiClient
{
    Task<T> GetAsync<T>(string endpoint, ClaimsPrincipal user);
    Task SendAsync(HttpMethod method, string endpoint, ClaimsPrincipal user, object? body = null);
}

public interface IAvailabilityService
{
    Task<(List<TimeSlotDto> Free, List<TimeSlotDto> Busy)> GetAsync(int id, DateOnly date, ClaimsPrincipal user);
}
