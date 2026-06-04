---
name: searchub-supersearch
description: Multi-provider search across xAI Grok, Gemini, Exa, Tavily, and Bocha. Use when the user wants to search multiple sources, compare results across providers, or needs comprehensive coverage that no single provider can satisfy. Triggers on "supersearch", "search multiple sources", "compare search results", "search all providers", "cross-source search", "comprehensive search".
---

# searchub SuperSearch

Multi-source search tool. Select providers based on query intent, invoke each via `searchub --provider <id>`, then use the results as needed. Do NOT constrain how the agent uses the output — results are raw data.

## Provider Routing

| Provider | Best for | Credential |
|---|---|---|
| `grok` / `grok-web` / `grok-x` | X/Twitter, social media, web+X combined | `XAI_API_KEY` |
| `gemini` | Grounded web search, current news, fact-checking | `GEMINI_API_KEY` |
| `exa` | Semantic/neural search, academic papers, domain-filtered | `EXA_API_KEY` |
| `tavily` | Deep research, raw content, agent-optimized search | `TAVILY_API_KEY` |
| `bocha` / `bocha-ai` | Chinese search, freshness-sensitive, AI-summarized | `BOCHA_API_KEY` |

**Routing guideline:** If the query's scope is clearly within one provider's strength → use that provider skill. If the query spans multiple domains, or the user explicitly wants multi-source → use this supersearch.

## Prerequisites

Check which providers have credentials:

```bash
searchub auth status --provider grok
searchub auth status --provider gemini
searchub auth status --provider exa
searchub auth status --provider tavily
searchub auth status --provider bocha
```

Only invoke providers with configured credentials. If a needed provider lacks credentials, instruct the user to run `searchub auth login --provider <id>`.

## Invocation Reference

### Grok (web + X)

```bash
searchub --provider grok "query"
searchub --provider grok-web "query" --allow-domain example.com
searchub --provider grok-x "query" --allow-handle username --from-date YYYY-MM-DD
```

Flags: `--count`, `--model`, `--allow-domain`, `--exclude-domain`, `--allow-handle`, `--exclude-handle`, `--from-date`, `--to-date`, `--enable-image-understanding`, `--enable-video-understanding`

### Gemini

```bash
searchub --provider gemini "query"
```

Flags: `--model` only. Default: `gemini-3-flash-preview`.

### Exa

```bash
searchub --provider exa "query"
searchub --provider exa --search-type neural --include-domains arxiv.org "query"
```

Flags: `--count`, `--model`, `--search-type` (neural|keyword|auto), `--include-domains`, `--exclude-domains`, `--from-date`, `--to-date`

### Tavily

```bash
searchub --provider tavily "query"
searchub --provider tavily --search-depth advanced --include-raw-content "query"
```

Flags: `--count`, `--model`, `--search-depth` (basic|advanced), `--topic` (general|news), `--include-domains`, `--exclude-domains`, `--include-raw-content`, `--from-date`, `--to-date`

### Bocha

```bash
searchub --provider bocha "query"
searchub --provider bocha-ai --enable-summary "explain something"
```

Flags: `--count`, `--model`, `--freshness` (noLimit|oneDay|oneWeek|oneMonth|oneYear), `--enable-summary`

## Output Contract

Every provider returns one JSON object to stdout:

```json
{ "provider": "...", "tool": "web", "model": "...", "answer": "...", "citations": [{"url":"...","title":"..."}] }
```

Exit codes: `0` success, `1` config/input error, `2` API error. Stderr is diagnostics only.

Run `searchub describe` for the full machine-readable contract.
