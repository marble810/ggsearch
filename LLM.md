# searchub — Agent Reference

Multi-provider search CLI. Returns structured JSON on stdout. 8 provider IDs across 5 credential families.

## Quick Install

### Binary (one command per platform)

**Windows:**
```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.ps1) }"
```

**Linux / macOS:**
```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.sh | bash
```

### Skills (for AI agent capability)

```bash
npx skills add marble810/searchub-cli
```

Auto-discovers 6 skills: `searchub-grok`, `searchub-gemini`, `searchub-exa`, `searchub-tavily`, `searchub-bocha`, `searchub-supersearch`.

## Credential Setup

Per provider. Run to check status:

```bash
searchub auth status --provider grok
searchub auth status --provider gemini
searchub auth status --provider exa
searchub auth status --provider tavily
searchub auth status --provider bocha
```

Interactive setup:
```bash
searchub auth login --provider <id>
```

Or set environment variables: `XAI_API_KEY`, `GEMINI_API_KEY`, `EXA_API_KEY`, `TAVILY_API_KEY`, `BOCHA_API_KEY`.

Credential resolution order: env var → `.env` file (upward search) → `searchub` managed store.

## Provider Matrix

| Provider ID | Scope | Default model | Credential | Notes |
|---|---|---|---|---|
| `grok` | web + X | `grok-4.3` | `XAI_API_KEY` | Combined web + X search |
| `grok-web` | web only | `grok-4.3` | `XAI_API_KEY` | Web-only, supports domain filter |
| `grok-x` | X only | `grok-4.3` | `XAI_API_KEY` | X/Twitter-only, supports handle/date filter |
| `gemini` | web | `gemini-3-flash-preview` | `GEMINI_API_KEY` | Google Search grounding |
| `exa` | web | `exa` | `EXA_API_KEY` | Semantic, keyword, neural search |
| `tavily` | web | `tavily` | `TAVILY_API_KEY` | Agent-optimized, raw content |
| `bocha` | web | `bocha` | `BOCHA_API_KEY` | Freshness filter, summary |
| `bocha-ai` | web | `bocha-ai` | `BOCHA_API_KEY` | AI-generated answers |

## Flags Reference

| Flag | Type | Repeatable | Applies to |
|---|---|---|---|
| `--provider <id>` | string | no | **Required.** All |
| `--model <name>` | string | no | All (optional) |
| `--count <n>` | int | no | grok*, exa, tavily, bocha, bocha-ai |
| `--allow-domain <d>` | string | yes | grok, grok-web |
| `--exclude-domain <d>` | string | yes | grok, grok-web |
| `--allow-handle <h>` | string | yes | grok, grok-x |
| `--exclude-handle <h>` | string | yes | grok, grok-x |
| `--from-date <YYYY-MM-DD>` | date | no | grok, grok-x, exa, tavily |
| `--to-date <YYYY-MM-DD>` | date | no | grok, grok-x, exa, tavily |
| `--enable-image-understanding` | bool | no | grok, grok-web, grok-x |
| `--enable-video-understanding` | bool | no | grok, grok-x |
| `--search-type <type>` | string | no | exa (values: `neural`, `keyword`, `auto`) |
| `--include-domains <d>` | string | yes | exa, tavily |
| `--exclude-domains <d>` | string | yes | exa, tavily |
| `--search-depth <depth>` | string | no | tavily (values: `basic`, `advanced`) |
| `--topic <topic>` | string | no | tavily (values: `general`, `news`) |
| `--include-raw-content` | bool | no | tavily |
| `--freshness <period>` | string | no | bocha, bocha-ai (values: `noLimit`, `oneDay`, `oneWeek`, `oneMonth`, `oneYear`) |
| `--enable-summary` | bool | no | bocha, bocha-ai |

## Invocation Examples

```bash
# Grok — combined web + X
searchub --provider grok "latest AI news"

# Grok — web only with domain filter
searchub --provider grok-web "AI research" --allow-domain arstechnica.com

# Grok — X only with handle + date
searchub --provider grok-x "product launch" --allow-handle techcrunch --from-date 2026-01-01

# Gemini — grounded web search
searchub --provider gemini "latest AI news"
searchub --provider gemini --model gemini-3-flash-preview "topic"

# Exa — semantic search
searchub --provider exa "latest AI research"
searchub --provider exa --search-type neural --include-domains arxiv.org "machine learning"

# Tavily — agent search
searchub --provider tavily "latest AI news"
searchub --provider tavily --search-depth advanced --include-raw-content --topic news "AI policy"

# Bocha — web search with freshness
searchub --provider bocha --freshness oneWeek "latest tech"

# Bocha AI — AI-powered answer
searchub --provider bocha-ai --enable-summary "explain quantum computing"

# stdin input (arg or stdin, not both)
printf "my query" | searchub --provider gemini
```

## Output Contract

Stdout: exactly one JSON object. Stderr: diagnostics only.

```json
{
  "provider": "gemini",
  "tool": "web",
  "model": "gemini-3-flash-preview",
  "answer": "...",
  "citations": [{"url": "https://...", "title": "..."}],
  "id": "..."
}
```

Exit codes: `0` = success, `1` = input/config error, `2` = API error.

## Discovery

```bash
searchub help                  # root help
searchub help search           # all search flags
searchub help search --provider grok  # provider-specific flags
searchub help auth             # auth help
searchub describe              # machine-readable JSON contract (all commands, flags, rules)
```

## Uninstall

```powershell
# Windows
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }"

# Custom dir
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }" -InstallDir D:\tools\searchub
```

```bash
# Linux / macOS
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash

# Custom dir
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash -s -- --dir /path/to/install
```

Uninstall removes CLI files only. Credentials in env vars, `.env` files, or auth store are not modified.

## Skills Directory

| Skill | Path | Covers |
|---|---|---|
| searchub-grok | `skills/searchub-grok/SKILL.md` | grok, grok-web, grok-x |
| searchub-gemini | `skills/searchub-gemini/SKILL.md` | gemini |
| searchub-exa | `skills/searchub-exa/SKILL.md` | exa |
| searchub-tavily | `skills/searchub-tavily/SKILL.md` | tavily |
| searchub-bocha | `skills/searchub-bocha/SKILL.md` | bocha, bocha-ai |
| searchub-supersearch | `skills/searchub-supersearch/SKILL.md` | All (routing + combined) |
