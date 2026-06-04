---
name: searchub-grok
description: Search the web and X (Twitter) via xAI Grok. Returns structured JSON with citations. Use when the user needs real-time X/Twitter posts, social media commentary, combined web+X search, or any search where X content matters. Triggers on "search X", "find tweets", "what's trending on Twitter", "social media search", "grok search".
---

# searchub Grok

Uses `searchub --provider <id>` with xAI API. Three provider IDs share `XAI_API_KEY`.

## Provider selection

| User intent | Provider ID |
|---|---|
| X/Twitter tweets, handles, trends, social-only | `grok-x` |
| Web pages only, domain-filtered | `grok-web` |
| Combined web + X, or ambiguous | `grok` |

## Prerequisites

```bash
searchub auth status --provider grok
```

If not configured, instruct user to run `searchub auth login --provider grok`. Never handle the API key directly.

## Quick start

```bash
# Combined web + X
searchub --provider grok "latest AI news"

# X only with handle filter
searchub --provider grok-x "product launch" --allow-handle techcrunch --from-date 2026-01-01

# Web only with domain filter
searchub --provider grok-web "AI research" --allow-domain arstechnica.com
```

## Flags

| Flag | Applies to |
|---|---|
| `--count <n>` | all |
| `--model <name>` (default: `grok-4.3`) | all |
| `--allow-domain <d>` (repeatable) | grok, grok-web |
| `--exclude-domain <d>` (repeatable) | grok, grok-web |
| `--allow-handle <h>` (repeatable) | grok, grok-x |
| `--exclude-handle <h>` (repeatable) | grok, grok-x |
| `--from-date <YYYY-MM-DD>` | grok, grok-x |
| `--to-date <YYYY-MM-DD>` | grok, grok-x |
| `--enable-image-understanding` | all |
| `--enable-video-understanding` | grok, grok-x |

## Output

Stdout: one JSON object. Stderr: diagnostics. Exit: `0` ok, `1` config error, `2` API error.

```json
{ "provider": "grok", "tool": "both", "model": "grok-4.3", "answer": "...", "citations": [{"url":"https://...","title":"..."}] }
```
