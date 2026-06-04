using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Grok;

namespace Searchub.Tests;

public class GrokProviderTests
{
    [Fact]
    public void ProviderRegistry_ResolvesGrokProvider()
    {
        var provider = ProviderRegistry.Resolve("grok");

        Assert.Equal(GrokSearchProvider.ProviderId, provider.Descriptor.Id);
        Assert.Equal(GrokSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public void ProviderRegistry_ResolvesGrokWebProvider()
    {
        var provider = ProviderRegistry.Resolve("grok-web");

        Assert.Equal("grok-web", provider.Descriptor.Id);
        Assert.Equal(GrokSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public void ProviderRegistry_ResolvesGrokXProvider()
    {
        var provider = ProviderRegistry.Resolve("grok-x");

        Assert.Equal("grok-x", provider.Descriptor.Id);
        Assert.Equal(GrokSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public void ProviderRegistry_RejectsUnknownProvider()
    {
        var ex = Assert.Throws<CommandException>(() => ProviderRegistry.Resolve("unknown"));

        Assert.Contains("unknown provider 'unknown'", ex.Message);
    }

    [Fact]
    public async Task SearchAsync_UsesDefaultModelCredentialAndNormalizesResult()
    {
        var fakeClient = new CapturingXaiClient(new XaiResponse
        {
            Id = "resp_123",
            Output =
            [
                new XaiOutputItem
                {
                    Content =
                    [
                        new XaiContentBlock
                        {
                            Type = "output_text",
                            Text = "the answer",
                            Annotations =
                            [
                                new XaiAnnotation { Type = "url_citation", Url = "https://example.com", Title = "Example" }
                            ]
                        }
                    ]
                }
            ]
        });
        string? capturedApiKey = null;
        var provider = new GrokSearchProvider("grok", (apiKey, _) =>
        {
            capturedApiKey = apiKey;
            return fakeClient;
        }, _ => "env-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "grok",
            Tool = "",
            Query = "latest AI news",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("env-key", capturedApiKey);
        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal(GrokSearchProvider.DefaultModel, fakeClient.LastRequest!.Model);
        Assert.Equal("latest AI news", fakeClient.LastRequest.Input);
        Assert.Equal(2, fakeClient.LastRequest.Tools.Count); // both web + x
        Assert.Equal("web_search", fakeClient.LastRequest.Tools[0].Type);
        Assert.Equal("x_search", fakeClient.LastRequest.Tools[1].Type);
        Assert.Equal("grok", result.Provider);
        Assert.Equal("both", result.Tool);
        Assert.Equal(GrokSearchProvider.DefaultModel, result.Model);
        Assert.Equal("the answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("resp_123", result.Id);
    }

    [Fact]
    public async Task SearchAsync_UsesExplicitModelAndXFlags()
    {
        var fakeClient = new CapturingXaiClient(new XaiResponse
        {
            Id = "resp_explicit",
            Output =
            [
                new XaiOutputItem
                {
                    Content =
                    [
                        new XaiContentBlock { Type = "output_text", Text = "done" }
                    ]
                }
            ]
        });
        var provider = new GrokSearchProvider("grok-x", (apiKey, _) => fakeClient, _ => "env-key");

        await provider.SearchAsync(new SearchIntent
        {
            Provider = "grok-x",
            Tool = "",
            Query = "product launch",
            Model = "grok-4.1",
            Flags = new SearchFlags
            {
                AllowHandles = ["techcrunch"],
                FromDate = "2026-01-01",
                ToDate = "2026-01-31",
                EnableImageUnderstanding = true,
                EnableVideoUnderstanding = true
            }
        }, new StringWriter());

        Assert.NotNull(fakeClient.LastRequest);
        Assert.Equal("grok-4.1", fakeClient.LastRequest!.Model);
        var tool = Assert.Single(fakeClient.LastRequest.Tools);
        Assert.Equal("x_search", tool.Type);
        Assert.Equal(["techcrunch"], tool.AllowedXHandles);
        Assert.Equal("2026-01-01", tool.FromDate);
        Assert.Equal("2026-01-31", tool.ToDate);
        Assert.True(tool.EnableImageUnderstanding);
        Assert.True(tool.EnableVideoUnderstanding);
    }

    [Fact]
    public async Task SearchAsync_PropagatesUpstreamFailures()
    {
        var provider = new GrokSearchProvider("grok",
            (apiKey, _) => new ThrowingXaiClient(new CommandException("xAI API returned 502", exitCode: 2)),
            _ => "env-key");

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "grok",
            Tool = "",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("xAI API returned 502", ex.Message);
    }

    [Theory]
    [InlineData("grok-web", "x-filter", "X-specific filters require 'grok' or 'grok-x' provider ID")]
    [InlineData("grok-x", "web-filter", "web-specific filters require 'grok' or 'grok-web' provider ID")]
    [InlineData("grok", "domain-conflict", "--allow-domain and --exclude-domain cannot be used together")]
    [InlineData("grok", "handle-conflict", "--allow-handle and --exclude-handle cannot be used together")]
    public async Task SearchAsync_ValidatesProviderSpecificFilters(string mode, string scenario, string expectedMessage)
    {
        var provider = new GrokSearchProvider(mode, (apiKey, _) => throw new InvalidOperationException("client should not be created"), _ => "env-key");
        SearchFlags flags = scenario switch
        {
            "x-filter" => new SearchFlags { AllowHandles = ["techcrunch"] },
            "web-filter" => new SearchFlags { AllowDomains = ["example.com"] },
            "domain-conflict" => new SearchFlags { AllowDomains = ["example.com"], BlockDomains = ["spam.com"] },
            "handle-conflict" => new SearchFlags { AllowHandles = ["techcrunch"], ExcludeHandles = ["spam"] },
            _ => new SearchFlags()
        };

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = mode,
            Tool = "",
            Query = "test",
            Model = null,
            Flags = flags
        }, new StringWriter()));

        Assert.Contains(expectedMessage, ex.Message);
    }

    private sealed class CapturingXaiClient(XaiResponse response) : IXaiClient
    {
        public XaiRequest? LastRequest { get; private set; }

        public Task<XaiResponse> SearchAsync(XaiRequest request, TextWriter errorOutput)
        {
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class ThrowingXaiClient(CommandException exception) : IXaiClient
    {
        public Task<XaiResponse> SearchAsync(XaiRequest request, TextWriter errorOutput)
        {
            return Task.FromException<XaiResponse>(exception);
        }
    }
}