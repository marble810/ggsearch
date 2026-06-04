using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Bocha;

namespace Searchub.Tests;

public class BochaProviderTests
{
    [Fact]
    public void ProviderRegistry_ResolvesBochaProvider()
    {
        var provider = ProviderRegistry.Resolve("bocha");

        Assert.Equal(BochaSearchProvider.ProviderId, provider.Descriptor.Id);
        Assert.Equal(BochaSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public void ProviderRegistry_BochaAiDisabledByDefault()
    {
        // bocha-ai is disabled by default; enable it via config:
        //   { "providers": { "bocha-ai": { "enabled": true } } }
        var ex = Assert.Throws<CommandException>(() => ProviderRegistry.Resolve("bocha-ai"));

        Assert.Contains("unknown provider 'bocha-ai'", ex.Message);
        Assert.DoesNotContain("bocha-ai", ProviderRegistry.Descriptors.Select(d => d.Id));
    }

    [Fact]
    public void ProviderRegistry_RejectsUnknownProvider()
    {
        var ex = Assert.Throws<CommandException>(() => ProviderRegistry.Resolve("unknown"));

        Assert.Contains("unknown provider 'unknown'", ex.Message);
    }

    [Fact]
    public async Task BochaSearchAsync_UsesDefaultModelAndCredential()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage
                    {
                        Name = "Example",
                        Url = "https://example.com",
                        Snippet = "search snippet",
                        Summary = "ai summary"
                    }
                ]
            }
        });
        string? capturedApiKey = null;
        var provider = new BochaSearchProvider(
            apiKey =>
            {
                capturedApiKey = apiKey;
                return fakeClient;
            },
            _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "latest AI news",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("env-key", capturedApiKey);
        Assert.NotNull(fakeClient.LastWebRequest);
        Assert.Equal("latest AI news", fakeClient.LastWebRequest!.Query);
        Assert.Equal("noLimit", fakeClient.LastWebRequest.Freshness);
        Assert.Equal(10, fakeClient.LastWebRequest.Count);
        Assert.False(fakeClient.LastWebRequest.Summary);
        Assert.Equal("bocha", result.Provider);
        Assert.Equal("web", result.Tool);
        Assert.Equal(BochaSearchProvider.DefaultModel, result.Model);
        Assert.Contains("ai summary", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://example.com", result.Citations[0].Url);
        Assert.Equal("Example", result.Citations[0].Title);
    }

    [Fact]
    public async Task BochaSearchAsync_AppliesFlags()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Url = "https://a.com", Summary = "result" }
                ]
            }
        });
        var provider = new BochaSearchProvider(
            _ => fakeClient,
            _ => "env-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags
            {
                Freshness = "oneWeek",
                Count = 5,
                EnableSummary = true
            }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastWebRequest);
        Assert.Equal("oneWeek", fakeClient.LastWebRequest!.Freshness);
        Assert.Equal(5, fakeClient.LastWebRequest.Count);
        Assert.True(fakeClient.LastWebRequest.Summary);
    }

    [Fact]
    public async Task BochaSearchAsync_WithoutEnableSummary()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Url = "https://a.com", Snippet = "no summary" }
                ]
            }
        });
        var provider = new BochaSearchProvider(
            _ => fakeClient,
            _ => "env-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags
            {
                Freshness = "noLimit",
                Count = 10
            }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastWebRequest);
        Assert.False(fakeClient.LastWebRequest!.Summary);
    }

    [Fact]
    public async Task BochaAiSearchAsync_UsesCorrectEndpointAndDefaults()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            Answer = "AI generated answer text",
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage
                    {
                        Name = "Source",
                        Url = "https://source.com",
                        Summary = "source summary"
                    }
                ]
            }
        });
        string? capturedApiKey = null;
        var provider = new BochaAiSearchProvider(
            apiKey =>
            {
                capturedApiKey = apiKey;
                return fakeClient;
            },
            _ => "bocha-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha-ai",
            Tool = "web",
            Query = "explain quantum computing",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("bocha-key", capturedApiKey);
        Assert.NotNull(fakeClient.LastAiRequest);
        Assert.Equal("explain quantum computing", fakeClient.LastAiRequest!.Query);
        Assert.True(fakeClient.LastAiRequest.Summary); // default true for AI mode
        Assert.True(fakeClient.LastAiRequest.Answer); // default true
        Assert.False(fakeClient.LastAiRequest.Stream); // default false
        Assert.Equal("AI generated answer text", result.Answer);
        Assert.Equal("bocha-ai", result.Provider);
        Assert.Equal("web", result.Tool);
        Assert.Equal(BochaAiSearchProvider.DefaultModel, result.Model);
        Assert.Single(result.Citations);
    }

    [Fact]
    public async Task BochaAiSearchAsync_FallsBackToWebPagesWhenAnswerAbsent()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            Answer = null,
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage
                    {
                        Name = "Fallback",
                        Url = "https://fallback.com",
                        Summary = "fallback summary"
                    }
                ]
            }
        });
        var provider = new BochaAiSearchProvider(
            _ => fakeClient,
            _ => "bocha-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha-ai",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Contains("fallback summary", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://fallback.com", result.Citations[0].Url);
    }

    [Fact]
    public async Task BochaAiSearchAsync_AppliesFreshnessFlag()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            Answer = "answer"
        });
        var provider = new BochaAiSearchProvider(
            _ => fakeClient,
            _ => "bocha-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha-ai",
            Tool = "web",
            Query = "news",
            Model = null,
            Flags = new SearchFlags { Freshness = "oneMonth" }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastAiRequest);
        Assert.Equal("oneMonth", fakeClient.LastAiRequest!.Freshness);
    }

    [Fact]
    public async Task BochaSearchAsync_EmptyResults()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = null
        });
        var provider = new BochaSearchProvider(
            _ => fakeClient,
            _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "nothing",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public async Task BochaSearchAsync_EmptyWebPagesValue()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = new BochaWebPages { Value = [] }
        });
        var provider = new BochaSearchProvider(
            _ => fakeClient,
            _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "nothing",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public async Task BochaSearchAsync_OmitsCitationsWithMissingUrl()
    {
        var fakeClient = new CapturingBochaClient(new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Name = "With URL", Url = "https://a.com", Summary = "a" },
                    new BochaWebPage { Name = "No URL", Summary = "b" },
                    new BochaWebPage { Name = "With URL 2", Url = "https://c.com", Summary = "c" }
                ]
            }
        });
        var provider = new BochaSearchProvider(
            _ => fakeClient,
            _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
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
    public async Task BochaSearchAsync_PropagatesUpstreamFailures()
    {
        var provider = new BochaSearchProvider(
            _ => new ThrowingBochaClient(new CommandException("Bocha API returned 502", exitCode: 2)),
            _ => "env-key");

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("Bocha API returned 502", ex.Message);
    }

    [Fact]
    public async Task BochaSearchAsync_PropagatesMissingCredentialErrors()
    {
        var provider = new BochaSearchProvider(
            _ => throw new InvalidOperationException("client should not be created"),
            _ => throw new CommandException("BOCHA_API_KEY is not set for provider 'bocha'", exitCode: 1));

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "bocha",
            Tool = "web",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(1, ex.ExitCode);
        Assert.Contains("BOCHA_API_KEY is not set", ex.Message);
    }

    [Fact]
    public void NormalizeResult_WebSearch_FormatsSummary()
    {
        var response = new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Summary = "First paragraph" },
                    new BochaWebPage { Summary = "Second paragraph" }
                ]
            }
        };

        var result = BochaSearchProvider.NormalizeResult("bocha", response);

        Assert.Equal("First paragraph\n\nSecond paragraph", result.Answer);
    }

    [Fact]
    public void NormalizeResult_WebSearch_FallsBackToSnippet()
    {
        var response = new BochaSearchResponse
        {
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Snippet = "snippet text" }
                ]
            }
        };

        var result = BochaSearchProvider.NormalizeResult("bocha", response);

        Assert.Equal("snippet text", result.Answer);
    }

    [Fact]
    public void NormalizeResult_WebSearch_ReturnsNoResultsWhenEmpty()
    {
        var response = new BochaSearchResponse
        {
            WebPages = new BochaWebPages { Value = [] }
        };

        var result = BochaSearchProvider.NormalizeResult("bocha", response);

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public void NormalizeResult_AiSearch_UsesAnswerWhenPresent()
    {
        var response = new BochaSearchResponse
        {
            Answer = "AI answer here",
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Url = "https://a.com", Summary = "summary" }
                ]
            }
        };

        var result = BochaAiSearchProvider.NormalizeResult("bocha-ai", response);

        Assert.Equal("AI answer here", result.Answer);
        Assert.Single(result.Citations);
    }

    [Fact]
    public void NormalizeResult_AiSearch_FallsBackToWebPages()
    {
        var response = new BochaSearchResponse
        {
            Answer = null,
            WebPages = new BochaWebPages
            {
                Value =
                [
                    new BochaWebPage { Url = "https://a.com", Summary = "fallback" }
                ]
            }
        };

        var result = BochaAiSearchProvider.NormalizeResult("bocha-ai", response);

        Assert.Equal("fallback", result.Answer);
        Assert.Single(result.Citations);
    }

    [Fact]
    public void NormalizeResult_AiSearch_ReturnsNoResultsWhenEmpty()
    {
        var response = new BochaSearchResponse
        {
            Answer = null,
            WebPages = null
        };

        var result = BochaAiSearchProvider.NormalizeResult("bocha-ai", response);

        Assert.Equal("No results found.", result.Answer);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public void BochaAiDescriptor_HasBochaCredentialKey()
    {
        var provider = new BochaAiSearchProvider();

        Assert.Equal("BOCHA_API_KEY", provider.Descriptor.CredentialKey);
    }

    /// <summary>
    /// Fake BochaClient that captures the last request and returns a fixed response.
    /// </summary>
    private sealed class CapturingBochaClient(BochaSearchResponse response) : IBochaClient
    {
        public BochaSearchRequest? LastWebRequest { get; private set; }
        public BochaAiSearchRequest? LastAiRequest { get; private set; }

        public Task<BochaSearchResponse> WebSearchAsync(BochaSearchRequest request, TextWriter errorOutput)
        {
            LastWebRequest = request;
            return Task.FromResult(response);
        }

        public Task<BochaSearchResponse> AiSearchAsync(BochaAiSearchRequest request, TextWriter errorOutput)
        {
            LastAiRequest = request;
            return Task.FromResult(response);
        }
    }

    /// <summary>
    /// Fake BochaClient that throws a fixed exception on any request.
    /// </summary>
    private sealed class ThrowingBochaClient(CommandException exception) : IBochaClient
    {
        public Task<BochaSearchResponse> WebSearchAsync(BochaSearchRequest request, TextWriter errorOutput)
        {
            return Task.FromException<BochaSearchResponse>(exception);
        }

        public Task<BochaSearchResponse> AiSearchAsync(BochaAiSearchRequest request, TextWriter errorOutput)
        {
            return Task.FromException<BochaSearchResponse>(exception);
        }
    }
}
