using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using CampusResourceBooking.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusResourceBooking.Web.Services;
public class TokenService(IHttpClientFactory factory, UserManager<ApplicationUser> users, IConfiguration configuration) : ITokenService
{
    private string? _token;
    private string? _userId;
    private DateTimeOffset _expiresAt;
    public async Task<string> GetTokenAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            throw new ApiFailure("Please sign in again.", 401);
        var principalId = users.GetUserId(principal);
        if (_token != null && _userId == principalId && _expiresAt > DateTimeOffset.UtcNow.AddSeconds(5))
            return _token;
        var user = await users.GetUserAsync(principal) ?? throw new ApiFailure("Please sign in again.");
        var roles = await users.GetRolesAsync(user);
        if (roles.Count == 0)
            throw new ApiFailure("Your account has no role. Please contact an administrator.");
        var key = configuration["ApiSettings:ClientKey"];
        if (string.IsNullOrWhiteSpace(key))
            throw new ApiFailure("The API client key is not configured.");
        using var client = factory.CreateClient("CampusApi");
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/token");
        request.Headers.Add("X-Api-Key", key);
        request.Content = JsonContent.Create(new { userId = user.Id, email = user.Email, fullName = user.FullName, roles });
        using var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new ApiFailure("The API could not authenticate the website. Check the shared client key and user roles.", (int)response.StatusCode);
        TokenResponse? result;
        try
        {
            result = await response.Content.ReadFromJsonAsync<TokenResponse>();
        }
        catch (JsonException)
        {
            throw new ApiFailure("The API returned an invalid authentication response.");
        }

        if (string.IsNullOrWhiteSpace(result?.Token) || result.ExpiresAt <= DateTimeOffset.UtcNow)
            throw new ApiFailure("The API did not return an authentication token.");
        _userId = user.Id;
        _expiresAt = result.ExpiresAt;
        return _token = result.Token;
    }

    public sealed class TokenResponse
    {
        public string Token { get; set; } = "";
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
