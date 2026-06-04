---
name: searchub-bocha
description: Web search and AI-powered search via Bocha API. Returns structured JSON with citations, freshness filters, and optional AI-generated summaries. Use when the user needs Chinese-language search, time-sensitive queries, or AI-summarized answers. Triggers on "Bocha search", "AI-powered search", "Chinese web search", "中文搜索", "time-sensitive search".
---

# searchub Bocha

Uses `searchub --provider <id>` with Bocha API. Two provider IDs share `BOCHA_API_KEY`.

## Provider selection

| User intent | Provider ID |
|---|---|
| AI-generated answer needed, explanations, "what is" | `bocha-ai` |
| Web search results, link lists | `bocha` |

## Prerequisites

```bash
searchub auth status --provider bocha
```

If not configured, instruct user to run `searchub auth login --provider bocha` or set `BOCHA_API_KEY`. Never handle the API key directly.

## Usage

```bash
# Web search with freshness
searchub --provider bocha --freshness oneWeek "latest tech releases"

# AI-powered search with summary
searchub --provider bocha-ai --enable-summary "explain quantum computing"

# Basic web search
searchub --provider bocha "stock market today"
```

## Flags

| Flag | Applies to |
|---|---|
| `--count <n>` | all |
| `--model <name>` (default: `bocha` / `bocha-ai`) | all |
| `--freshness <period>` | all |
| `--enable-summary` | all |

Freshness values: `noLimit`, `oneDay`, `oneWeek`, `oneMonth`, `oneYear`.

## Output

Stdout: one JSON object. Exit: `0` ok, `1` config error, `2` API error.

```json
{ "provider": "bocha-ai", "tool": "web", "model": "bocha-ai", "answer": "...", "citations": [{"url":"https://...","title":"..."}] }
```
