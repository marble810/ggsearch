using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Tavily;

namespace Searchub.Tests;

public class TavilyProviderTests
{
    [Fact]
    public void ProviderRegistry_ResolvesTavilyProvider()
    {
        var provider = ProviderRegistry.Resolve("tavily");

        Assert.Equal(TavilySearchProvider.ProviderId, provider.Descriptor.Id);
        Assert.Equal(TavilySearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public async Task SearchAsync_UsesDefaultModelCredentialAndNormalizesResult()
    {
        var fakeClient = new CapturingTavilyClient(new TavilySearchResponse
        {
            Answer = "the answer",
            Results =
            [
                new TavilyResult
                {
                    Title = "Example",
                    Url = "https://example.com",
                    Content = "some content",
                    Score = 0.95
                }
            ]
        });
        string? capturedApiKey = null;
        var provider = new TavilySearchProvider(
            () => fakeClient,
            _ =>
            {
                capturedApiKey = "env-key";
                return "env-key";
            });

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "latest AI news",
            Model = null,
            Flags = null
        }, new StringWriter());

        Assert.NotNull(capturedApiKey);
        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal("env-key", fakeClient.LastRequest!.ApiKey);
        Assert.Equal("latest AI news", fakeClient.LastRequest.Query);
        Assert.Equal(TavilySearchProvider.DefaultModel, result.Model);
        Assert.Equal("tavily", result.Provider);
        Assert.Equal("web", result.Tool);
        Assert.Equal("the answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://example.com", result.Citations[0].Url);
        Assert.Equal("Example", result.Citations[0].Title);
    }

    [Fact]
    public async Task SearchAsync_FallsBackToResultsContentWhenNoAnswer()
    {
        var fakeClient = new CapturingTavilyClient(new TavilySearchResponse
        {
            Answer = null,
            Results =
            [
                new TavilyResult { Title = "R1", Url = "https://r1.com", Content = "result one" },
                new TavilyResult { Title = "R2", Url = "https://r2.com", Content = "result two" }
            ]
        });
        var provider = new TavilySearchProvider(() => fakeClient, _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = null
        }, new StringWriter());

        Assert.Contains("result one", result.Answer);
        Assert.Contains("result two", result.Answer);
        Assert.Equal(2, result.Citations.Count);
    }

    [Fact]
    public async Task SearchAsync_WithAllFlags()
    {
        var fakeClient = new CapturingTavilyClient(new TavilySearchResponse
        {
            Answer = "flagged result",
            Results =
            [
                new TavilyResult { Url = "https://example.com", Content = "data" }
            ]
        });
        var provider = new TavilySearchProvider(() => fakeClient, _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags
            {
                Count = 5,
                SearchDepth = "advanced",
                Topic = "news",
                IncludeDomains = ["example.com", "github.com"],
                ExcludeDomains = ["spam.com"],
                IncludeRawContent = true
            }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal(5, fakeClient.LastRequest!.MaxResults);
        Assert.Equal("advanced", fakeClient.LastRequest.SearchDepth);
        Assert.Equal("news", fakeClient.LastRequest.Topic);
        Assert.Equal(["example.com", "github.com"], fakeClient.LastRequest.IncludeDomains);
        Assert.Equal(["spam.com"], fakeClient.LastRequest.ExcludeDomains);
        Assert.True(fakeClient.LastRequest.IncludeRawContent);
        Assert.Equal("flagged result", result.Answer);
    }

    [Fact]
    public async Task SearchAsync_DateConversionToDays()
    {
        var fakeClient = new CapturingTavilyClient(new TavilySearchResponse
        {
            Answer = "date filtered",
            Results = []
        });
        var provider = new TavilySearchProvider(() => fakeClient, _ => "env-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags { FromDate = "2026-01-01", ToDate = "2026-01-31" }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal(30, fakeClient.LastRequest!.Days);
    }

    [Fact]
    public async Task SearchAsync_EmptyResults()
    {
        var fakeClient = new CapturingTavilyClient(new TavilySearchResponse
        {
            Answer = null,
            Results = []
        });
        var provider = new TavilySearchProvider(() => fakeClient, _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = null
        }, new StringWriter());

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public async Task SearchAsync_CredentialError()
    {
        var provider = new TavilySearchProvider(
            () => throw new InvalidOperationException("client should not be created"),
            _ => throw new CommandException("TAVILY_API_KEY is not set", exitCode: 4));

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = null
        }, new StringWriter()));

        Assert.Equal(4, ex.ExitCode);
        Assert.Contains("TAVILY_API_KEY is not set", ex.Message);
    }

    [Fact]
    public async Task SearchAsync_UpstreamApiError()
    {
        var provider = new TavilySearchProvider(
            () => new ThrowingTavilyClient(new CommandException("Tavily API returned 500", exitCode: 2)),
            _ => "env-key");

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "tavily",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = null
        }, new StringWriter()));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("Tavily API returned 500", ex.Message);
    }

    private sealed class CapturingTavilyClient(TavilySearchResponse response) : ITavilyClient
    {
        public TavilySearchRequest? LastRequest { get; private set; }

        public Task<TavilySearchResponse> SearchAsync(TavilySearchRequest request, TextWriter errorOutput)
        {
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class ThrowingTavilyClient(CommandException exception) : ITavilyClient
    {
        public Task<TavilySearchResponse> SearchAsync(TavilySearchRequest request, TextWriter errorOutput)
        {
            return Task.FromException<TavilySearchResponse>(exception);
        }
    }
}
