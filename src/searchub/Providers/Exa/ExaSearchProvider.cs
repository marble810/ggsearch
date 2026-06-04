using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Exa;

namespace Searchub.Providers;

public class ExaSearchProvider : ISearchProvider
{
    private readonly Func<string, string?, IExaClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "exa";
    public const string DefaultModel = "exa";

    public ExaSearchProvider()
        : this((apiKey, baseUrl) => new ExaClient(apiKey, baseUrl), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    internal ExaSearchProvider(Func<string, string?, IExaClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = ProviderId,
        DisplayName = "Exa",
        DefaultModel = DefaultModel,
        SupportedTools = ["web"],
        CredentialKey = "EXA_API_KEY",
        AllowsCustomBaseUrl = false,
        SupportedFlags =
        [
            new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results (1-50, default 10)", Default = "10" },
            new FlagDeclaration { Name = "--search-type", Type = "string", Description = "Search type", Values = ["neural", "keyword", "auto"], Default = "auto" },
            new FlagDeclaration { Name = "--include-domains", Type = "string", Description = "Include only these domains (repeatable)", Repeatable = true, ProviderSpecific = true },
            new FlagDeclaration { Name = "--exclude-domains", Type = "string", Description = "Exclude these domains (repeatable)", Repeatable = true, ProviderSpecific = true },
            new FlagDeclaration { Name = "--from-date", Type = "date", Description = "Start date (YYYY-MM-DD)" },
            new FlagDeclaration { Name = "--to-date", Type = "date", Description = "End date (YYYY-MM-DD)" },
        ],
        Examples =
        [
            new ExampleInfo { Description = "Semantic web search", Command = "searchub --provider exa \"latest AI research\"" },
            new ExampleInfo { Description = "Search with domain filter", Command = "searchub --provider exa --include-domains arxiv.org \"machine learning\"" }
        ]
    };

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var baseUrl = ConfigLoader.GetBaseUrl(ProviderId, Descriptor.AllowsCustomBaseUrl);
        var client = _clientFactory(apiKey, baseUrl);
        var flags = intent.Flags ?? new SearchFlags();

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

        var response = await client.SearchAsync(request, errorOutput);
        return NormalizeResult(intent.Tool, effectiveModel, response);
    }

    internal static SearchResult NormalizeResult(string tool, string model, ExaSearchResponse response)
    {
        var answer = response.Results.Count > 0
            ? string.Join("\n\n", response.Results.Select(r => r.Text ?? ""))
            : "No results found.";

        var citations = response.Results
            .Where(r => !string.IsNullOrEmpty(r.Url))
            .Select(r => new CliCitation { Url = r.Url!, Title = r.Title })
            .ToList();

        return new SearchResult
        {
            Provider = ProviderId,
            Tool = tool,
            Model = model,
            Answer = answer,
            Citations = citations,
            Id = response.RequestId
        };
    }
}