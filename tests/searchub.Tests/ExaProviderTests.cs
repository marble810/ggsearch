using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Exa;

namespace Searchub.Tests;

public class ExaProviderTests
{
    [Fact]
    public void ProviderRegistry_ResolvesExaProvider()
    {
        var provider = ProviderRegistry.Resolve("exa");

        Assert.Equal(ExaSearchProvider.ProviderId, provider.Descriptor.Id);
        Assert.Equal(ExaSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public async Task SearchAsync_UsesDefaultModelCredentialAndNormalizesResult()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            RequestId = "req_123",
            Results =
            [
                new ExaResult
                {
                    Title = "Example",
                    Url = "https://example.com",
                    Text = "the answer"
                }
            ]
        });
        string? capturedApiKey = null;
        string? capturedBaseUrl = null;
        var provider = new ExaSearchProvider((apiKey, baseUrl) =>
        {
            capturedApiKey = apiKey;
            capturedBaseUrl = baseUrl;
            return fakeClient;
        }, _ => "exa-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "latest AI research",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("exa-key", capturedApiKey);
        Assert.Null(capturedBaseUrl);
        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal(ExaSearchProvider.DefaultModel, result.Model);
        Assert.Equal("latest AI research", fakeClient.LastRequest!.Query);
        Assert.Equal("auto", fakeClient.LastRequest.Type);
        Assert.Equal(10, fakeClient.LastRequest.NumResults);
        Assert.True(fakeClient.LastRequest.Contents?.Text);
        Assert.Equal("exa", result.Provider);
        Assert.Equal("web", result.Tool);
        Assert.Equal("the answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://example.com", result.Citations[0].Url);
        Assert.Equal("Example", result.Citations[0].Title);
        Assert.Equal("req_123", result.Id);
    }

    [Fact]
    public async Task SearchAsync_UsesExplicitModel()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Title = "Result", Url = "https://example.com", Text = "done" }
            ]
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "topic",
            Model = "exa-pro",
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("exa-pro", result.Model);
    }

    [Fact]
    public async Task SearchAsync_AppliesSearchTypeAndCountFlags()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Url = "https://a.com", Text = "result" }
            ]
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags { SearchType = "neural", Count = 5 }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal("neural", fakeClient.LastRequest!.Type);
        Assert.Equal(5, fakeClient.LastRequest.NumResults);
    }

    [Fact]
    public async Task SearchAsync_AppliesDomainFilters()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Url = "https://arxiv.org/abs/1234", Text = "paper" }
            ]
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "machine learning",
            Model = null,
            Flags = new SearchFlags { IncludeDomains = ["arxiv.org"], ExcludeDomains = ["spam.com"] }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal(["arxiv.org"], fakeClient.LastRequest!.IncludeDomains);
        Assert.Equal(["spam.com"], fakeClient.LastRequest.ExcludeDomains);
    }

    [Fact]
    public async Task SearchAsync_AppliesDateFilters()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Url = "https://example.com", Text = "dated" }
            ]
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "news",
            Model = null,
            Flags = new SearchFlags { FromDate = "2026-01-01", ToDate = "2026-05-22" }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal("2026-01-01", fakeClient.LastRequest!.StartCrawlDate);
        Assert.Equal("2026-05-22", fakeClient.LastRequest.EndCrawlDate);
    }

    [Fact]
    public async Task SearchAsync_EmptyResults()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results = [],
            RequestId = "req_empty"
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "nothing",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
        Assert.Equal("req_empty", result.Id);
    }

    [Fact]
    public async Task SearchAsync_OmitsCitationsWithMissingUrl()
    {
        var fakeClient = new CapturingExaClient(new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Title = "With URL", Url = "https://a.com", Text = "a" },
                new ExaResult { Title = "No URL", Text = "b" },
                new ExaResult { Title = "With URL again", Url = "https://c.com", Text = "c" }
            ]
        });
        var provider = new ExaSearchProvider((_, _) => fakeClient, _ => "exa-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal(2, result.Citations.Count);
        Assert.Equal("https://a.com", result.Citations[0].Url);
        Assert.Equal("https://c.com", result.Citations[1].Url);
    }

    [Fact]
    public async Task SearchAsync_PropagatesUpstreamFailures()
    {
        var provider = new ExaSearchProvider(
            (_, _) => new ThrowingExaClient(new CommandException("Exa API returned 502", exitCode: 2)),
            _ => "exa-key");

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("Exa API returned 502", ex.Message);
    }

    [Fact]
    public async Task SearchAsync_PropagatesMissingCredentialErrors()
    {
        var provider = new ExaSearchProvider(
            (_, _) => throw new InvalidOperationException("client should not be created"),
            _ => throw new CommandException("EXA_API_KEY is not set for provider 'exa'", exitCode: 1));

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "exa",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(1, ex.ExitCode);
        Assert.Contains("EXA_API_KEY is not set", ex.Message);
    }

    [Fact]
    public void NormalizeResult_FormatsAnswerWithNewlines()
    {
        var response = new ExaSearchResponse
        {
            Results =
            [
                new ExaResult { Text = "First paragraph" },
                new ExaResult { Text = "Second paragraph" }
            ]
        };

        var result = ExaSearchProvider.NormalizeResult("web", "exa", response);

        Assert.Equal("First paragraph\n\nSecond paragraph", result.Answer);
    }

    [Fact]
    public void NormalizeResult_ReturnsNoResultsWhenEmpty()
    {
        var response = new ExaSearchResponse { Results = [] };

        var result = ExaSearchProvider.NormalizeResult("web", "exa", response);

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    private sealed class CapturingExaClient(ExaSearchResponse response) : IExaClient
    {
        public ExaSearchRequest? LastRequest { get; private set; }

        public Task<ExaSearchResponse> SearchAsync(ExaSearchRequest request, TextWriter errorOutput)
        {
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class ThrowingExaClient(CommandException exception) : IExaClient
    {
        public Task<ExaSearchResponse> SearchAsync(ExaSearchRequest request, TextWriter errorOutput)
        {
            return Task.FromException<ExaSearchResponse>(exception);
        }
    }
}
