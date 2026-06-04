using System.Net;
using System.Net.Http;
using System.Text;
using Searchub.Providers.Gemini;
using Searchub.Providers;

namespace Searchub.Tests;

public class GeminiClientTests
{
    [Fact]
    public async Task GenerateContentAsync_EmitsWaitingMessageBeforeResponseCompletes()
    {
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new DelayedHandler(gate.Task);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/")
        };
        var client = new GeminiClient(httpClient, "gemini-key");
        var stderr = new StringWriter();

        var searchTask = client.GenerateContentAsync(GeminiSearchProvider.DefaultModel, GeminiSearchProvider.BuildRequest("test query"), stderr);

        await Task.Yield();
        Assert.Contains("waiting for model response...", stderr.ToString());

        gate.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """
                {"candidates":[{"content":{"parts":[{"text":"done"}]}}]}
                """,
                Encoding.UTF8,
                "application/json")
        });

        var response = await searchTask;

        Assert.Equal("done", GeminiSearchProvider.ExtractAnswer(response));
    }

    [Fact]
    public async Task GenerateContentAsync_FailureAfterWaiting_ThrowsWithoutSkippingWaitingMessage()
    {
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new DelayedHandler(gate.Task);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/")
        };
        var client = new GeminiClient(httpClient, "gemini-key");
        var stderr = new StringWriter();

        var searchTask = client.GenerateContentAsync(GeminiSearchProvider.DefaultModel, GeminiSearchProvider.BuildRequest("test query"), stderr);

        await Task.Yield();
        Assert.Contains("waiting for model response...", stderr.ToString());

        gate.SetResult(new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("upstream failed", Encoding.UTF8, "text/plain")
        });

        var ex = await Assert.ThrowsAsync<CommandException>(() => searchTask);

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("Gemini API returned 502", ex.Message);
        Assert.Contains("upstream failed", stderr.ToString());
    }

    [Fact]
    public async Task GenerateContentAsync_PostsExpectedPayload()
    {
        var handler = new CapturingHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """
                {"candidates":[{"content":{"parts":[{"text":"done"}]}}]}
                """,
                Encoding.UTF8,
                "application/json")
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/")
        };
        var client = new GeminiClient(httpClient, "gemini-key");

        await client.GenerateContentAsync(GeminiSearchProvider.DefaultModel, GeminiSearchProvider.BuildRequest("test query"), TextWriter.Null);

        Assert.Equal("/v1beta/models/gemini-3-flash-preview:generateContent?key=gemini-key", handler.RequestPath);
        Assert.Contains("\"text\":\"test query\"", handler.RequestBody);
        Assert.Contains("\"google_search\":{}", handler.RequestBody);
    }

    private sealed class DelayedHandler(Task<HttpResponseMessage> responseTask) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return responseTask;
        }
    }

    private sealed class CapturingHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        public string RequestPath { get; private set; } = string.Empty;

        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestPath = request.RequestUri?.PathAndQuery ?? string.Empty;
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return response;
        }
    }
}