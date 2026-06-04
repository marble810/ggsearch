using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Bocha;

namespace Searchub.Providers.Bocha;

public class BochaAiSearchProvider : ISearchProvider
{
    private readonly Func<string, IBochaClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "bocha-ai";
    public const string DefaultModel = "bocha-ai";

    public BochaAiSearchProvider()
        : this(apiKey => new BochaClient(apiKey), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    internal BochaAiSearchProvider(Func<string, IBochaClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = ProviderId,
        DisplayName = "Bocha AI Search",
        DefaultModel = DefaultModel,
        SupportedTools = ["web"],
        CredentialKey = "BOCHA_API_KEY",
        AllowsCustomBaseUrl = false,
        SupportedFlags =
        [
            new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results (1-50, default 10)", Default = "10" },
            new FlagDeclaration { Name = "--freshness", Type = "string", Description = "Time range filter", Values = ["noLimit", "oneDay", "oneWeek", "oneMonth", "oneYear"], Default = "noLimit", ProviderSpecific = true },
            new FlagDeclaration { Name = "--enable-summary", Type = "bool", Description = "Enable AI summary of results", Default = "true", ProviderSpecific = true },
        ],
        Examples =
        [
            new ExampleInfo { Description = "AI-powered search with answer", Command = "searchub --provider bocha-ai \"explain quantum computing\"" },
            new ExampleInfo { Description = "AI search with freshness filter", Command = "searchub --provider bocha-ai --freshness oneMonth \"recent AI breakthroughs\"" }
        ]
    };

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var client = _clientFactory(apiKey);
        var flags = intent.Flags ?? new SearchFlags();

        var request = new BochaAiSearchRequest
        {
            Query = intent.Query,
            Freshness = flags.Freshness ?? "noLimit",
            Count = flags.Count ?? 10,
            Summary = true,
            Answer = true,
            Stream = false
        };

        var response = await client.AiSearchAsync(request, errorOutput);
        return NormalizeResult(effectiveModel, response);
    }

    internal static SearchResult NormalizeResult(string model, BochaSearchResponse response)
    {
        string answer;
        var citations = new List<CliCitation>();

        if (!string.IsNullOrEmpty(response.Answer))
        {
            answer = response.Answer;
        }
        else if (response.WebPages?.Value is { Count: > 0 } webPages)
        {
            answer = string.Join("\n\n", webPages.Select(p => p.Summary ?? p.Snippet ?? ""));
        }
        else
        {
            answer = "No results found.";
        }

        if (response.WebPages?.Value is { Count: > 0 } citationPages)
        {
            citations = citationPages
                .Where(p => !string.IsNullOrEmpty(p.Url))
                .Select(p => new CliCitation { Url = p.Url!, Title = p.Name })
                .ToList();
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