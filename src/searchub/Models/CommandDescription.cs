using System.Text.Json.Serialization;
using Searchub.Configuration;
using Searchub.Providers;

namespace Searchub.Models;

/// <summary>
/// Machine-readable discovery document describing the full CLI surface.
/// </summary>
public class CliDiscoveryDocument
{
    [JsonPropertyName("cli_name")]
    public required string CliName { get; set; }

    [JsonPropertyName("documentation")]
    public required string Documentation { get; set; }

    [JsonPropertyName("commands")]
    public required List<CommandGroup> Commands { get; set; }

    [JsonPropertyName("discovery_commands")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<CommandGroup>? DiscoveryCommands { get; set; }

    [JsonPropertyName("credentials")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CredentialInfo? Credentials { get; set; }

    [JsonPropertyName("providers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ProviderDescriptor>? Providers { get; set; }
}

/// <summary>
/// Describes a single command group (e.g. search, auth) or discovery command.
/// </summary>
public class CommandGroup
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("description")]
    public required string Description { get; set; }

    [JsonPropertyName("usage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Usage { get; set; }

    [JsonPropertyName("flags")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FlagInfo>? Flags { get; set; }

    [JsonPropertyName("provider_specific_flags")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FlagInfo>? ProviderSpecificFlags { get; set; }

    [JsonPropertyName("subcommands")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<SubcommandInfo>? Subcommands { get; set; }

    [JsonPropertyName("query_rules")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? QueryRules { get; set; }

    [JsonPropertyName("credential_prerequisites")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? CredentialPrerequisites { get; set; }

    [JsonPropertyName("output_mode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OutputMode { get; set; }

    [JsonPropertyName("examples")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ExampleInfo>? Examples { get; set; }
}

/// <summary>
/// Describes a CLI flag.
/// </summary>
public class FlagInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("required")]
    public bool Required { get; set; }

    [JsonPropertyName("values")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Values { get; set; }

    [JsonPropertyName("repeatable")]
    public bool Repeatable { get; set; }

    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }
}

/// <summary>
/// Describes a subcommand (e.g. auth login, auth status).
/// </summary>
public class SubcommandInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("description")]
    public required string Description { get; set; }

    [JsonPropertyName("usage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Usage { get; set; }
}

/// <summary>
/// Describes an example invocation.
/// </summary>
public class ExampleInfo
{
    [JsonPropertyName("description")]
    public required string Description { get; set; }

    [JsonPropertyName("command")]
    public required string Command { get; set; }
}

/// <summary>
/// Describes credential sources and notes.
/// </summary>
public class CredentialInfo
{
    [JsonPropertyName("sources")]
    public required List<string> Sources { get; set; }

    [JsonPropertyName("note")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Note { get; set; }
}

/// <summary>
/// Central registry of command metadata shared by help and describe output.
/// </summary>
public static class CommandRegistry
{
    private const string CliName = "searchub";

    public static CliDiscoveryDocument BuildDiscoveryDocument()
    {
        var providerDescriptors = ProviderRegistry.Descriptors;
        var searchExamples = providerDescriptors.SelectMany(provider => provider.Examples ?? []).ToList();
        var credentialKeys = providerDescriptors
            .Select(provider => provider.CredentialKey)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return new CliDiscoveryDocument
        {
            CliName = CliName,
            Documentation = "Machine-readable usage data for searchub",
            Commands =
            [
                new CommandGroup
                {
                    Name = "search",
                    Description = "Execute a search query using a registered provider",
                    Usage = "searchub --provider <id> [options] <query>",
                    Flags =
                    [
                        new FlagInfo
                        {
                            Name = "--provider",
                            Required = true,
                            Values = [.. providerDescriptors.Select(provider => provider.Id)],
                            Repeatable = false,
                            Description = "Search provider id"
                        },
                        new FlagInfo
                        {
                            Name = "--model",
                            Required = false,
                            Repeatable = false,
                            Description = "Model override. Uses the selected provider default when omitted"
                        }
                    ],
                    ProviderSpecificFlags = [.. providerDescriptors
                        .SelectMany(provider => provider.SupportedFlags ?? [])
                        .Select(f => new FlagInfo
                        {
                            Name = f.Name,
                            Required = false,
                            Values = f.Values,
                            Repeatable = f.Repeatable,
                            Description = f.Description
                        })
                    ],
                    QueryRules =
                    [
                        "Provide the query as a positional argument or via stdin, not both",
                        "If both are provided, the CLI exits with a configuration error"
                    ],
                    CredentialPrerequisites = credentialKeys,
                    OutputMode = "One JSON document on stdout with fields: provider, tool, model, answer, citations, id; waiting messages and errors are written to stderr",
                    Examples = searchExamples
                },
                new CommandGroup
                {
                    Name = "auth",
                    Description = "Manage API credentials",
                    Usage = "searchub auth <command> --provider <id> [options]",
                    Subcommands =
                    [
                        new SubcommandInfo
                        {
                            Name = "login",
                            Description = "Set up API credentials (interactive or --api-key-stdin)",
                            Usage = "searchub auth login --provider <id> [--api-key-stdin]"
                        },
                        new SubcommandInfo
                        {
                            Name = "status",
                            Description = "Check credential configuration status",
                            Usage = "searchub auth status --provider <id>"
                        },
                        new SubcommandInfo
                        {
                            Name = "logout",
                            Description = "Remove stored credentials",
                            Usage = "searchub auth logout --provider <id>"
                        }
                    ],
                    OutputMode = "Human-readable messages on stderr",
                    Examples =
                    [
                        new ExampleInfo { Description = "Interactive Grok login", Command = "searchub auth login --provider grok" },
                        new ExampleInfo { Description = "Non-interactive Gemini login from stdin", Command = "echo \"my-api-key\" | searchub auth login --provider gemini --api-key-stdin" },
                        new ExampleInfo { Description = "Check Grok credential status", Command = "searchub auth status --provider grok" },
                        new ExampleInfo { Description = "Clear Gemini stored credentials", Command = "searchub auth logout --provider gemini" }
                    ]
                }
            ],
            DiscoveryCommands =
            [
                new CommandGroup
                {
                    Name = "help",
                    Description = "Show human-readable help",
                    Usage = "searchub help [command]",
                    Examples =
                    [
                        new ExampleInfo { Description = "Root help", Command = "searchub help" },
                        new ExampleInfo { Description = "Search command help", Command = "searchub help search" },
                        new ExampleInfo { Description = "Auth command help", Command = "searchub help auth" }
                    ]
                },
                new CommandGroup
                {
                    Name = "describe",
                    Description = "Show machine-readable usage data (JSON)",
                    Usage = "searchub describe",
                    Examples =
                    [
                        new ExampleInfo { Description = "Show discovery document", Command = "searchub describe" }
                    ]
                }
            ],
            Credentials = new CredentialInfo
            {
                Sources =
                [
                    "Selected provider environment variable",
                    "Selected provider key in a .env file (searched up from current directory)",
                    "api_key in local config.json (searched up from current directory)",
                    $"api_key in global config ({ConfigLoader.GetConfigPath()})"
                ],
                Note = "Credentials are required for search but not for discovery commands (help, describe)"
            },
            Providers = [.. providerDescriptors]
        };
    }

    /// <summary>
    /// Root help text shown for 'searchub help' or 'searchub help search'.
    /// </summary>
    public static string GetRootHelp()
    {
                var providerIds = string.Join(", ", ProviderRegistry.Descriptors.Select(provider => provider.Id));
                var providerLines = string.Join(Environment.NewLine,
                        ProviderRegistry.Descriptors.Select(provider =>
                                $"  {provider.Id,-10} {provider.DisplayName}; tools: {string.Join(", ", provider.SupportedTools)}; default model: {provider.DefaultModel}"));
                var authProviderLines = string.Join(Environment.NewLine,
                        CredentialProviderRegistry.Descriptors.Select(provider =>
                                $"  {provider.ProviderId,-10} {provider.CredentialKey}"));

        return $$"""
searchub - Search the web and X (Twitter) using registered providers

USAGE
    searchub --provider <id> [options] <query>
    searchub auth <command> --provider <id> [options]
  searchub help [command]
  searchub describe

SEARCH
    --provider <id>              Required. Select a provider ({{providerIds}}).
    --model <name>               Optional. Uses the selected provider default.
  <query>                      Search query (positional arg or stdin, not both)

  Provider-specific flags are also accepted. Run:
    searchub help search --provider <id>
  to see flags for a specific provider.

PROVIDERS
{{providerLines}}

AUTH
    auth login --provider <id>   Set up API credentials (interactive or --api-key-stdin)
    auth status --provider <id>  Check credential configuration
    auth logout --provider <id>  Remove stored credentials

DISCOVERY
  help [command]               Show this help or command-specific help
  describe                     Show machine-readable usage data (JSON)

CREDENTIALS
{{authProviderLines}}
    .env lookup and managed store resolution are provider-specific

OUTPUT
  Search results: JSON on stdout
    Waiting messages, errors, and logs: stderr
""";
    }

    /// <summary>
    /// Search-specific help text.
    /// </summary>
    public static string GetSearchHelp()
    {
        var providerIds = string.Join(", ", ProviderRegistry.Descriptors.Select(provider => provider.Id));
        var providerCompatibility = string.Join(Environment.NewLine,
            ProviderRegistry.Descriptors.Select(provider =>
            $"  {provider.Id}: tools {string.Join(", ", provider.SupportedTools)}; default model: {provider.DefaultModel}; credential: {provider.CredentialKey}"));
        var exampleLines = string.Join(Environment.NewLine,
            ProviderRegistry.Descriptors
                .SelectMany(provider => provider.Examples ?? [])
                .Select(example => $"  {example.Command}"));

        return $$"""
searchub - Execute a search query

USAGE
      searchub --provider <id> [options] <query>

COMMON FLAGS
      --provider <id>              Required. Select a provider ({{providerIds}}).
      --model <name>               Optional. Uses the selected provider default.

  Provider-specific flags are also accepted. Run:
    searchub help search --provider <id>
  to see flags for a specific provider.

QUERY RULES
  Provide the query as a positional argument or via stdin, not both.
  If both are provided, the CLI exits with a configuration error.

PROVIDER/TOOL COMPATIBILITY
{{providerCompatibility}}

EXAMPLES
{{exampleLines}}

OUTPUT
  One JSON document on stdout with fields: provider, tool, model, answer, citations, id
  Waiting messages, errors, and logs: stderr
""";
    }

    /// <summary>
    /// Provider-specific search help showing flags for a specific provider.
    /// </summary>
    public static string GetProviderSearchHelp(string providerId)
    {
        var provider = ProviderRegistry.Resolve(providerId);
        var desc = provider.Descriptor;

        var flagLines = string.Join(Environment.NewLine,
            (desc.SupportedFlags ?? []).Select(f =>
            {
                var vals = f.Values is { Count: > 0 } ? $" ({string.Join("|", f.Values)})" : "";
                var repeat = f.Repeatable ? " (repeatable)" : "";
                var def = f.Default is not null ? $" [default: {f.Default}]" : "";
                return $"  {f.Name,-35} {f.Type}{vals}{repeat}{def} - {f.Description}";
            }));

        if (string.IsNullOrEmpty(flagLines))
            flagLines = "  (no provider-specific flags)";

        return $$"""
searchub - Provider: {{desc.Id}} ({{desc.DisplayName}})

PROVIDER-SPECIFIC FLAGS
{{flagLines}}

GLOBAL FLAGS
  --provider <id>              Required. Select a provider.
  --model <name>               Optional. Model override.
  <query>                      Search query (positional or stdin, not both)

CREDENTIAL
  {{desc.CredentialKey}}

DEFAULT MODEL
  {{desc.DefaultModel}}

SUPPORTED TOOLS
  {{string.Join(", ", desc.SupportedTools)}}

EXAMPLES
{{string.Join(Environment.NewLine, (desc.Examples ?? []).Select(e => $"  {e.Command}"))}}
""";
    }

    /// <summary>
    /// Auth-specific help text.
    /// </summary>
    public static string GetAuthHelp()
    {
                var providerIds = string.Join(", ", CredentialProviderRegistry.Descriptors.Select(provider => provider.ProviderId));
                var providerCredentialLines = string.Join(Environment.NewLine,
                        CredentialProviderRegistry.Descriptors.Select(provider =>
                                $"  {provider.ProviderId}: {provider.CredentialKey}"));

        return $$"""
searchub auth - Manage API credentials

COMMANDS
    auth login --provider <id> [--api-key-stdin]   Set up API credentials
    auth status --provider <id>                    Check credential configuration
    auth logout --provider <id>                    Remove stored credentials

PROVIDERS
    Supported auth providers: {{providerIds}}

CREDENTIAL SOURCES (precedence order)
{{providerCredentialLines}}
    .env file (searched up from current directory) using the selected provider key
    Local config.json (searched up from current directory)
    Global config ({ConfigLoader.GetConfigPath()})

EXAMPLES
    {{CliName}} auth login --provider grok
    echo "my-api-key" | {{CliName}} auth login --provider gemini --api-key-stdin
    {{CliName}} auth status --provider grok
    {{CliName}} auth logout --provider gemini
""";
    }
}
