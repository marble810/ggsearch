using Searchub.Http;
using Searchub.Models;

namespace Searchub.Providers.Gemini;

public interface IGeminiClient
{
    Task<GeminiGenerateContentResponse> GenerateContentAsync(string model, GeminiGenerateContentRequest request, TextWriter errorOutput);
}

public class GeminiClient : IGeminiClient
{
    private readonly HttpClient _http;
    private readonly string _apiKey;

    public GeminiClient(string apiKey)
        : this(CreateDefaultHttpClient(null), apiKey)
    {
    }

    public GeminiClient(string apiKey, string? baseUrl)
        : this(CreateDefaultHttpClient(baseUrl), apiKey)
    {
    }

    public GeminiClient(HttpClient httpClient, string apiKey)
    {
        _http = httpClient;
        _apiKey = apiKey;
    }

    public async Task<GeminiGenerateContentResponse> GenerateContentAsync(string model, GeminiGenerateContentRequest request, TextWriter errorOutput)
    {
        var path = $"v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
        return await ApiHelper.PostAsync(_http, path, request,
            AppJsonContext.Default.GeminiGenerateContentRequest, AppJsonContext.Default.GeminiGenerateContentResponse,
            "Gemini", errorOutput);
    }

    private static HttpClient CreateDefaultHttpClient(string? baseUrl)
    {
        return new HttpClient { BaseAddress = new Uri(baseUrl ?? "https://generativelanguage.googleapis.com/") };
    }
}