using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Searchub.Http;
using Searchub.Models;

namespace Searchub.Providers.Bocha;

public interface IBochaClient
{
    Task<BochaSearchResponse> WebSearchAsync(BochaSearchRequest request, TextWriter errorOutput);
    Task<BochaSearchResponse> AiSearchAsync(BochaAiSearchRequest request, TextWriter errorOutput);
}

public class BochaClient : IBochaClient
{
    private readonly HttpClient _http;

    public BochaClient(string apiKey)
    {
        _http = new HttpClient { BaseAddress = new Uri("https://api.bochaai.com") };
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
    }

    public Task<BochaSearchResponse> WebSearchAsync(BochaSearchRequest request, TextWriter errorOutput)
    {
        return PostWithUnwrapAsync(request, AppJsonContext.Default.BochaSearchRequest, "/v1/web-search", errorOutput);
    }

    public Task<BochaSearchResponse> AiSearchAsync(BochaAiSearchRequest request, TextWriter errorOutput)
    {
        return PostWithUnwrapAsync(request, AppJsonContext.Default.BochaAiSearchRequest, "/v1/ai-search", errorOutput);
    }

    /// <summary>
    /// Bocha wraps responses in {code, log_id, msg/message, data}. This posts, deserializes
    /// the envelope, checks the code, and returns the inner data field.
    /// </summary>
    private async Task<BochaSearchResponse> PostWithUnwrapAsync<T>(
        T request, JsonTypeInfo<T> requestTypeInfo, string path, TextWriter errorOutput)
    {
        var apiResponse = await ApiHelper.PostAsync<T, BochaApiResponse>(
            _http, path, request, requestTypeInfo, AppJsonContext.Default.BochaApiResponse,
            "Bocha", errorOutput);

        if (!apiResponse.IsSuccess)
        {
            var errorMsg = apiResponse.ErrorMessage ?? $"code={apiResponse.Code}";
            errorOutput.WriteLine(errorMsg);
            throw new CommandException($"Bocha API error: {errorMsg}", exitCode: 2);
        }

        return apiResponse.Data ?? throw new InvalidOperationException("Bocha API returned empty data field.");
    }
}