using Searchub.Configuration;
using Searchub.Models;
using Searchub.Providers.Grok;

namespace Searchub.Providers;

public class GrokSearchProvider : ISearchProvider
{
    private readonly string _mode;
    private readonly Func<string, string?, IXaiClient> _clientFactory;
    private readonly Func<TextWriter, string> _credentialResolver;

    public const string ProviderId = "grok";
    public const string DefaultModel = "grok-4.3";

    private ProviderDescriptor? _descriptor;
    public ProviderDescriptor Descriptor
    {
        get
        {
            _descriptor ??= BuildDescriptor();
            return _descriptor;
        }
    }

    public GrokSearchProvider()
        : this(ProviderId, (apiKey, _) => new XaiClient(apiKey), errorOutput => Credentials.Resolve(ProviderId, errorOutput))
    {
    }

    public GrokSearchProvider(string mode)
        : this(mode, (apiKey, baseUrl) => new XaiClient(apiKey, baseUrl ?? "https://api.x.ai/v1"),
               errorOutput => Credentials.Resolve("grok", errorOutput))
    {
    }

    internal GrokSearchProvider(string mode, Func<string, string?, IXaiClient> clientFactory, Func<TextWriter, string> credentialResolver)
    {
        _mode = mode;
        _clientFactory = clientFactory;
        _credentialResolver = credentialResolver;
    }

    private ProviderDescriptor BuildDescriptor()
    {
        return _mode switch
        {
            "grok-web" => new ProviderDescriptor
            {
                Id = "grok-web",
                DisplayName = "Grok / xAI (Web)",
                DefaultModel = DefaultModel,
                SupportedTools = ["web"],
                CredentialKey = "XAI_API_KEY",
                AllowsCustomBaseUrl = true,
                SupportedFlags =
                [
                    new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results to return" },
                    new FlagDeclaration { Name = "--allow-domain", Type = "string", Description = "Allowed domain (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--exclude-domain", Type = "string", Description = "Excluded domain (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--enable-image-understanding", Type = "bool", Description = "Enable image understanding", ProviderSpecific = true },
                ],
                Limitations = ["Supports xAI web search only."],
                Examples =
                [
                    new ExampleInfo { Description = "Web search with domain filter", Command = "searchub --provider grok-web \"latest AI news\" --allow-domain arstechnica.com" },
                ]
            },
            "grok-x" => new ProviderDescriptor
            {
                Id = "grok-x",
                DisplayName = "Grok / xAI (X)",
                DefaultModel = DefaultModel,
                SupportedTools = ["x"],
                CredentialKey = "XAI_API_KEY",
                AllowsCustomBaseUrl = true,
                SupportedFlags =
                [
                    new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results to return" },
                    new FlagDeclaration { Name = "--allow-handle", Type = "string", Description = "Allowed X handle (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--exclude-handle", Type = "string", Description = "Excluded X handle (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--from-date", Type = "date", Description = "X search start date (YYYY-MM-DD)", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--to-date", Type = "date", Description = "X search end date (YYYY-MM-DD)", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--enable-image-understanding", Type = "bool", Description = "Enable image understanding", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--enable-video-understanding", Type = "bool", Description = "Enable video understanding for X search", ProviderSpecific = true },
                ],
                Limitations = ["Supports X search only."],
                Examples =
                [
                    new ExampleInfo { Description = "X search with handle filter", Command = "searchub --provider grok-x \"product launch\" --allow-handle techcrunch --from-date 2026-01-01" },
                ]
            },
            _ => new ProviderDescriptor // "grok" (both)
            {
                Id = "grok",
                DisplayName = "Grok / xAI",
                DefaultModel = DefaultModel,
                SupportedTools = ["web", "x", "both"],
                CredentialKey = "XAI_API_KEY",
                AllowsCustomBaseUrl = true,
                SupportedFlags =
                [
                    new FlagDeclaration { Name = "--count", Type = "int", Description = "Number of results to return" },
                    new FlagDeclaration { Name = "--allow-domain", Type = "string", Description = "Allowed domain (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--exclude-domain", Type = "string", Description = "Excluded domain (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--allow-handle", Type = "string", Description = "Allowed X handle (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--exclude-handle", Type = "string", Description = "Excluded X handle (repeatable)", Repeatable = true, ProviderSpecific = true },
                    new FlagDeclaration { Name = "--from-date", Type = "date", Description = "X search start date (YYYY-MM-DD)", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--to-date", Type = "date", Description = "X search end date (YYYY-MM-DD)", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--enable-image-understanding", Type = "bool", Description = "Enable image understanding", ProviderSpecific = true },
                    new FlagDeclaration { Name = "--enable-video-understanding", Type = "bool", Description = "Enable video understanding for X search", ProviderSpecific = true },
                ],
                Limitations =
                [
                    "Supports xAI web search, X search, and combined search only."
                ],
                Examples =
                [
                    new ExampleInfo { Description = "Web search", Command = "searchub --provider grok \"latest AI news\"" },
                    new ExampleInfo { Description = "X search with handle filter", Command = "searchub --provider grok \"product launch\" --allow-handle techcrunch --from-date 2026-01-01" },
                    new ExampleInfo { Description = "Combined search", Command = "searchub --provider grok \"topic\"" }
                ]
            }
        };
    }

    public async Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput)
    {
        var flags = intent.Flags ?? new SearchFlags();
        var mode = intent.Provider;

        ValidateFilters(mode, flags);

        var effectiveModel = intent.Model ?? Descriptor.DefaultModel;
        var apiKey = _credentialResolver(errorOutput);
        var baseUrl = ConfigLoader.GetBaseUrl(mode, Descriptor.AllowsCustomBaseUrl);
        var client = _clientFactory(apiKey, baseUrl);

        var request = new XaiRequest
        {
            Model = effectiveModel,
            Input = intent.Query,
            Tools = BuildTools(mode, flags)
        };

        var response = await client.SearchAsync(request, errorOutput);
        var resultTool = GetToolFromMode(mode);
        return NormalizeResult(mode, resultTool, effectiveModel, response);
    }

    internal static string GetToolFromMode(string mode)
    {
        return mode switch
        {
            "grok-web" => "web",
            "grok-x" => "x",
            _ => "both"
        };
    }

    internal static List<XaiTool> BuildTools(string mode, SearchFlags flags)
    {
        var tools = new List<XaiTool>();

        bool isWeb = mode == "grok-web" || mode == "grok";
        bool isX = mode == "grok-x" || mode == "grok";

        if (isWeb)
        {
            tools.Add(new XaiTool
            {
                Type = "web_search",
                Name = "web_search",
                AllowedDomains = flags.AllowDomains,
                ExcludedDomains = flags.BlockDomains,
                EnableImageUnderstanding = flags.EnableImageUnderstanding ? true : null
            });
        }

        if (isX)
        {
            tools.Add(new XaiTool
            {
                Type = "x_search",
                Name = "x_search",
                AllowedXHandles = flags.AllowHandles,
                ExcludedXHandles = flags.ExcludeHandles,
                FromDate = flags.FromDate,
                ToDate = flags.ToDate,
                EnableImageUnderstanding = flags.EnableImageUnderstanding ? true : null,
                EnableVideoUnderstanding = flags.EnableVideoUnderstanding ? true : null
            });
        }

        return tools;
    }

    internal static SearchResult NormalizeResult(string providerId, string tool, string model, XaiResponse response)
    {
        return new SearchResult
        {
            Provider = providerId,
            Tool = tool,
            Model = model,
            Answer = ExtractAnswer(response),
            Citations = ExtractCitations(response),
            Id = string.IsNullOrEmpty(response.Id) ? null : response.Id
        };
    }

    internal static string ExtractAnswer(XaiResponse response)
    {
        foreach (var item in response.Output)
        {
            if (item.Content is null) continue;
            foreach (var block in item.Content)
            {
                if (block.Type == "output_text" && !string.IsNullOrEmpty(block.Text))
                    return block.Text;
            }
        }

        return string.Empty;
    }

    internal static List<CliCitation> ExtractCitations(XaiResponse response)
    {
        var citations = new List<CliCitation>();
        foreach (var item in response.Output)
        {
            if (item.Content is null) continue;
            foreach (var block in item.Content)
            {
                if (block.Annotations is null) continue;
                foreach (var annotation in block.Annotations)
                {
                    if (!string.IsNullOrEmpty(annotation.Url))
                    {
                        citations.Add(new CliCitation { Url = annotation.Url, Title = annotation.Title });
                    }
                }
            }
        }

        return citations;
    }

    private static void ValidateFilters(string mode, SearchFlags flags)
    {
        if (flags.AllowDomains is { Count: > 0 } && flags.BlockDomains is { Count: > 0 })
            throw new CommandException("--allow-domain and --exclude-domain cannot be used together");

        if (flags.AllowHandles is { Count: > 0 } && flags.ExcludeHandles is { Count: > 0 })
            throw new CommandException("--allow-handle and --exclude-handle cannot be used together");

        if (flags.AllowDomains is { Count: > 5 } || flags.BlockDomains is { Count: > 5 })
            throw new CommandException("web domain filters support at most 5 values");

        if (flags.AllowHandles is { Count: > 10 } || flags.ExcludeHandles is { Count: > 10 })
            throw new CommandException("X handle filters support at most 10 values");

        if (mode == "grok-web" &&
            (flags.AllowHandles is { Count: > 0 } ||
             flags.ExcludeHandles is { Count: > 0 } ||
             flags.FromDate is not null ||
             flags.ToDate is not null ||
             flags.EnableVideoUnderstanding))
        {
            throw new CommandException("X-specific filters require 'grok' or 'grok-x' provider ID");
        }

        if (mode == "grok-x" && (flags.AllowDomains is { Count: > 0 } || flags.BlockDomains is { Count: > 0 }))
        {
            throw new CommandException("web-specific filters require 'grok' or 'grok-web' provider ID");
        }
    }
}