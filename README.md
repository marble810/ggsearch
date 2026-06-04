# searchub

> [中文](#简介) | [English](#introduction)

---

## 简介

searchub 是一个面向 AI Agent 和 Shell 管道的搜索 CLI。当前支持 8 个显式 provider ID：

- `grok`：xAI Grok（web + X）
- `grok-web`：xAI Grok 仅 web
- `grok-x`：xAI Grok 仅 X
- `gemini`：Google Search grounding
- `exa`：Exa 语义搜索
- `tavily`：Tavily AI Agent 搜索
- `bocha`：Bocha 网页搜索
- `bocha-ai`：Bocha AI 搜索（含智能回答）

命令成功时只在 stdout 输出一个 JSON 结果对象，字段固定为 `provider`、`tool`、`model`、`answer`、`citations`，以及可选的 `id`。

## 安装

### Windows (PowerShell)

```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.ps1) }"
```

### Linux / macOS (Bash)

```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.sh | bash
```

安装完成后，按 provider 配置凭据：

```bash
# Grok / xAI
searchub auth login --provider grok

# Gemini / Google
searchub auth login --provider gemini
```

也可以直接设置环境变量：`XAI_API_KEY` 或 `GEMINI_API_KEY`。

完整安装选项、校验和和凭据说明见 [INSTALL.md](INSTALL.md)。

## Provider 概览

| Provider | 支持工具 | 默认模型 | 凭据键 | 限制 |
|---|---|---|---|---|
| `grok` | `web` `x` `both` | `grok-4.3` | `XAI_API_KEY` | 支持 Grok 域名/X 过滤和图片/视频理解参数 |
| `grok-web` | `web` | `grok-4.3` | `XAI_API_KEY` | 仅 web 搜索 |
| `grok-x` | `x` | `grok-4.3` | `XAI_API_KEY` | 仅 X 搜索 |
| `gemini` | `web` | `gemini-3-flash-preview` | `GEMINI_API_KEY` | 仅支持 Google Search grounding |
| `exa` | `web` | `exa` | `EXA_API_KEY` | 支持语义/关键词搜索，域名和日期过滤 |
| `tavily` | `web` | `tavily` | `TAVILY_API_KEY` | 支持搜索深度、话题和域过滤 |
| `bocha` | `web` | `bocha` | `BOCHA_API_KEY` | 支持时间范围和摘要汇总 |
| `bocha-ai` | `web` | `bocha-ai` | `BOCHA_API_KEY` | 支持 AI 生成回答 |

## 卸载

使用卸载脚本移除已安装的 CLI 文件（不影响 auth 管理的凭据数据）：

### Windows (PowerShell)

```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }"
```

### Linux / macOS (Bash)

```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash
```

如果使用了自定义安装目录，传入对应参数：

```powershell
# Windows
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }" -InstallDir D:\tools\searchub

# Linux / macOS
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash -s -- --dir /path/to/install
```

## 使用

搜索命令必须显式传入 `--provider`，不会隐式推断默认 provider。`--tool` 已废弃——搜索范围通过 provider ID 编码（`grok`=both，`grok-web`=web，`grok-x`=x，其余=web）。

```bash
# Grok 网页 + X 联合搜索（默认）
searchub --provider grok "最新 AI 新闻"

# Grok 仅网页搜索
searchub --provider grok-web "最新 AI 新闻" --allow-domain arstechnica.com

# Grok 仅 X（Twitter）搜索
searchub --provider grok-x "产品发布" --allow-handle techcrunch --from-date 2026-01-01

# Gemini Google Search grounding
searchub --provider gemini "最新 AI 新闻"

# Exa 语义搜索
searchub --provider exa "最新 AI 研究"

# Exa 域名过滤
searchub --provider exa --include-domains arxiv.org "机器学习"

# Tavily AI Agent 搜索
searchub --provider tavily "最新 AI 新闻"

# Tavily 高级搜索
searchub --provider tavily --search-depth advanced --include-raw-content "AI research"

# Bocha 网页搜索
searchub --provider bocha "最新 AI 新闻"

# Bocha AI 搜索
searchub --provider bocha-ai "解释量子计算"

# 通过 stdin 传入查询
printf "我的查询" | searchub --provider gemini
```

**输出** — stdout 输出一个 JSON 对象：

```json
{
  "provider": "gemini",
  "tool": "web",
  "model": "gemini-3-flash-preview",
  "answer": "...",
  "citations": [{ "url": "https://...", "title": "..." }]
}
```

stderr 仅用于诊断信息。退出码：`0` 成功 · `1` 输入/配置错误 · `2` API 错误。

### 发现机制

```bash
searchub help              # 根帮助
searchub help search       # 搜索参数与 provider/tool 兼容性
searchub help auth         # provider-aware auth 帮助
searchub describe          # 机器可读 JSON 契约
```

### 主要参数

| 参数 | 说明 | 适用 Provider |
|---|---|---|
| `--provider <id>` | **必填。** 选择 provider（grok\|grok-web\|grok-x\|gemini\|exa\|tavily\|bocha\|bocha-ai） | 所有 |
| `--model <name>` | 可选模型覆盖；未指定时使用 provider 默认模型 | 所有 |
| `--count <n>` | 返回结果数量 | grok*, exa, tavily, bocha, bocha-ai |
| `--allow-domain <d>`（可重复） | 仅允许指定域名 | grok, grok-web |
| `--exclude-domain <d>`（可重复） | 排除指定域名 | grok, grok-web |
| `--allow-handle <h>`（可重复） | 仅允许指定 X 用户 | grok, grok-x |
| `--exclude-handle <h>`（可重复） | 排除指定 X 用户 | grok, grok-x |
| `--from-date <YYYY-MM-DD>` | 起始日期 | grok, grok-x, exa, tavily |
| `--to-date <YYYY-MM-DD>` | 结束日期 | grok, grok-x, exa, tavily |
| `--enable-image-understanding` | 启用图片理解 | grok, grok-web, grok-x |
| `--enable-video-understanding` | 启用视频理解 | grok, grok-x |
| `--search-type <type>` | 搜索类型（neural\|keyword\|auto） | exa |
| `--include-domains <d>`（可重复） | 仅包含指定域名 | exa, tavily |
| `--exclude-domains <d>`（可重复） | 排除指定域名 | exa, tavily |
| `--search-depth <depth>` | 搜索深度（basic\|advanced） | tavily |
| `--topic <topic>` | 搜索话题（general\|news） | tavily |
| `--include-raw-content` | 包含原始页面内容 | tavily |
| `--freshness <period>` | 时间范围（noLimit\|oneDay\|oneWeek\|oneMonth\|oneYear） | bocha, bocha-ai |
| `--enable-summary` | 启用 AI 摘要 | bocha, bocha-ai |

### 凭据优先级

provider 凭据按以下顺序解析：

1. 选中 provider 的环境变量
2. 当前目录向上查找 `.env`
3. `searchub` managed credential store

仓库内置了 `.env.example`，可直接复制为 `.env` 后填写所需 provider 的 key。

示例：

```bash
export XAI_API_KEY="xai-..."
export GEMINI_API_KEY="gemini-..."
export EXA_API_KEY="exa-..."
export TAVILY_API_KEY="tvly-..."
export BOCHA_API_KEY="bocha-..."

searchub auth status --provider grok
searchub auth status --provider gemini
searchub auth status --provider exa
searchub auth status --provider tavily
searchub auth status --provider bocha
```

## 开发

### 前置条件

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### 构建

```bash
dotnet build src/searchub
```

### 源码运行

```bash
dotnet run --project src/searchub -- --provider grok --tool web "测试查询"
dotnet run --project src/searchub -- --provider gemini --tool web "测试查询"
```

### 测试

```bash
dotnet test tests/searchub.Tests
```

### AOT 发布

```bash
dotnet publish src/searchub -c Release
# 二进制：src/searchub/bin/Release/net10.0/publish/searchub
```

发布和打 Tag 流程见 [RELEASE.md](RELEASE.md)。

## AI Agent 集成

本项目内置 [Agent Skill](skills/searchub/SKILL.md)，可教会 AI Agent 如何根据 provider 能力调用本工具。安装到你的编程助手：

```bash
npx skills add marble810/searchub-cli
```

支持 Claude Code、Cursor、GitHub Copilot、Codex 及 [50+ 其他 Agent](https://github.com/vercel-labs/skills#supported-agents)。

## 许可证

MIT

---

## Introduction

searchub is a search CLI designed for AI agents and shell pipelines. It supports 8 explicit provider IDs:

- `grok`: xAI Grok (web + X)
- `grok-web`: xAI Grok web only
- `grok-x`: xAI Grok X only
- `gemini`: Google Search grounding
- `exa`: Exa semantic search
- `tavily`: Tavily AI agent search
- `bocha`: Bocha web search
- `bocha-ai`: Bocha AI search (with answer)

On success, stdout contains exactly one JSON result with shared fields: `provider`, `tool`, `model`, `answer`, `citations`, and optional `id`.

## Installation

### Windows (PowerShell)

```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.ps1) }"
```

### Linux / macOS (Bash)

```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.sh | bash
```

After installation, configure credentials per provider:

```bash
# Grok / xAI
searchub auth login --provider grok

# Gemini / Google
searchub auth login --provider gemini
```

You can also set `XAI_API_KEY` or `GEMINI_API_KEY` directly.

See [INSTALL.md](INSTALL.md) for full install options, checksums, and credential setup.

## Provider Matrix

| Provider | Supported tools | Default model | Credential key | Notes |
|---|---|---|---|---|
| `grok` | `web` `x` `both` | `grok-4.3` | `XAI_API_KEY` | Supports Grok domain/X filters and image/video understanding flags |
| `grok-web` | `web` | `grok-4.3` | `XAI_API_KEY` | Web search only |
| `grok-x` | `x` | `grok-4.3` | `XAI_API_KEY` | X search only |
| `gemini` | `web` | `gemini-3-flash-preview` | `GEMINI_API_KEY` | Google Search grounding only |
| `exa` | `web` | `exa` | `EXA_API_KEY` | Supports semantic/keyword search, domain and date filters |
| `tavily` | `web` | `tavily` | `TAVILY_API_KEY` | Supports search depth, topic, and domain filters |
| `bocha` | `web` | `bocha` | `BOCHA_API_KEY` | Supports freshness filter and summary |
| `bocha-ai` | `web` | `bocha-ai` | `BOCHA_API_KEY` | Supports AI-generated answer |

## Uninstall

Use the supported uninstall scripts to remove installer-managed CLI files. Auth-managed credentials are not deleted.

### Windows (PowerShell)

```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }"
```

### Linux / macOS (Bash)

```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash
```

If you used a custom install directory, pass it explicitly:

```powershell
# Windows
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.ps1) }" -InstallDir D:\tools\searchub

# Linux / macOS
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/uninstall.sh | bash -s -- --dir /path/to/install
```

## Usage

Search requires `--provider`. `--tool` is deprecated - the scope is encoded in the provider ID (`grok`=both, `grok-web`=web, `grok-x`=x, all others=web).

```bash
# Grok combined web + X search (default)
searchub --provider grok "latest AI news"

# Grok web only
searchub --provider grok-web "latest AI news" --allow-domain arstechnica.com

# Grok X only
searchub --provider grok-x "product launch" --allow-handle techcrunch --from-date 2026-01-01

# Gemini grounded web search
searchub --provider gemini "latest AI news"

# Exa semantic search
searchub --provider exa "latest AI research"

# Exa domain-filtered search
searchub --provider exa --include-domains arxiv.org "machine learning"

# Tavily AI agent search
searchub --provider tavily "latest AI news"

# Tavily advanced search
searchub --provider tavily --search-depth advanced --include-raw-content "AI research"

# Bocha web search
searchub --provider bocha "latest AI news"

# Bocha AI search
searchub --provider bocha-ai "explain quantum computing"

# Query via stdin
printf "my query" | searchub --provider gemini
```

**Output** — one JSON object on stdout:

```json
{
  "provider": "gemini",
  "tool": "web",
  "model": "gemini-3-flash-preview",
  "answer": "...",
  "citations": [{ "url": "https://...", "title": "..." }]
}
```

Stderr is reserved for diagnostics. Exit codes: `0` success, `1` input/config error, `2` API error.

### Discovery

```bash
searchub help              # root help
searchub help search       # flags and provider/tool compatibility
searchub help auth         # provider-aware auth help
searchub describe          # machine-readable JSON contract
```

### Key Flags

| Flag | Description | Applies to |
|---|---|---|
| `--provider <id>` | **Required.** Provider ID (grok\|grok-web\|grok-x\|gemini\|exa\|tavily\|bocha\|bocha-ai) | All |
| `--model <name>` | Optional model override; provider default otherwise | All |
| `--count <n>` | Number of results | grok*, exa, tavily, bocha, bocha-ai |
| `--allow-domain <d>` (repeatable) | Allowed domains | grok, grok-web |
| `--exclude-domain <d>` (repeatable) | Excluded domains | grok, grok-web |
| `--allow-handle <h>` (repeatable) | Allowed X handles | grok, grok-x |
| `--exclude-handle <h>` (repeatable) | Excluded X handles | grok, grok-x |
| `--from-date <YYYY-MM-DD>` | Start date | grok, grok-x, exa, tavily |
| `--to-date <YYYY-MM-DD>` | End date | grok, grok-x, exa, tavily |
| `--enable-image-understanding` | Enable image understanding | grok, grok-web, grok-x |
| `--enable-video-understanding` | Enable video understanding | grok, grok-x |
| `--search-type <type>` | Search type (neural\|keyword\|auto) | exa |
| `--include-domains <d>` (repeatable) | Include only these domains | exa, tavily |
| `--exclude-domains <d>` (repeatable) | Exclude these domains | exa, tavily |
| `--search-depth <depth>` | Search depth (basic\|advanced) | tavily |
| `--topic <topic>` | Search topic (general\|news) | tavily |
| `--include-raw-content` | Include raw page content | tavily |
| `--freshness <period>` | Freshness filter (noLimit\|oneDay\|oneWeek\|oneMonth\|oneYear) | bocha, bocha-ai |
| `--enable-summary` | Enable AI summary | bocha, bocha-ai |

### Credential Resolution

Credentials are resolved per provider in this order:

1. Selected provider environment variable
2. Upward-discovered `.env`
3. `searchub` managed credential store

The repository includes `.env.example`, which you can copy to `.env` and fill in for the providers you use.

Example:

```bash
export XAI_API_KEY="xai-..."
export GEMINI_API_KEY="gemini-..."
export EXA_API_KEY="exa-..."
export TAVILY_API_KEY="tvly-..."
export BOCHA_API_KEY="bocha-..."

searchub auth status --provider grok
searchub auth status --provider gemini
searchub auth status --provider exa
searchub auth status --provider tavily
searchub auth status --provider bocha
```

## Development

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Build

```bash
dotnet build src/searchub
```

### Run from source

```bash
dotnet run --project src/searchub -- --provider grok "test query"
dotnet run --project src/searchub -- --provider gemini "test query"
dotnet run --project src/searchub -- --provider exa "test query"
dotnet run --project src/searchub -- --provider tavily "test query"
dotnet run --project src/searchub -- --provider bocha "test query"
```

### Tests

```bash
dotnet test tests/searchub.Tests
```

### AOT publish

```bash
dotnet publish src/searchub -c Release
# Binary: src/searchub/bin/Release/net10.0/publish/searchub
```

See [RELEASE.md](RELEASE.md) for the release and tagging process.

## AI Agent Integration

This project ships a built-in [Agent Skill](skills/searchub/SKILL.md) that teaches AI agents how to invoke the CLI with the correct provider and capability constraints. Install it into your coding agent with:

```bash
npx skills add marble810/searchub-cli
```

Supports Claude Code, Cursor, GitHub Copilot, Codex, and [50+ other agents](https://github.com/vercel-labs/skills#supported-agents).

## License

MIT
