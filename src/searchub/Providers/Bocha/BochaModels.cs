using System.Text.Json;
using System.Text.Json.Serialization;

namespace Searchub.Providers.Bocha;

public class BochaSearchRequest
{
    [JsonPropertyName("query")]
    public required string Query { get; set; }

    [JsonPropertyName("freshness")]
    public string Freshness { get; set; } = "noLimit";

    [JsonPropertyName("count")]
    public int Count { get; set; } = 10;

    [JsonPropertyName("summary")]
    public bool Summary { get; set; }
}

public class BochaAiSearchRequest : BochaSearchRequest
{
    [JsonPropertyName("answer")]
    public bool Answer { get; set; } = true;

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
}

public class BochaApiResponse
{
    [JsonPropertyName("code")]
    public JsonElement Code { get; set; }

    [JsonPropertyName("log_id")]
    public string? LogId { get; set; }

    [JsonPropertyName("msg")]
    public string? Msg { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public BochaSearchResponse? Data { get; set; }

    public bool IsSuccess => Code.ValueKind == JsonValueKind.Number && Code.GetInt32() == 200;

    public string? ErrorMessage => Message ?? Msg;
}

public class BochaSearchResponse
{
    [JsonPropertyName("_type")]
    public string? Type { get; set; }

    [JsonPropertyName("queryContext")]
    public BochaQueryContext? QueryContext { get; set; }

    [JsonPropertyName("webPages")]
    public BochaWebPages? WebPages { get; set; }

    [JsonPropertyName("answer")]
    public string? Answer { get; set; }
}

public class BochaQueryContext
{
    [JsonPropertyName("originalQuery")]
    public string? OriginalQuery { get; set; }
}

public class BochaWebPages
{
    [JsonPropertyName("totalEstimatedMatches")]
    public long TotalEstimatedMatches { get; set; }

    [JsonPropertyName("value")]
    public List<BochaWebPage> Value { get; set; } = [];
}

public class BochaWebPage
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    [JsonPropertyName("siteName")]
    public string? SiteName { get; set; }

    [JsonPropertyName("datePublished")]
    public string? DatePublished { get; set; }
}
