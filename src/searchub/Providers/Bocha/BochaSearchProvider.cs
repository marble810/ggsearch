using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Bocha;

namespace Searchub.Providers.Bocha;

public class BochaSearchProvider : ISearchProvider
{
    private readonly Func<string, IBochaClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "bocha";
    public const string DefaultModel = "bocha";

    public BochaSearchProvider()
        : this(apiKey => new BochaClient(apiKey), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    internal BochaSearchProvider(Func<string, IBochaClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = ProviderId,
        DisplayName = "Bocha Web Search",
        DefaultModel = DefaultModel,
        SupportedTools = ["web"],
        CredentialKey = "BOCHA_API_KEY",
        AllowsCustomBaseUrl = false,
        SupportedFlags =
        [
            new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results (1-50, default 10)", Default = "10" },
            new FlagDeclaration { Name = "--freshness", Type = "string", Description = "Time range filter", Values = ["noLimit", "oneDay", "oneWeek", "oneMonth", "oneYear"], Default = "noLimit", ProviderSpecific = true },
            new FlagDeclaration { Name = "--enable-summary", Type = "bool", Description = "Enable AI summary of results", ProviderSpecific = true },
        ],
        Examples =
        [
            new ExampleInfo { Description = "Web search", Command = "searchub --provider bocha \"latest AI news\"" },
            new ExampleInfo { Description = "Search with summary", Command = "searchub --provider bocha --enable-summary --freshness oneWeek \"topic\"" }
        ]
    };

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var client = _clientFactory(apiKey);
        var flags = intent.Flags ?? new SearchFlags();

        var request = new BochaSearchRequest
        {
            Query = intent.Query,
            Freshness = flags.Freshness ?? "noLimit",
            Count = flags.Count ?? 10,
            Summary = flags.EnableSummary
        };

        var response = await client.WebSearchAsync(request, errorOutput);
        return NormalizeResult(effectiveModel, response);
    }

    internal static SearchResult NormalizeResult(string model, BochaSearchResponse response)
    {
        string answer;
        var citations = new List<CliCitation>();

        if (response.WebPages?.Value is { Count: > 0 } pages)
        {
            answer = string.Join("\n\n", pages.Select(p => p.Summary ?? p.Snippet ?? ""));
            citations = pages
                .Where(p => !string.IsNullOrEmpty(p.Url))
                .Select(p => new CliCitation { Url = p.Url!, Title = p.Name })
                .ToList();
        }
        else
        {
            answer = "No results found.";
        }

        return new SearchResult
        {
            Provider = ProviderId,
            Tool = "web",
            Model = model,
            Answer = answer,
            Citations = citations
        };
    }
}