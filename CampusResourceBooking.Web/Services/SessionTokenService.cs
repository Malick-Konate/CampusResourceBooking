using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace CampusResourceBooking.Web.Services;

public class SessionTokenService(IHttpContextAccessor accessor) : ITokenService
{
    public async Task<string> GetTokenAsync(ClaimsPrincipal principal)
    {
        var context = accessor.HttpContext ?? throw new ApiFailure("There is no active request.");
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
            throw new ApiFailure("Your session has expired. Please sign in again.", 401);
        return token;
    }
}
