namespace Searchub.Models;

/// <summary>
/// Strongly-typed flags model replacing the previous Dictionary&lt;string, object&gt;.
/// Each Provider reads the flags it cares about; unknown flags are rejected by CliLogic.ParseFlags.
/// </summary>
public sealed class SearchFlags
{
    // ── Common flags ──────────────────────────────────────────────
    public int? Count { get; init; }

    // ── Domain filtering (common) ─────────────────────────────────
    public List<string>? IncludeDomains { get; init; }
    public List<string>? ExcludeDomains { get; init; }

    // ── Date filtering ───────────────────────────────────────────
    public string? FromDate { get; init; }
    public string? ToDate { get; init; }

    // ── Grok-specific ────────────────────────────────────────────
    public List<string>? AllowDomains { get; init; }
    public List<string>? BlockDomains { get; init; }
    public List<string>? AllowHandles { get; init; }
    public List<string>? ExcludeHandles { get; init; }
    public bool EnableImageUnderstanding { get; init; }
    public bool EnableVideoUnderstanding { get; init; }

    // ── Exa-specific ─────────────────────────────────────────────
    public string? SearchType { get; init; }

    // ── Tavily-specific ──────────────────────────────────────────
    public string? SearchDepth { get; init; }
    public string? Topic { get; init; }
    public bool IncludeRawContent { get; init; }

    // ── Bocha-specific ───────────────────────────────────────────
    public string? Freshness { get; init; }
    public bool EnableSummary { get; init; }
}