using System.Text.Json.Serialization;

namespace Searchub.Configuration;

public class SearchubConfig
{
    [JsonPropertyName("providers")]
    public Dictionary<string, ProviderConfigEntry> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class ProviderConfigEntry
{
    [JsonPropertyName("api_key")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ApiKey { get; set; }

    [JsonPropertyName("base_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BaseUrl { get; set; }

    [JsonPropertyName("enabled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Enabled { get; set; }
}
