using Searchub.Providers.Gemini;
using Searchub.Models;
using Searchub.Providers;

namespace Searchub.Tests;

public class GeminiProviderTests
{
    [Fact]
    public void ProviderRegistry_ResolvesGeminiProvider()
    {
        var provider = ProviderRegistry.Resolve("gemini");

        Assert.Equal(GeminiSearchProvider.ProviderId, provider.Descriptor.Id);
        Assert.Equal(GeminiSearchProvider.DefaultModel, provider.Descriptor.DefaultModel);
    }

    [Fact]
    public async Task SearchAsync_UsesDefaultModelCredentialAndGroundingTool()
    {
        var fakeClient = new CapturingGeminiClient(new GeminiGenerateContentResponse
        {
            Candidates =
            [
                new GeminiCandidate
                {
                    Content = new GeminiContent
                    {
                        Parts = [new GeminiPart { Text = "grounded answer" }]
                    },
                    GroundingMetadata = new GeminiGroundingMetadata
                    {
                        GroundingChunks =
                        [
                            new GeminiGroundingChunk
                            {
                                Web = new GeminiGroundingWeb { Uri = "https://example.com", Title = "Example" }
                            }
                        ]
                    }
                }
            ]
        });
        string? capturedApiKey = null;
        var provider = new GeminiSearchProvider((apiKey, _) =>
        {
            capturedApiKey = apiKey;
            return fakeClient;
        }, _ => "gemini-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "gemini",
            Tool = "",
            Query = "latest AI news",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("gemini-key", capturedApiKey);
        Assert.Equal(GeminiSearchProvider.DefaultModel, fakeClient.LastModel);
        Assert.NotNull(fakeClient.LastRequest);
        Assert.Single(fakeClient.LastRequest!.Contents);
        Assert.Equal("latest AI news", fakeClient.LastRequest.Contents[0].Parts[0].Text);
        var tool = Assert.Single(fakeClient.LastRequest.Tools!);
        Assert.NotNull(tool.GoogleSearch);
        Assert.Equal("gemini", result.Provider);
        Assert.Equal("web", result.Tool);
        Assert.Equal(GeminiSearchProvider.DefaultModel, result.Model);
        Assert.Equal("grounded answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://example.com", result.Citations[0].Url);
        Assert.Null(result.Id);
    }

    [Fact]
    public async Task SearchAsync_UsesExplicitModel()
    {
        var fakeClient = new CapturingGeminiClient(new GeminiGenerateContentResponse
        {
            Candidates =
            [
                new GeminiCandidate
                {
                    Content = new GeminiContent
                    {
                        Parts = [new GeminiPart { Text = "done" }]
                    }
                }
            ]
        });
        var provider = new GeminiSearchProvider((apiKey, _) => fakeClient, _ => "gemini-key");

        var result = await provider.SearchAsync(new SearchIntent
        {
            Provider = "gemini",
            Tool = "",
            Query = "topic",
            Model = "gemini-2.5-flash",
            Flags = new SearchFlags()
        }, new StringWriter());

        Assert.Equal("gemini-2.5-flash", fakeClient.LastModel);
        Assert.Equal("gemini-2.5-flash", result.Model);
    }

    [Fact]
    public async Task SearchAsync_PropagatesUpstreamFailures()
    {
        var provider = new GeminiSearchProvider(
            (apiKey, _) => new ThrowingGeminiClient(new CommandException("Gemini API returned 503", exitCode: 2)),
            _ => "gemini-key");

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "gemini",
            Tool = "",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(2, ex.ExitCode);
        Assert.Contains("Gemini API returned 503", ex.Message);
    }

    [Fact]
    public async Task SearchAsync_PropagatesMissingCredentialErrors()
    {
        var provider = new GeminiSearchProvider(
            (apiKey, _) => throw new InvalidOperationException("client should not be created"),
            _ => throw new CommandException("GEMINI_API_KEY is not set for provider 'gemini'", exitCode: 1));

        var ex = await Assert.ThrowsAsync<CommandException>(() => provider.SearchAsync(new SearchIntent
        {
            Provider = "gemini",
            Tool = "",
            Query = "test",
            Model = null,
            Flags = new SearchFlags()
        }, new StringWriter()));

        Assert.Equal(1, ex.ExitCode);
        Assert.Contains("GEMINI_API_KEY is not set", ex.Message);
    }

    [Fact]
    public void NormalizeResult_OmitsDuplicateOrMissingCitations()
    {
        var result = GeminiSearchProvider.NormalizeResult("web", GeminiSearchProvider.DefaultModel, new GeminiGenerateContentResponse
        {
            Candidates =
            [
                new GeminiCandidate
                {
                    Content = new GeminiContent
                    {
                        Parts = [new GeminiPart { Text = "answer" }]
                    },
                    GroundingMetadata = new GeminiGroundingMetadata
                    {
                        GroundingChunks =
                        [
                            new GeminiGroundingChunk { Web = new GeminiGroundingWeb { Uri = "https://a.com", Title = "A" } },
                            new GeminiGroundingChunk { Web = new GeminiGroundingWeb { Uri = "https://a.com", Title = "A again" } },
                            new GeminiGroundingChunk { Web = new GeminiGroundingWeb { Title = "Missing URL" } }
                        ]
                    }
                }
            ]
        });

        Assert.Equal("answer", result.Answer);
        Assert.Single(result.Citations);
        Assert.Equal("https://a.com", result.Citations[0].Url);
    }

    [Fact]
    public void NormalizeResult_ReturnsEmptyCitationsWhenGroundingIsMissing()
    {
        var result = GeminiSearchProvider.NormalizeResult("web", GeminiSearchProvider.DefaultModel, new GeminiGenerateContentResponse
        {
            Candidates =
            [
                new GeminiCandidate
                {
                    Content = new GeminiContent
                    {
                        Parts = [new GeminiPart { Text = "answer" }]
                    }
                }
            ]
        });

        Assert.Equal("answer", result.Answer);
        Assert.Empty(result.Citations);
    }

    private sealed class CapturingGeminiClient(GeminiGenerateContentResponse response) : IGeminiClient
    {
        public string? LastModel { get; private set; }

        public GeminiGenerateContentRequest? LastRequest { get; private set; }

        public Task<GeminiGenerateContentResponse> GenerateContentAsync(string model, GeminiGenerateContentRequest request, TextWriter errorOutput)
        {
            LastModel = model;
            LastRequest = request;
            return Task.FromResult(response);
        }
    }

    private sealed class ThrowingGeminiClient(CommandException exception) : IGeminiClient
    {
        public Task<GeminiGenerateContentResponse> GenerateContentAsync(string model, GeminiGenerateContentRequest request, TextWriter errorOutput)
        {
            return Task.FromException<GeminiGenerateContentResponse>(exception);
        }
    }
}
