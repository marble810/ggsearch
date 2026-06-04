using Searchub.Http;
using Searchub.Models;

namespace Searchub.Providers.Exa;

public interface IExaClient
{
    Task<ExaSearchResponse> SearchAsync(ExaSearchRequest request, TextWriter errorOutput);
}

public class ExaClient : IExaClient
{
    private readonly HttpClient _http;

    public ExaClient(string apiKey, string? baseUrl = null)
    {
        var baseUri = !string.IsNullOrEmpty(baseUrl) ? new Uri(baseUrl) : new Uri("https://api.exa.ai");
        _http = new HttpClient { BaseAddress = baseUri };
        _http.DefaultRequestHeaders.Add("x-api-key", apiKey);
    }

    public Task<ExaSearchResponse> SearchAsync(ExaSearchRequest request, TextWriter errorOutput)
    {
        return ApiHelper.PostAsync(_http, "/search", request,
            AppJsonContext.Default.ExaSearchRequest, AppJsonContext.Default.ExaSearchResponse,
            "Exa", errorOutput);
    }
}