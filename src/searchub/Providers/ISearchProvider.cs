using System.Text.Json.Serialization;
using Searchub.Models;

namespace Searchub.Providers;

public interface ISearchProvider
{
    ProviderDescriptor Descriptor { get; }

    Task<SearchResult> SearchAsync(SearchIntent intent, TextWriter errorOutput);
}

public class ProviderDescriptor
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonPropertyName("display_name")]
    public required string DisplayName { get; set; }

    [JsonPropertyName("default_model")]
    public required string DefaultModel { get; set; }

    [JsonPropertyName("supported_tools")]
    public required List<string> SupportedTools { get; set; }

    [JsonPropertyName("credential_key")]
    public required string CredentialKey { get; set; }

    [JsonPropertyName("limitations")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Limitations { get; set; }

    [JsonPropertyName("examples")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ExampleInfo>? Examples { get; set; }

    [JsonPropertyName("flags")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FlagDeclaration>? SupportedFlags { get; set; }

    [JsonPropertyName("allows_custom_base_url")]
    public bool AllowsCustomBaseUrl { get; set; }
}