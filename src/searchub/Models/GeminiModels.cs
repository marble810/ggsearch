using System.Text.Json.Serialization;

namespace Searchub.Models;

public class GeminiGenerateContentRequest
{
    [JsonPropertyName("contents")]
    public required List<GeminiContent> Contents { get; set; }

    [JsonPropertyName("tools")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<GeminiTool>? Tools { get; set; }
}

public class GeminiContent
{
    [JsonPropertyName("parts")]
    public required List<GeminiPart> Parts { get; set; }

    [JsonPropertyName("role")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Role { get; set; }
}

public class GeminiPart
{
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }
}

public class GeminiTool
{
    [JsonPropertyName("google_search")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GeminiGoogleSearchTool? GoogleSearch { get; set; }
}

public class GeminiGoogleSearchTool
{
}

public class GeminiGenerateContentResponse
{
    [JsonPropertyName("candidates")]
    public List<GeminiCandidate> Candidates { get; set; } = [];
}

public class GeminiCandidate
{
    [JsonPropertyName("content")]
    public GeminiContent? Content { get; set; }

    [JsonPropertyName("groundingMetadata")]
    public GeminiGroundingMetadata? GroundingMetadata { get; set; }
}

public class GeminiGroundingMetadata
{
    [JsonPropertyName("groundingChunks")]
    public List<GeminiGroundingChunk>? GroundingChunks { get; set; }
}

public class GeminiGroundingChunk
{
    [JsonPropertyName("web")]
    public GeminiGroundingWeb? Web { get; set; }
}

public class GeminiGroundingWeb
{
    [JsonPropertyName("uri")]
    public string? Uri { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }
}