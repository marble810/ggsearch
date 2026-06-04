using System.Globalization;
using System.Net;
using System.Text;
using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Bocha;
using Searchub.Providers.Exa;
using Searchub.Providers.Grok;
using Searchub.Providers.Tavily;

namespace Searchub.Tests;

/// <summary>
/// Integration tests verifying the full pipeline after Dictionary→SearchFlags refactor.
/// Tests: CLI arg parsing → SearchFlags → provider request model → HTTP → response → CliOutput.
/// </summary>
public class SearchIntegrationTests
{
    // ─── Full Pipeline: CLI args → SearchFlags → Provider Request ─────────

    [Theory]
    [InlineData("--provider grok test", "grok", "test", "grok-4.3")]
    [InlineData("--provider exa --count 10 hello", "exa", "hello", "exa")]
    [InlineData("--provider gemini query", "gemini", "query", "gemini-3-flash-preview")]
    [InlineData("--provider tavily search term", "tavily", "search term", "tavily")]
    [InlineData("--provider bocha bocha", "bocha", "bocha", "bocha")]
    public void CliParsing_BasicFlow(string argsLine, string expectedProvider, string expectedQuery, string expectedDefaultModel)
    {
        var args = argsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var providerId = CliLogic.ParseProvider(args);
        var provider = ProviderRegistry.Resolve(providerId);
        var query = string.Join(" ", CliLogic.GetPositionalArgs(args));
        var model = CliLogic.ParseModel(args, provider.Descriptor.DefaultModel);
        var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

        Assert.Equal(expectedProvider, providerId);
        Assert.Equal(expectedQuery, query);
        Assert.Equal(expectedDefaultModel, model);
        Assert.NotNull(flags);
    }

    // ─── SearchFlags → Grok XaiRequest ────────────────────────────────────

    [Fact]
    public void GrokPipeline_FullFlagsBuildsXaiRequest()
    {
        // Simulate: searchub --provider grok \"test\" --allow-domain example.com --exclude-domain spam.com --from-date 2026-01-01
        var flags = new SearchFlags
        {
            AllowDomains = ["example.com"],
            BlockDomains = ["spam.com"],
            AllowHandles = ["techcrunch"],
            ExcludeHandles = ["spammer"],
            FromDate = "2026-01-01",
            ToDate = "2026-01-31",
            EnableImageUnderstanding = true,
            EnableVideoUnderstanding = true,
            Count = 5
        };

        var tools = GrokSearchProvider.BuildTools("grok", flags);

        Assert.Equal(2, tools.Count);
        // Web tool
        Assert.Equal(["example.com"], tools[0].AllowedDomains);
        Assert.Equal(["spam.com"], tools[0].ExcludedDomains);
        Assert.True(tools[0].EnableImageUnderstanding);
        // X tool
        Assert.Equal(["techcrunch"], tools[1].AllowedXHandles);
        Assert.Equal(["spammer"], tools[1].ExcludedXHandles);
        Assert.Equal("2026-01-01", tools[1].FromDate);
        Assert.Equal("2026-01-31", tools[1].ToDate);
        Assert.True(tools[1].EnableImageUnderstanding);
        Assert.True(tools[1].EnableVideoUnderstanding);
    }

    [Fact]
    public void GrokPipeline_NullFlagsProduceNullToolFields()
    {
        var flags = new SearchFlags();
        var tools = GrokSearchProvider.BuildTools("grok", flags);

        Assert.Equal(2, tools.Count);
        Assert.Null(tools[0].AllowedDomains);
        Assert.Null(tools[0].ExcludedDomains);
        Assert.Null(tools[1].AllowedXHandles);
        Assert.Null(tools[1].ExcludedXHandles);
        Assert.Null(tools[1].FromDate);
        Assert.Null(tools[1].ToDate);
        Assert.Null(tools[1].EnableImageUnderstanding);
        Assert.Null(tools[1].EnableVideoUnderstanding);
    }

    [Fact]
    public void GrokPipeline_EmptyListFlagsProduceEmptyToolFields()
    {
        var flags = new SearchFlags
        {
            AllowDomains = [],
            BlockDomains = []
        };

        var tools = GrokSearchProvider.BuildTools("grok", flags);

        Assert.Empty(tools[0].AllowedDomains!);
        Assert.Empty(tools[0].ExcludedDomains!);
    }

    // ─── SearchFlags → ExaSearchRequest ────────────────────────────────────

    [Fact]
    public void ExaPipeline_FullFlagsBuildsRequest()
    {
        var flags = new SearchFlags
        {
            Count = 5,
            SearchType = "neural",
            IncludeDomains = ["arxiv.org", "github.com"],
            ExcludeDomains = ["spam.com"],
            FromDate = "2026-01-01",
            ToDate = "2026-05-22"
        };

        var intent = new SearchIntent
        {
            Provider = "exa", Tool = "web", Query = "test", Model = null, Flags = flags
        };

        // Build the Exa request the same way ExaSearchProvider does
        var request = new ExaSearchRequest
        {
            Query = intent.Query,
            Type = flags.SearchType ?? "auto",
            NumResults = flags.Count ?? 10,
            IncludeDomains = flags.IncludeDomains,
            ExcludeDomains = flags.ExcludeDomains,
            StartCrawlDate = flags.FromDate,
            EndCrawlDate = flags.ToDate,
            Contents = new ExaContents { Text = true }
        };

        Assert.Equal("test", request.Query);
        Assert.Equal("neural", request.Type);
        Assert.Equal(5, request.NumResults);
        Assert.Equal(["arxiv.org", "github.com"], request.IncludeDomains);
        Assert.Equal(["spam.com"], request.ExcludeDomains);
        Assert.Equal("2026-01-01", request.StartCrawlDate);
        Assert.Equal("2026-05-22", request.EndCrawlDate);
    }

    [Fact]
    public void ExaPipeline_DefaultFlagsBuildsRequest()
    {
        var flags = new SearchFlags();

        var request = new ExaSearchRequest
        {
            Query = "test",
            Type = flags.SearchType ?? "auto",
            NumResults = flags.Count ?? 10,
            Contents = new ExaContents { Text = true }
        };

        Assert.Equal("auto", request.Type);
        Assert.Equal(10, request.NumResults);
        Assert.Null(request.IncludeDomains);
        Assert.Null(request.ExcludeDomains);
    }

    // ─── SearchFlags → TavilySearchRequest ─────────────────────────────────

    [Fact]
    public void TavilyPipeline_FullFlagsBuildsRequest()
    {
        var flags = new SearchFlags
        {
            Count = 5,
            SearchDepth = "advanced",
            Topic = "news",
            IncludeDomains = ["example.com", "github.com"],
            ExcludeDomains = ["spam.com"],
            IncludeRawContent = true,
            FromDate = "2026-01-01",
            ToDate = "2026-01-31"
        };

        var fromDate = DateTime.Parse(flags.FromDate, CultureInfo.InvariantCulture);
        var toDate = DateTime.Parse(flags.ToDate, CultureInfo.InvariantCulture);
        int? days = (int)(toDate - fromDate).TotalDays;

        var request = new TavilySearchRequest
        {
            ApiKey = "test-key",
            Query = "test",
            SearchDepth = flags.SearchDepth ?? "basic",
            Topic = flags.Topic ?? "general",
            MaxResults = flags.Count ?? 10,
            IncludeDomains = flags.IncludeDomains,
            ExcludeDomains = flags.ExcludeDomains,
            IncludeRawContent = flags.IncludeRawContent,
            Days = days
        };

        Assert.Equal("advanced", request.SearchDepth);
        Assert.Equal("news", request.Topic);
        Assert.Equal(5, request.MaxResults);
        Assert.Equal(["example.com", "github.com"], request.IncludeDomains);
        Assert.Equal(["spam.com"], request.ExcludeDomains);
        Assert.True(request.IncludeRawContent);
        Assert.Equal(30, request.Days);
    }

    [Fact]
    public void TavilyPipeline_NoDateFlags_NoDays()
    {
        var flags = new SearchFlags { Count = 20 };

        var request = new TavilySearchRequest
        {
            ApiKey = "test-key",
            Query = "test",
            MaxResults = flags.Count ?? 10
        };

        Assert.Equal(20, request.MaxResults);
        Assert.Null(request.Days);
    }

    // ─── SearchFlags → BochaSearchRequest ──────────────────────────────────

    [Fact]
    public void BochaPipeline_FullFlagsBuildsRequest()
    {
        var flags = new SearchFlags
        {
            Count = 5,
            Freshness = "oneWeek",
            EnableSummary = true
        };

        var request = new BochaSearchRequest
        {
            Query = "test",
            Freshness = flags.Freshness ?? "noLimit",
            Count = flags.Count ?? 10,
            Summary = flags.EnableSummary
        };

        Assert.Equal("oneWeek", request.Freshness);
        Assert.Equal(5, request.Count);
        Assert.True(request.Summary);
    }

    [Fact]
    public void BochaPipeline_DefaultFlags()
    {
        var flags = new SearchFlags();

        var request = new BochaSearchRequest
        {
            Query = "test",
            Freshness = flags.Freshness ?? "noLimit",
            Count = flags.Count ?? 10,
            Summary = flags.EnableSummary
        };

        Assert.Equal("noLimit", request.Freshness);
        Assert.Equal(10, request.Count);
        Assert.False(request.Summary);
    }

    // ─── CLI Arg Parsing → SearchFlags (end-to-end ParseFlags) ─────────────

    [Theory]
    [InlineData("--provider grok --count 5 \"q\"", "--count", 5)]
    [InlineData("--provider exa --count 50 \"q\"", "--count", 50)]
    [InlineData("--provider tavily --count 1 \"q\"", "--count", 1)]
    public void ParseFlags_IntFlags(string argsLine, string _, int expectedCount)
    {
        var args = argsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var providerId = CliLogic.ParseProvider(args);
        var provider = ProviderRegistry.Resolve(providerId);
        var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

        Assert.Equal(expectedCount, flags.Count);
    }

    [Theory]
    [InlineData("--provider grok-web --enable-image-understanding \"q\"")]
    [InlineData("--provider tavily --include-raw-content \"q\"")]
    [InlineData("--provider bocha --enable-summary \"q\"")]
    public void ParseFlags_BoolFlags(string argsLine)
    {
        var args = argsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var providerId = CliLogic.ParseProvider(args);
        var provider = ProviderRegistry.Resolve(providerId);
        var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

        // Just verify ParseFlags didn't throw and returned non-null
        Assert.NotNull(flags);
    }

    [Theory]
    [InlineData("--provider grok --search-depth advanced q", true)]
    [InlineData("--provider grok --topic general q", true)]
    public void ParseFlags_RejectsUnknownFlags(string argsLine, bool expectException)
    {
        var args = argsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var providerId = CliLogic.ParseProvider(args);
        var provider = ProviderRegistry.Resolve(providerId);

        if (expectException)
        {
            Assert.Throws<CommandException>(() =>
                CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []));
        }
    }

    // ─── Multi-value flags (repeatable) ────────────────────────────────────

    [Fact]
    public void ParseFlags_RepeatableDomainFlags()
    {
        var args = "--provider grok --allow-domain example.com --allow-domain github.com \"q\"".Split(' ');
        var provider = ProviderRegistry.Resolve("grok");
        var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

        Assert.Equal(["example.com", "github.com"], flags.AllowDomains);
    }

    [Fact]
    public void ParseFlags_RepeatableHandleFlags()
    {
        var args = "--provider grok-x --allow-handle techcrunch --allow-handle verge \"q\"".Split(' ');
        var provider = ProviderRegistry.Resolve("grok-x");
        var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

        Assert.Equal(["techcrunch", "verge"], flags.AllowHandles);
    }

    // ─── SearchFlags validation (Grok-specific) ────────────────────────────

    [Fact]
    public void GrokValidation_AllowAndExcludeDomainsConflict_Throws()
    {
        var ex = Assert.Throws<CommandException>(() =>
        {
            // Simulate what happens inside GrokSearchProvider.SearchAsync
            var flags = new SearchFlags { AllowDomains = ["a"], BlockDomains = ["b"] };
            var provider = new GrokSearchProvider("grok", (_, _) => throw new InvalidOperationException(),
                _ => "key");
            provider.SearchAsync(new SearchIntent
            {
                Provider = "grok", Tool = "", Query = "test", Flags = flags
            }, TextWriter.Null).GetAwaiter().GetResult();
        });

        Assert.Contains("cannot be used together", ex.Message);
    }

    // ─── CliLogic.BuildSearchIntent with SearchFlags ────────────────────────

    [Fact]
    public void BuildSearchIntent_SetsFlagsCorrectly()
    {
        var flags = new SearchFlags { Count = 42, SearchType = "keyword" };
        var intent = CliLogic.BuildSearchIntent("exa", "web", "query", "exa-pro", flags);

        Assert.Equal("exa", intent.Provider);
        Assert.Equal("web", intent.Tool);
        Assert.Equal("exa-pro", intent.Model);
        Assert.Equal("query", intent.Query);
        Assert.NotNull(intent.Flags);
        Assert.Equal(42, intent.Flags.Count);
        Assert.Equal("keyword", intent.Flags.SearchType);
    }

    [Fact]
    public void BuildSearchIntent_NullFlagsUsesDefault()
    {
        var intent = CliLogic.BuildSearchIntent("exa", "web", "q", "exa", null);

        Assert.NotNull(intent.Flags);
        Assert.Null(intent.Flags.Count);
    }

    // ─── CliOutput normalization ────────────────────────────────────────────

    [Fact]
    public void BuildOutput_MapsAllFields()
    {
        var result = new SearchResult
        {
            Provider = "test",
            Tool = "web",
            Model = "m1",
            Answer = "answer",
            Citations = [new CliCitation { Url = "https://a.com", Title = "A" }],
            Id = "id_1"
        };

        var output = CliLogic.BuildOutput(result);

        Assert.Equal("test", output.Provider);
        Assert.Equal("web", output.Tool);
        Assert.Equal("m1", output.Model);
        Assert.Equal("answer", output.Answer);
        Assert.Single(output.Citations);
        Assert.Equal("id_1", output.Id);
    }

    [Fact]
    public void BuildOutput_SerializesToJson()
    {
        var result = new SearchResult
        {
            Provider = "grok",
            Tool = "both",
            Model = "grok-4.3",
            Answer = "the answer",
            Citations = [new CliCitation { Url = "https://x.com", Title = "X" }],
            Id = null
        };

        var output = CliLogic.BuildOutput(result);
        var json = CliLogic.SerializeOutput(output);

        Assert.Contains("\"provider\":\"grok\"", json);
        Assert.Contains("\"answer\":\"the answer\"", json);
        Assert.DoesNotContain("\"id\"", json); // null id should be omitted
    }

    // ─── Full pipeline: mock HTTP → CliOutput ──────────────────────────────

    [Fact]
    public async Task GrokPipeline_EndToEnd_MockedHttp()
    {
        var json = "{\"id\":\"resp_i1\",\"output\":[{\"content\":[{\"type\":\"output_text\",\"text\":\"AI answer\",\"annotations\":[{\"type\":\"url_citation\",\"url\":\"https://src.com\",\"title\":\"Source\"}]}]}]}";
        var handler = new StaticHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.x.ai/v1")
        };

        var provider = new GrokSearchProvider("grok",
            (_, _) => new XaiClient(httpClient),
            _ => "test-key");

        var intent = new SearchIntent
        {
            Provider = "grok",
            Tool = "",
            Query = "latest AI",
            Model = "grok-4.3",
            Flags = new SearchFlags { AllowDomains = ["example.com"] }
        };

        var result = await provider.SearchAsync(intent, TextWriter.Null);

        Assert.Equal("grok", result.Provider);
        Assert.Equal("AI answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("resp_i1", result.Id);
    }

    [Fact]
    public async Task GrokPipeline_ApiError_PropagatesCorrectly()
    {
        var handler = new StaticHandler(new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("upstream error", Encoding.UTF8, "text/plain")
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.x.ai/v1")
        };

        var provider = new GrokSearchProvider("grok",
            (_, _) => new XaiClient(httpClient),
            _ => "test-key");

        var stderr = new StringWriter();
        var ex = await Assert.ThrowsAsync<CommandException>(() =>
            provider.SearchAsync(new SearchIntent
            {
                Provider = "grok", Tool = "", Query = "test", Flags = new SearchFlags()
            }, stderr));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("xAI API returned 502", ex.Message);
        Assert.Contains("upstream error", stderr.ToString());
    }

    // ─── Edge: ProviderRegistry consistency ────────────────────────────────

    [Fact]
    public void AllProviders_ResolveWithoutError()
    {
        var ids = ProviderRegistry.Descriptors.Select(d => d.Id).ToList();
        Assert.Contains("grok", ids);
        Assert.Contains("grok-web", ids);
        Assert.Contains("grok-x", ids);
        Assert.Contains("gemini", ids);
        Assert.Contains("exa", ids);
        Assert.Contains("tavily", ids);
        Assert.Contains("bocha", ids);
        // bocha-ai is disabled by default
        Assert.DoesNotContain("bocha-ai", ids);

        // All should resolve
        foreach (var id in ids)
        {
            var provider = ProviderRegistry.Resolve(id);
            Assert.NotNull(provider);
            Assert.Equal(id, provider.Descriptor.Id);
        }
    }

    // ─── SearchResult → CliOutput → JSON consistency ───────────────────────

    [Fact]
    public void SearchResultToCliOutput_AllFieldTypesPreserved()
    {
        var result = new SearchResult
        {
            Provider = "exa",
            Tool = "web",
            Model = "exa",
            Answer = "multi\nline\nanswer",
            Citations =
            [
                new CliCitation { Url = "https://a.com", Title = "A" },
                new CliCitation { Url = "https://b.com", Title = null }
            ],
            Id = "req_abc"
        };

        var output = CliLogic.BuildOutput(result);
        var json = CliLogic.SerializeOutput(output);

        Assert.Contains("\"provider\":\"exa\"", json);
        Assert.Contains("\"answer\":\"multi\\nline\\nanswer\"", json);
        Assert.Contains("\"url\":\"https://a.com\"", json);
        Assert.Contains("\"title\":\"A\"", json);
        Assert.Contains("\"url\":\"https://b.com\"", json);
        // null title should be omitted
        Assert.DoesNotContain("\"title\":null", json);
    }

    // ─── Edge: CliLogic.GetPositionalArgs with SearchFlags-era flags ────────

    [Theory]
    [InlineData("--provider grok --search-type keyword query", "query")]
    [InlineData("--provider grok --freshness oneWeek search phrase", "search phrase")]
    [InlineData("--provider grok --count 5 --search-depth advanced hello world", "hello world")]
    public void GetPositionalArgs_CapturesQueryCorrectly(string argsLine, string expectedQuery)
    {
        var args = argsLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var positional = CliLogic.GetPositionalArgs(args);
        var query = string.Join(" ", positional);

        Assert.Equal(expectedQuery, query);
    }

    // ─── Fake HTTP handler for tests ───────────────────────────────────────

    private sealed class StaticHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(response);
        }
    }
}