using CampusResourceBooking.Api.DTOs;

namespace CampusResourceBooking.Api.Services
{
    public interface IAccountService
    {
        // Creates a Member account
        Task<ServiceResult<UserDto>> RegisterAsync(RegisterRequest request);

        // Checks email + password and returns a signed JWT
        Task<ServiceResult<TokenResponse>> LoginAsync(LoginRequest request);
    }
}
