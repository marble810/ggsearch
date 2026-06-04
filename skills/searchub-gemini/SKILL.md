---
name: searchub-gemini
description: Search the web via Google Search grounding with Gemini. Returns structured JSON with citations. Use when the user needs grounded, factual web search results — current news, fact-checking, real-time information. Triggers on "Google search", "look up on the web", "find current information", "fact check", "what's the latest on".
---

# searchub Gemini

Uses `searchub --provider gemini` with Google AI Studio API. No provider-specific flags.

## Prerequisites

```bash
searchub auth status --provider gemini
```

If not configured, instruct user to run `searchub auth login --provider gemini` or set `GEMINI_API_KEY`. Never handle the API key directly.

## Usage

```bash
searchub --provider gemini "latest AI news"
searchub --provider gemini "what happened today in tech"
searchub --provider gemini --model gemini-3-flash-preview "quantum computing explained"
printf "query via pipe" | searchub --provider gemini
```

## Flags

| Flag | Notes |
|---|---|
| `--model <name>` | Optional. Default: `gemini-3-flash-preview` |

## Output

Stdout: one JSON object. Stderr: diagnostics. Exit: `0` ok, `1` config error, `2` API error.

```json
{ "provider": "gemini", "tool": "web", "model": "gemini-3-flash-preview", "answer": "...", "citations": [{"url":"https://...","title":"..."}] }
```
