using System.Net;
using System.Net.Http;
using System.Text;
using Searchub.Providers;
using Searchub.Providers.Grok;

namespace Searchub.Tests;

public class ResponseWaitOutputTests
{
    [Fact]
    public async Task SearchAsync_EmitsWaitingMessageBeforeResponseCompletes()
    {
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new DelayedHandler(gate.Task);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.x.ai/v1")
        };
        var client = new XaiClient(httpClient);
        var stderr = new StringWriter();

        var searchTask = client.SearchAsync(new XaiRequest
        {
            Model = GrokSearchProvider.DefaultModel,
            Input = "test query",
            Tools = [new XaiTool { Type = "web_search", Name = "web_search" }]
        }, stderr);

        await Task.Yield();
        Assert.Contains("waiting for model response...", stderr.ToString());

        gate.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """
                {"id":"resp_1","output":[{"content":[{"type":"output_text","text":"done"}]}]}
                """,
                Encoding.UTF8,
                "application/json")
        });

        var response = await searchTask;

        Assert.Equal("resp_1", response.Id);
        Assert.Equal("done", GrokSearchProvider.ExtractAnswer(response));
    }

    [Fact]
    public async Task SearchAsync_FailureAfterWaiting_ThrowsWithoutSkippingWaitingMessage()
    {
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new DelayedHandler(gate.Task);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.x.ai/v1")
        };
        var client = new XaiClient(httpClient);
        var stderr = new StringWriter();

        var searchTask = client.SearchAsync(new XaiRequest
        {
            Model = GrokSearchProvider.DefaultModel,
            Input = "test query",
            Tools = [new XaiTool { Type = "web_search", Name = "web_search" }]
        }, stderr);

        await Task.Yield();
        Assert.Contains("waiting for model response...", stderr.ToString());

        gate.SetResult(new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("upstream failed", Encoding.UTF8, "text/plain")
        });

        var ex = await Assert.ThrowsAsync<CommandException>(() => searchTask);

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("xAI API returned 502", ex.Message);
        Assert.Contains("upstream failed", stderr.ToString());
    }

    [Fact]
    public async Task SearchAsync_PostsExpectedPayload()
    {
        var handler = new CapturingHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """
                {"id":"resp_1","output":[{"content":[{"type":"output_text","text":"done"}]}]}
                """,
                Encoding.UTF8,
                "application/json")
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.x.ai/v1")
        };
        var client = new XaiClient(httpClient);

        await client.SearchAsync(new XaiRequest
        {
            Model = GrokSearchProvider.DefaultModel,
            Input = "test query",
            Tools =
            [
                new XaiTool
                {
                    Type = "web_search",
                    Name = "web_search",
                    AllowedDomains = ["example.com"]
                }
            ]
        }, TextWriter.Null);

        Assert.Equal("/v1/responses", handler.RequestPath);
        Assert.Contains("\"model\":\"grok-4.3\"", handler.RequestBody);
        Assert.Contains("\"input\":\"test query\"", handler.RequestBody);
        Assert.Contains("\"allowed_domains\":[\"example.com\"]", handler.RequestBody);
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