---
name: searchub-live-search
description: Use the `searchub` CLI whenever the user needs live external search results, current news, grounded web answers, recent X/Twitter posts, or cited links. Choose from 8 provider IDs covering xAI Grok, Gemini, Exa, Tavily, and Bocha. This skill should trigger on requests like "search the web", "look up the latest", "find recent posts on X", "what's the current status of", "get sources for", or any task that requires fresh external information with citations.
---

# searchub Live Search

A CLI tool that queries explicit providers and returns structured JSON on stdout.

## Prerequisites

The binary must be installed. Credentials are provider-specific:

| Provider ID | Credential Key | Flags |
|---|---|---|
| `grok` | `XAI_API_KEY` | `--count`, `--allow-domain`, `--exclude-domain`, `--allow-handle`, `--exclude-handle`, `--from-date`, `--to-date`, `--enable-image-understanding`, `--enable-video-understanding` |
| `grok-web` | `XAI_API_KEY` | `--count`, `--allow-domain`, `--exclude-domain`, `--enable-image-understanding` |
| `grok-x` | `XAI_API_KEY` | `--count`, `--allow-handle`, `--exclude-handle`, `--from-date`, `--to-date`, `--enable-image-understanding`, `--enable-video-understanding` |
| `gemini` | `GEMINI_API_KEY` | (none) |
| `exa` | `EXA_API_KEY` | `--count`, `--search-type` (neural\|keyword\|auto), `--include-domains`, `--exclude-domains`, `--from-date`, `--to-date` |
| `tavily` | `TAVILY_API_KEY` | `--count`, `--search-depth` (basic\|advanced), `--topic` (general\|news), `--include-domains`, `--exclude-domains`, `--include-raw-content`, `--from-date`, `--to-date` |
| `bocha` | `BOCHA_API_KEY` | `--count`, `--freshness` (noLimit\|oneDay\|oneWeek\|oneMonth\|oneYear), `--enable-summary` |
| `bocha-ai` | `BOCHA_API_KEY` | `--count`, `--freshness` (noLimit\|oneDay\|oneWeek\|oneMonth\|oneYear), `--enable-summary` |

To check:

```bash
searchub auth status --provider grok
searchub auth status --provider gemini
searchub auth status --provider exa
searchub auth status --provider tavily
searchub auth status --provider bocha
searchub auth status --provider bocha-ai
```

**If credentials are not configured**: Do NOT ask the user for their API key or attempt to configure it yourself. Instead, pause using the `AskUserQuestion` tool (or equivalent) and instruct the user to set up credentials manually:

> "Please configure the required provider credential first by running one of the following, then let me know when it's done:"
>
> ```bash
> # Interactive (recommended)
> searchub auth login --provider grok
> searchub auth login --provider gemini
> searchub auth login --provider exa
> searchub auth login --provider tavily
> searchub auth login --provider bocha
>
> # Or set environment variables
> export XAI_API_KEY="xai-..."         # Linux/macOS Grok
> export GEMINI_API_KEY="gemini-..."   # Linux/macOS Gemini
> export EXA_API_KEY="exa-..."         # Exa
> export TAVILY_API_KEY="tvly-..."     # Tavily
> export BOCHA_API_KEY="bocha-..."     # Bocha
> ```

Never read, print, forward, or store the user's API key.

## Discovery

Before composing commands, read the machine-readable contract:

```bash
searchub describe              # JSON: all commands, flags, rules, examples
searchub help search           # human-readable search flags
searchub help search --provider <id>  # provider-specific flags
searchub help auth             # provider-aware auth help
```

## Flag Declaration Model

Each provider declares its supported flags via a `SupportedFlags` list of `FlagDeclaration` objects. Each flag has:

- `name`: the CLI flag name (e.g. `--count`)
- `type`: value type (`int`, `string`, `date`, `bool`)
- `description`: help text
- `repeatable`: if true, flag can be specified multiple times
- `values`: allowed values (if constrained)
- `default`: default value (if any)
- `provider_specific`: true if the flag is unique to that provider

Flags are parsed by `CliLogic.ParseFlags` which validates types, allowed values, and required values.

## Basic Usage

```bash
# Grok - combined web + X search (default)
searchub --provider grok "latest AI news"

# Grok - web only
searchub --provider grok-web "latest AI news" --allow-domain arstechnica.com

# Grok - X only with handle filter
searchub --provider grok-x "product launch" --allow-handle techcrunch --from-date 2026-01-01

# Gemini - grounded web search
searchub --provider gemini "latest AI news"

# Exa - semantic web search
searchub --provider exa "latest AI research"

# Exa - domain-filtered search
searchub --provider exa --include-domains arxiv.org "machine learning"

# Tavily - AI agent web search
searchub --provider tavily "latest AI news"

# Tavily - advanced search with raw content
searchub --provider tavily --search-depth advanced --include-raw-content "AI research"

# Bocha - web search
searchub --provider bocha "latest AI news"

# Bocha - search with freshness filter and summary
searchub --provider bocha --enable-summary --freshness oneWeek "topic"

# Bocha AI - AI-powered search with answer
searchub --provider bocha-ai "explain quantum computing"

# stdin input (use one source only - arg OR stdin, never both)
printf "my query" | searchub --provider gemini

# explicit model override
searchub --provider gemini --model gemini-3-flash-preview "topic"
```

Provider notes:

- `--tool` is no longer used. The tool (web, x, both) is encoded in the provider ID:
  - `grok` = both web + x
  - `grok-web` = web only
  - `grok-x` = x only
  - All others = web only
- Use `grok` when you need X search or combined search.
- Use `grok-x` when you need X-specific flags (`--allow-handle`, `--from-date`, `--to-date`, `--enable-video-understanding`).
- Use `grok-web`, `gemini`, `exa`, `tavily`, `bocha`, `bocha-ai` for web-only search.
- Run `searchub help search --provider <id>` to see a provider's specific flags.

## Key Flags Summary

| Flag | Applies to |
|---|---|
| `--provider <id>` | **Required.** All providers |
| `--model <name>` | Optional override; provider default otherwise |
| `--count <n>` | grok*, exa, tavily, bocha, bocha-ai |
| `--allow-domain <d>` (repeatable) | grok, grok-web |
| `--exclude-domain <d>` (repeatable) | grok, grok-web |
| `--allow-handle <h>` (repeatable) | grok, grok-x |
| `--exclude-handle <h>` (repeatable) | grok, grok-x |
| `--from-date <YYYY-MM-DD>` | grok, grok-x, exa, tavily |
| `--to-date <YYYY-MM-DD>` | grok, grok-x, exa, tavily |
| `--enable-image-understanding` | grok, grok-web, grok-x |
| `--enable-video-understanding` | grok, grok-x |
| `--search-type <type>` | exa (neural\|keyword\|auto) |
| `--include-domains <d>` (repeatable) | exa, tavily |
| `--exclude-domains <d>` (repeatable) | exa, tavily |
| `--search-depth <depth>` | tavily (basic\|advanced) |
| `--topic <topic>` | tavily (general\|news) |
| `--include-raw-content` | tavily |
| `--freshness <period>` | bocha, bocha-ai (noLimit\|oneDay\|oneWeek\|oneMonth\|oneYear) |
| `--enable-summary` | bocha, bocha-ai |

## Output Contract

Stdout: one JSON object. Stderr: diagnostics only.

```json
{
  "provider": "grok",
  "tool": "web",
  "model": "grok-4.3",
  "answer": "...",
  "citations": [{ "url": "https://...", "title": "..." }],
  "id": "..."
}
```

Exit codes: `0` = success, `1` = input/config error, `2` = API error.

## Credentials

Resolved per provider in order: selected provider env var -> upward `.env` -> stored credential from `auth login --provider <id>`. The agent must never handle the key value directly - always defer to the user to configure credentials.

## Guidelines

- Always specify `--provider` explicitly.
- Do NOT use `--tool` - the tool is encoded in the provider ID.
- Prefer `grok` for X search or combined search.
- Prefer `gemini` for grounded web-only lookup via Google Search.
- Prefer `exa` for semantic/neural web search with domain filtering.
- Prefer `tavily` for AI-agent-optimized search with raw content.
- Prefer `bocha` / `bocha-ai` for Bocha web search or AI-powered search.
- Parse `answer` for the natural-language result; use `citations` for source URLs.
- Prefer `--allow-domain` / `--allow-handle` to scope noisy queries.
- Use `--from-date` / `--to-date` for recency-sensitive searches.
- Use `searchub help search --provider <id>` to see all flags for a provider.
