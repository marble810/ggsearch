using Searchub.Http;
using Searchub.Models;

namespace Searchub.Providers.Grok;

public interface IXaiClient
{
    Task<XaiResponse> SearchAsync(XaiRequest request, TextWriter errorOutput);
}

public class XaiClient : IXaiClient
{
    private readonly HttpClient _http;

    public XaiClient(string apiKey)
        : this(CreateHttpClient(apiKey, null))
    {
    }

    public XaiClient(string apiKey, string? baseUrl)
        : this(CreateHttpClient(apiKey, baseUrl))
    {
    }

    public XaiClient(HttpClient httpClient)
    {
        _http = httpClient;
    }

    public Task<XaiResponse> SearchAsync(XaiRequest request, TextWriter errorOutput)
    {
        return ApiHelper.PostAsync(_http, "/v1/responses", request,
            AppJsonContext.Default.XaiRequest, AppJsonContext.Default.XaiResponse,
            "xAI", errorOutput);
    }

    private static HttpClient CreateHttpClient(string apiKey, string? baseUrl)
    {
        var http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl ?? "https://api.x.ai/v1")
        };
        http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        return http;
    }
}