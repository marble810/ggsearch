using Searchub.Http;
using Searchub.Models;

namespace Searchub.Providers.Tavily;

public interface ITavilyClient
{
    Task<TavilySearchResponse> SearchAsync(TavilySearchRequest request, TextWriter errorOutput);
}

public class TavilyClient : ITavilyClient
{
    private readonly HttpClient _http;

    public TavilyClient()
    {
        _http = new HttpClient { BaseAddress = new Uri("https://api.tavily.com") };
    }

    public Task<TavilySearchResponse> SearchAsync(TavilySearchRequest request, TextWriter errorOutput)
    {
        return ApiHelper.PostAsync(_http, "/search", request,
            AppJsonContext.Default.TavilySearchRequest, AppJsonContext.Default.TavilySearchResponse,
            "Tavily", errorOutput);
    }
}