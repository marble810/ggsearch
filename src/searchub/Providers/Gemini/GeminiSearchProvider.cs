using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Gemini;

namespace Searchub.Providers;

public class GeminiSearchProvider : ISearchProvider
{
    private readonly Func<string, string?, IGeminiClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "gemini";
    public const string DefaultModel = "gemini-3-flash-preview";

    public GeminiSearchProvider()
        : this((apiKey, _) => new GeminiClient(apiKey), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    internal GeminiSearchProvider(Func<string, string?, IGeminiClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = ProviderId,
        DisplayName = "Gemini / Google",
        DefaultModel = DefaultModel,
        SupportedTools = ["web"],
        CredentialKey = "GEMINI_API_KEY",
        AllowsCustomBaseUrl = true,
        SupportedFlags = [],
        Limitations =
        [
            "Supports Google Search web grounding only."
        ],
        Examples =
        [
            new ExampleInfo { Description = "Grounded web search", Command = "searchub --provider gemini \"latest AI news\"" },
            new ExampleInfo { Description = "Grounded web search with explicit model", Command = "searchub --provider gemini --model gemini-3-flash-preview \"topic\"" }
        ]
    };

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var baseUrl = ConfigLoader.GetBaseUrl(ProviderId, Descriptor.AllowsCustomBaseUrl);
        var client = _clientFactory(apiKey, baseUrl);
        var request = BuildRequest(intent.Query);
        var response = await client.GenerateContentAsync(effectiveModel, request, errorOutput);

        return NormalizeResult("web", effectiveModel, response);
    }

    internal static GeminiGenerateContentRequest BuildRequest(string query)
    {
        return new GeminiGenerateContentRequest
        {
            Contents =
            [
                new GeminiContent
                {
                    Parts = [new GeminiPart { Text = query }]
                }
            ],
            Tools = [new GeminiTool { GoogleSearch = new GeminiGoogleSearchTool() }]
        };
    }

    internal static SearchResult NormalizeResult(string tool, string model, GeminiGenerateContentResponse response)
    {
        return new SearchResult
        {
            Provider = ProviderId,
            Tool = tool,
            Model = model,
            Answer = ExtractAnswer(response),
            Citations = ExtractCitations(response)
        };
    }

    internal static string ExtractAnswer(GeminiGenerateContentResponse response)
    {
        foreach (var candidate in response.Candidates)
        {
            var parts = candidate.Content?.Parts;
            if (parts is null) continue;

            foreach (var part in parts)
            {
                if (!string.IsNullOrEmpty(part.Text))
                    return part.Text;
            }
        }

        return string.Empty;
    }

    internal static List<CliCitation> ExtractCitations(GeminiGenerateContentResponse response)
    {
        var citations = new List<CliCitation>();
        var seenUrls = new HashSet<string>(StringComparer.Ordinal);

        foreach (var candidate in response.Candidates)
        {
            var chunks = candidate.GroundingMetadata?.GroundingChunks;
            if (chunks is null) continue;

            foreach (var chunk in chunks)
            {
                var web = chunk.Web;
                if (string.IsNullOrEmpty(web?.Uri) || !seenUrls.Add(web.Uri))
                    continue;

                citations.Add(new CliCitation
                {
                    Url = web.Uri,
                    Title = web.Title
                });
            }
        }

        return citations;
    }
}
