using Searchub;
using Searchub.Models;
using Searchub.Providers;

namespace Searchub.Tests;

public class RequestShapingTests
{
    [Fact]
    public void WebTool_CreatesOnlyWebSearchTool()
    {
        var flags = new SearchFlags();
        var tools = GrokSearchProvider.BuildTools("grok-web", flags);

        Assert.Single(tools);
        Assert.Equal("web_search", tools[0].Type);
        Assert.Null(tools[0].AllowedXHandles);
        Assert.Null(tools[0].ExcludedXHandles);
    }

    [Fact]
    public void XTool_CreatesOnlyXSearchTool()
    {
        var flags = new SearchFlags();
        var tools = GrokSearchProvider.BuildTools("grok-x", flags);

        Assert.Single(tools);
        Assert.Equal("x_search", tools[0].Type);
        Assert.Null(tools[0].AllowedDomains);
        Assert.Null(tools[0].ExcludedDomains);
    }

    [Fact]
    public void BothTool_CreatesBothSearchTools()
    {
        var flags = new SearchFlags();
        var tools = GrokSearchProvider.BuildTools("grok", flags);

        Assert.Equal(2, tools.Count);
        Assert.Equal("web_search", tools[0].Type);
        Assert.Equal("x_search", tools[1].Type);
    }

    [Fact]
    public void WebSearchWithDomainFilters_IncludesSearchFilters()
    {
        var flags = new SearchFlags { AllowDomains = ["example.com"] };
        var tools = GrokSearchProvider.BuildTools("grok-web", flags);

        var webTool = tools[0];
        Assert.Equal(["example.com"], webTool.AllowedDomains);
    }

    [Fact]
    public void XSearchWithHandleFilters_IncludesUserFilters()
    {
        var flags = new SearchFlags { ExcludeHandles = ["spam"] };
        var tools = GrokSearchProvider.BuildTools("grok-x", flags);

        var xTool = tools[0];
        Assert.Equal(["spam"], xTool.ExcludedXHandles);
    }

    [Fact]
    public void XSearchWithDateFilters_IncludesDateRange()
    {
        var flags = new SearchFlags { FromDate = "2026-01-01", ToDate = "2026-01-31" };
        var tools = GrokSearchProvider.BuildTools("grok-x", flags);

        var xTool = tools[0];
        Assert.Equal("2026-01-01", xTool.FromDate);
        Assert.Equal("2026-01-31", xTool.ToDate);
    }

    [Fact]
    public void ParseModel_ReturnsDefaultWhenMissing()
    {
        var model = CliLogic.ParseModel(["--provider", "grok"], GrokSearchProvider.DefaultModel);

        Assert.Equal(GrokSearchProvider.DefaultModel, model);
    }

    [Fact]
    public void ParseModel_ReturnsExplicitValue()
    {
        var model = CliLogic.ParseModel(["--provider", "grok", "--model", "grok-4.1"], GrokSearchProvider.DefaultModel);

        Assert.Equal("grok-4.1", model);
    }

    [Fact]
    public void ParseModel_ThrowsWhenValueMissing()
    {
        Assert.Throws<CommandException>(() =>
            CliLogic.ParseModel(["--provider", "grok", "--model"], GrokSearchProvider.DefaultModel));
    }

    [Fact]
    public void ParseProvider_ReturnsExplicitValue()
    {
        var provider = CliLogic.ParseProvider(["--provider", "grok"]);

        Assert.Equal("grok", provider);
    }

    [Fact]
    public void ParseProvider_ThrowsWhenMissing()
    {
        Assert.Throws<CommandException>(() => CliLogic.ParseProvider([]));
    }

    [Fact]
    public void WebSearchWithImageUnderstanding_SetsFlag()
    {
        var flags = CliLogic.ParseFlags(["--provider", "grok-web", "--enable-image-understanding"],
            new GrokSearchProvider("grok-web").Descriptor.SupportedFlags ?? []);
        var tools = GrokSearchProvider.BuildTools("grok-web", flags);

        Assert.True(tools[0].EnableImageUnderstanding);
    }

    [Fact]
    public void XSearchWithMediaUnderstanding_SetsFlags()
    {
        var flags = CliLogic.ParseFlags(["--provider", "grok-x", "--enable-image-understanding", "--enable-video-understanding"],
            new GrokSearchProvider("grok-x").Descriptor.SupportedFlags ?? []);
        var tools = GrokSearchProvider.BuildTools("grok-x", flags);

        Assert.True(tools[0].EnableImageUnderstanding);
        Assert.True(tools[0].EnableVideoUnderstanding);
    }

    [Fact]
    public void GetPositionalArgs_ExcludesFlagsAndValues()
    {
        var result = CliLogic.GetPositionalArgs(
            ["--provider", "grok", "--allow-domain", "example.com", "my search query"]);

        Assert.Equal(["my search query"], result);
    }

    [Fact]
    public void GetPositionalArgs_ReturnsEmptyForNoPositional()
    {
        var result = CliLogic.GetPositionalArgs(
            ["--provider", "grok"]);

        Assert.Empty(result);
    }
}