namespace Searchub.Models;

public class SearchResult
{
    public required string Provider { get; set; }

    public required string Tool { get; set; }

    public required string Model { get; set; }

    public required string Answer { get; set; }

    public required List<CliCitation> Citations { get; set; }

    public string? Id { get; set; }
}

public class SearchIntent
{
    public required string Provider { get; set; }

    public required string Tool { get; set; }

    public string? Model { get; set; }

    public required string Query { get; set; }

    public SearchFlags? Flags { get; set; }
}