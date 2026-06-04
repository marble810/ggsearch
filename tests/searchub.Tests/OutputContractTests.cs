using System.Text.Json;
using Searchub;
using Searchub.Models;
using Searchub.Providers;
using Searchub.Providers.Grok;

namespace Searchub.Tests;

public class OutputContractTests
{
    [Fact]
    public void BuildOutput_IncludesProviderToolModelAnswerAndCitations()
    {
        var result = new SearchResult
        {
            Provider = "grok",
            Tool = "web",
            Model = GrokSearchProvider.DefaultModel,
            Answer = "the answer",
            Citations = [new CliCitation { Url = "https://example.com", Title = "Example" }],
            Id = "resp_123"
        };

        var output = CliLogic.BuildOutput(result);

        Assert.Equal("grok", output.Provider);
        Assert.Equal("web", output.Tool);
        Assert.Equal(GrokSearchProvider.DefaultModel, output.Model);
        Assert.Equal("the answer", output.Answer);
        Assert.Single(output.Citations);
        Assert.Equal("https://example.com", output.Citations[0].Url);
        Assert.Equal("Example", output.Citations[0].Title);
        Assert.Equal("resp_123", output.Id);
    }

    [Fact]
    public void BuildOutput_OmitsIdWhenNull()
    {
        var result = new SearchResult
        {
            Provider = "grok",
            Tool = "x",
            Model = "grok-4.1",
            Answer = "answer",
            Citations = []
        };

        var output = CliLogic.BuildOutput(result);
        Assert.Null(output.Id);
        Assert.Equal("grok-4.1", output.Model);
    }

    [Fact]
    public void SerializeOutput_ValidJson()
    {
        var output = new CliOutput
        {
            Provider = "grok",
            Tool = "web",
            Model = GrokSearchProvider.DefaultModel,
            Answer = "test answer",
            Citations = [new CliCitation { Url = "https://x.ai", Title = "xAI" }],
            Id = "resp_1"
        };

        var json = CliLogic.SerializeOutput(output);
        var doc = JsonDocument.Parse(json);

        Assert.Equal("grok", doc.RootElement.GetProperty("provider").GetString());
        Assert.Equal("web", doc.RootElement.GetProperty("tool").GetString());
        Assert.Equal("test answer", doc.RootElement.GetProperty("answer").GetString());
        Assert.Single(doc.RootElement.GetProperty("citations").EnumerateArray());
        Assert.Equal("resp_1", doc.RootElement.GetProperty("id").GetString());
    }

    [Fact]
    public void NormalizeResult_ReturnsEmptyAnswerForNoText()
    {
        var response = new XaiResponse
        {
            Id = "resp_1",
            Output =
            [
                new XaiOutputItem
                {
                    Content =
                    [
                        new XaiContentBlock { Type = "thinking", Text = "thinking..." }
                    ]
                }
            ]
        };

        var result = GrokSearchProvider.NormalizeResult("grok", "web", GrokSearchProvider.DefaultModel, response);
        Assert.Empty(result.Answer);
    }

    [Fact]
    public void NormalizeResult_ReturnsOnlyUrlCitations()
    {
        var response = new XaiResponse
        {
            Id = "resp_1",
            Output =
            [
                new XaiOutputItem
                {
                    Content =
                    [
                        new XaiContentBlock
                        {
                            Type = "output_text",
                            Text = "answer",
                            Annotations =
                            [
                                new XaiAnnotation { Type = "url_citation", Url = "https://a.com", Title = "A" },
                                new XaiAnnotation { Type = "other", Url = "", Title = null }
                            ]
                        }
                    ]
                }
            ]
        };

        var result = GrokSearchProvider.NormalizeResult("grok", "web", GrokSearchProvider.DefaultModel, response);
        Assert.Single(result.Citations);
        Assert.Equal("https://a.com", result.Citations[0].Url);
    }

    [Fact]
    public void NormalizeResult_WithBothTools()
    {
        var response = new XaiResponse
        {
            Id = "resp_both",
            Output =
            [
                new XaiOutputItem
                {
                    Content =
                    [
                        new XaiContentBlock { Type = "output_text", Text = "combined result" }
                    ]
                }
            ]
        };

        var result = GrokSearchProvider.NormalizeResult("grok", "both", GrokSearchProvider.DefaultModel, response);
        Assert.Equal("grok", result.Provider);
        Assert.Equal("both", result.Tool);
    }
}
