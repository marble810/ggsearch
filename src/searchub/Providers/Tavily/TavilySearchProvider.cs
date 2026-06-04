using System.Globalization;
using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Tavily;

namespace Searchub.Providers;

public class TavilySearchProvider : ISearchProvider
{
    private readonly Func<ITavilyClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "tavily";
    public const string DefaultModel = "tavily";

    public TavilySearchProvider()
        : this(() => new TavilyClient(), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    internal TavilySearchProvider(Func<ITavilyClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = ProviderId,
        DisplayName = "Tavily",
        DefaultModel = DefaultModel,
        SupportedTools = ["web"],
        CredentialKey = "TAVILY_API_KEY",
        AllowsCustomBaseUrl = false,
        SupportedFlags =
        [
            new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results (1-20, default 10)", Default = "10" },
            new FlagDeclaration { Name = "--search-depth", Type = "string", Description = "Search depth", Values = ["basic", "advanced"], Default = "basic", ProviderSpecific = true },
            new FlagDeclaration { Name = "--topic", Type = "string", Description = "Search topic", Values = ["general", "news"], Default = "general", ProviderSpecific = true },
            new FlagDeclaration { Name = "--include-domains", Type = "string", Description = "Include only these domains (repeatable)", Repeatable = true },
            new FlagDeclaration { Name = "--exclude-domains", Type = "string", Description = "Exclude these domains (repeatable)", Repeatable = true },
            new FlagDeclaration { Name = "--include-raw-content", Type = "bool", Description = "Include raw page content", ProviderSpecific = true },
            new FlagDeclaration { Name = "--from-date", Type = "date", Description = "Start date (YYYY-MM-DD)" },
            new FlagDeclaration { Name = "--to-date", Type = "date", Description = "End date (YYYY-MM-DD)" },
        ],
        Examples =
        [
            new ExampleInfo { Description = "AI agent web search", Command = "searchub --provider tavily \"latest AI news\"" },
            new ExampleInfo { Description = "Advanced search with raw content", Command = "searchub --provider tavily --search-depth advanced --include-raw-content \"AI research\"" }
        ]
    };

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var client = _clientFactory();
        var flags = intent.Flags ?? new SearchFlags();

        int? days = null;
        if (flags.FromDate is not null && flags.ToDate is not null)
        {
            var fromDate = DateTime.Parse(flags.FromDate, CultureInfo.InvariantCulture);
            var toDate = DateTime.Parse(flags.ToDate, CultureInfo.InvariantCulture);
            days = (int)(toDate - fromDate).TotalDays;
        }

        var request = new TavilySearchRequest
        {
            ApiKey = apiKey,
            Query = intent.Query,
            SearchDepth = flags.SearchDepth ?? "basic",
            Topic = flags.Topic ?? "general",
            MaxResults = flags.Count ?? 10,
            IncludeDomains = flags.IncludeDomains,
            ExcludeDomains = flags.ExcludeDomains,
            IncludeRawContent = flags.IncludeRawContent,
            Days = days
        };

        var response = await client.SearchAsync(request, errorOutput);
        return NormalizeResult(effectiveModel, response);
    }

    internal static SearchResult NormalizeResult(string model, TavilySearchResponse response)
    {
        var answer = !string.IsNullOrEmpty(response.Answer)
            ? response.Answer
            : response.Results.Count > 0
                ? string.Join("\n\n", response.Results.Select(r => r.Content ?? ""))
                : "No results found.";

        var citations = response.Results
            .Where(r => !string.IsNullOrEmpty(r.Url))
            .Select(r => new CliCitation { Url = r.Url!, Title = r.Title })
            .ToList();

        return new SearchResult
        {
            Provider = ProviderId,
            Model = model,
            Tool = "web",
            Answer = answer,
            Citations = citations
        };
    }
}