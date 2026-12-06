using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace CampusResourceBooking.Web.Services;
public class ApiFailure(string message, int status = 0) : Exception(message)
{
    public int Status { get; } = status;
}

public class ApiClient(IHttpClientFactory factory, ITokenService tokens, ILogger<ApiClient> logger) : IApiClient
{
    public static string Query(string path, params (string Key, string? Value)[] values) => QueryHelpers.AddQueryString(path, values.Where(v => !string.IsNullOrWhiteSpace(v.Value)).ToDictionary(v => v.Key, v => v.Value));
    public async Task<T> GetAsync<T>(string endpoint, ClaimsPrincipal user)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, endpoint, user, null);
        try
        {
            var value = await response.Content.ReadFromJsonAsync<T>();
            return value is null ? throw new ApiFailure("The API returned no data.") : value;
        }
        catch (JsonException)
        {
            logger.LogWarning("Unexpected JSON response from campus API");
            throw new ApiFailure("The API returned an unexpected response.");
        }
        catch (NotSupportedException)
        {
            throw new ApiFailure("The API returned an unsupported response.");
        }
        catch (HttpRequestException)
        {
            throw new ApiFailure("Unable to read the API response.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiFailure("The API response took too long.");
        }
    }

    public async Task SendAsync(HttpMethod method, string endpoint, ClaimsPrincipal user, object? body = null)
    {
        using var response = await SendCoreAsync(method, endpoint, user, body);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string endpoint, ClaimsPrincipal user, object? body)
    {
        try
        {
            var token = await tokens.GetTokenAsync(user);
            using var client = factory.CreateClient("CampusApi");
            using var request = new HttpRequestMessage(method, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null)
                request.Content = JsonContent.Create(body);
            var response = await client.SendAsync(request);
            if (response.IsSuccessStatusCode)
                return response;
            using (response)
            {
                int status = (int)response.StatusCode;
                logger.LogWarning("Campus API {Method} returned HTTP {Status}", method.Method, status);
                string message = status switch
                {
                    401 => "Authentication failed. Sign in again or check the API configuration.",
                    403 => "You do not have permission for this action.",
                    404 => "The requested item no longer exists.",
                    409 => "The request conflicts with another booking or resource.",
                    422 => "This action violates a booking rule.",
                    400 => "Please check the submitted information.",
                    _ => "The backend could not complete the request."
                };
                if (status is 400 or 409 or 422)
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                        if (doc.RootElement.ValueKind != JsonValueKind.Object)
                            throw new JsonException();
                        if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                            message = detail.GetString() ?? message;
                        if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                        {
                            var messages = errors.EnumerateObject().Where(x => x.Value.ValueKind == JsonValueKind.Array).SelectMany(x => x.Value.EnumerateArray()).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString());
                            var joined = string.Join(" ", messages);
                            if (!string.IsNullOrWhiteSpace(joined))
                                message = joined;
                        }
                    }
                    catch (JsonException)
                    {
                    }
                }

                throw new ApiFailure(message, status);
            }
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("Campus API connection failed");
            throw new ApiFailure("Cannot connect to the campus API. Check that it is running and HTTPS is trusted.");
        }
        catch (TaskCanceledException)
        {
            logger.LogWarning("Campus API request timed out");
            throw new ApiFailure("The campus API took too long to respond. Try again.");
        }
    }
}
