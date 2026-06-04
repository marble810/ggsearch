---
name: searchub-exa
description: Semantic and keyword web search via Exa API. Returns structured JSON with citations. Use when the user needs academic/neural search, domain-filtered search, or content-based semantic matching (not just keyword). Triggers on "semantic search", "find research papers", "academic search", "search arXiv", "neural search", "exa search".
---

# searchub Exa

Uses `searchub --provider exa` with Exa API.

## Prerequisites

```bash
searchub auth status --provider exa
```

If not configured, instruct user to run `searchub auth login --provider exa` or set `EXA_API_KEY`. Never handle the API key directly.

## Usage

```bash
# Semantic search
searchub --provider exa "latest AI research"

# Neural search with domain filter
searchub --provider exa --search-type neural --include-domains arxiv.org "transformer architectures"

# Keyword search, date-bounded
searchub --provider exa --search-type keyword --from-date 2026-01-01 "climate report"
```

## Flags

| Flag | Notes |
|---|---|
| `--count <n>` | Result count |
| `--model <name>` | Optional. Default: `exa` |
| `--search-type <type>` | `neural` (semantic), `keyword`, or `auto` |
| `--include-domains <d>` (repeatable) | Limit to these domains |
| `--exclude-domains <d>` (repeatable) | Exclude these domains |
| `--from-date <YYYY-MM-DD>` | Start date |
| `--to-date <YYYY-MM-DD>` | End date |

## Output

Stdout: one JSON object. Exit: `0` ok, `1` config error, `2` API error.

```json
{ "provider": "exa", "tool": "web", "model": "exa", "answer": "...", "citations": [{"url":"https://...","title":"..."}] }
```
