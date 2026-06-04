---
name: searchub-tavily
description: AI-agent-optimized web search via Tavily API. Returns structured JSON with citations and optional raw content. Use when the user needs deep/comprehensive search, raw page content extraction, or topic-focused agent-grade search. Triggers on "deep search", "comprehensive research", "raw content search", "agent search", "tavily search".
---

# searchub Tavily

Uses `searchub --provider tavily` with Tavily API.

## Prerequisites

```bash
searchub auth status --provider tavily
```

If not configured, instruct user to run `searchub auth login --provider tavily` or set `TAVILY_API_KEY`. Never handle the API key directly.

## Usage

```bash
# Basic search
searchub --provider tavily "latest AI news"

# Advanced search with raw content
searchub --provider tavily --search-depth advanced --topic news --include-raw-content "AI policy changes"

# Domain-filtered
searchub --provider tavily --include-domains nytimes.com "election results"
```

## Flags

| Flag | Notes |
|---|---|
| `--count <n>` | Result count |
| `--model <name>` | Optional. Default: `tavily` |
| `--search-depth <depth>` | `basic` or `advanced` |
| `--topic <topic>` | `general` or `news` |
| `--include-domains <d>` (repeatable) | Limit to these domains |
| `--exclude-domains <d>` (repeatable) | Exclude these domains |
| `--include-raw-content` | Include full page content |
| `--from-date <YYYY-MM-DD>` | Start date |
| `--to-date <YYYY-MM-DD>` | End date |

## Output

Stdout: one JSON object. Exit: `0` ok, `1` config error, `2` API error.

```json
{ "provider": "tavily", "tool": "web", "model": "tavily", "answer": "...", "citations": [{"url":"https://...","title":"..."}] }
```
