using System.Net.Http.Json;
using System.Text.Json;

namespace CampusResourceBooking.Web.Services;

public record AuthSession(string Token, DateTimeOffset ExpiresAt, string UserId, string Email, string FullName, List<string> Roles);

public interface IAuthApiClient
{
    Task<AuthSession> LoginAsync(string email, string password);
    Task RegisterAsync(string fullName, string email, string password);
}

public class AuthApiClient(IHttpClientFactory factory, ILogger<AuthApiClient> logger) : IAuthApiClient
{
    public async Task<AuthSession> LoginAsync(string email, string password)
    {
        using var response = await PostAsync("api/auth/token", new { email, password });
        return await response.Content.ReadFromJsonAsync<AuthSession>()
               ?? throw new ApiFailure("The API returned no data.");
    }

    public async Task RegisterAsync(string fullName, string email, string password)
    {
        using var response = await PostAsync("api/auth/register", new { fullName, email, password });
    }

    private async Task<HttpResponseMessage> PostAsync(string path, object body)
    {
        try
        {
            using var client = factory.CreateClient("CampusApi");
            var response = await client.PostAsJsonAsync(path, body);
            if (response.IsSuccessStatusCode) return response;

            var status = (int)response.StatusCode;
            var message = await ReadMessageAsync(response);
            logger.LogWarning("Auth API {Path} returned HTTP {Status}", path, status);
            response.Dispose();
            throw new ApiFailure(message, status);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Auth API {Path} could not be reached", path);
            throw new ApiFailure("The booking service is not available right now. Please try again shortly.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiFailure("The booking service took too long to answer. Please try again.");
        }
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .Where(e => e.Value.ValueKind == JsonValueKind.Array)
                    .SelectMany(e => e.Value.EnumerateArray())
                    .Where(m => m.ValueKind == JsonValueKind.String)
                    .Select(m => m.GetString())
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0) return joined;
            }
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(detail.GetString()))
                return detail.GetString()!;
        }
        catch (JsonException) { }

        return "The request could not be completed.";
    }
}
