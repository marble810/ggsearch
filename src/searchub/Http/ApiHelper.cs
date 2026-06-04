using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Searchub.Http;

/// <summary>
/// Shared HTTP helper for provider API calls. Eliminates the repeated
/// Post → check status → read body → deserialize pattern across all clients.
/// </summary>
internal static class ApiHelper
{
    /// <summary>
    /// Posts a JSON request, checks for HTTP errors, and deserializes the response.
    /// Writes diagnostic info (waiting message, error body) to <paramref name="errorOutput"/>.
    /// </summary>
    public static async Task<TResponse> PostAsync<TRequest, TResponse>(
        HttpClient http,
        string path,
        TRequest request,
        JsonTypeInfo<TRequest> requestTypeInfo,
        JsonTypeInfo<TResponse> responseTypeInfo,
        string providerName,
        TextWriter errorOutput)
    {
        var content = JsonContent.Create(request, requestTypeInfo);
        errorOutput.WriteLine("waiting for model response...");
        var httpResponse = await http.PostAsync(path, content);

        if (!httpResponse.IsSuccessStatusCode)
        {
            var body = await httpResponse.Content.ReadAsStringAsync();
            if (!string.IsNullOrEmpty(body))
                errorOutput.WriteLine(body);
            throw new CommandException($"{providerName} API returned {(int)httpResponse.StatusCode}", exitCode: 2);
        }

        var raw = await httpResponse.Content.ReadAsStringAsync();
        var response = JsonSerializer.Deserialize(raw, responseTypeInfo);
        return response ?? throw new InvalidOperationException($"{providerName} API returned empty response body.");
    }
}