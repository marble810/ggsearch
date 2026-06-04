using System.Text.Json.Serialization;

namespace Searchub.Providers.Tavily;

public class TavilySearchRequest
{
    [JsonPropertyName("api_key")]
    public required string ApiKey { get; set; }
    
    [JsonPropertyName("query")]
    public required string Query { get; set; }
    
    [JsonPropertyName("search_depth")]
    public string SearchDepth { get; set; } = "basic";
    
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = "general";
    
    [JsonPropertyName("max_results")]
    public int MaxResults { get; set; } = 10;
    
    [JsonPropertyName("include_domains")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? IncludeDomains { get; set; }
    
    [JsonPropertyName("exclude_domains")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? ExcludeDomains { get; set; }
    
    [JsonPropertyName("include_answer")]
    public bool IncludeAnswer { get; set; } = true;
    
    [JsonPropertyName("include_raw_content")]
    public bool IncludeRawContent { get; set; }
    
    [JsonPropertyName("include_images")]
    public bool IncludeImages { get; set; }
    
    [JsonPropertyName("days")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Days { get; set; }
}

public class TavilySearchResponse
{
    [JsonPropertyName("answer")]
    public string? Answer { get; set; }
    
    [JsonPropertyName("results")]
    public List<TavilyResult> Results { get; set; } = [];
    
    [JsonPropertyName("response_time")]
    public double ResponseTime { get; set; }
}

public class TavilyResult
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }
    
    [JsonPropertyName("url")]
    public string? Url { get; set; }
    
    [JsonPropertyName("content")]
    public string? Content { get; set; }
    
    [JsonPropertyName("score")]
    public double Score { get; set; }
    
    [JsonPropertyName("raw_content")]
    public string? RawContent { get; set; }
}
