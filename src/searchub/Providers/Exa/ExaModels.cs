using System.Text.Json.Serialization;

namespace Searchub.Providers.Exa;

public class ExaSearchRequest
{
    [JsonPropertyName("query")]
    public required string Query { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = "auto";

    [JsonPropertyName("numResults")]
    public int NumResults { get; set; } = 10;

    [JsonPropertyName("contents")]
    public ExaContents? Contents { get; set; }

    [JsonPropertyName("includeDomains")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? IncludeDomains { get; set; }

    [JsonPropertyName("excludeDomains")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? ExcludeDomains { get; set; }

    [JsonPropertyName("startCrawlDate")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StartCrawlDate { get; set; }

    [JsonPropertyName("endCrawlDate")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EndCrawlDate { get; set; }
}

public class ExaContents
{
    [JsonPropertyName("text")]
    public bool Text { get; set; } = true;
}

public class ExaSearchResponse
{
    [JsonPropertyName("results")]
    public List<ExaResult> Results { get; set; } = [];

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public class ExaResult
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("publishedDate")]
    public string? PublishedDate { get; set; }
}
