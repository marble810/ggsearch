# searchub

> Multi-provider search CLI for AI agents and shell pipelines.

**🤖 If you are an AI Agent, read [LLM.md](LLM.md) first. It contains mandatory skill installation instructions you must follow before using this tool.**

---

> [中文](#简介) | [English](#introduction)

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
searchub auth login --provider grok
searchub auth login --provider gemini
```

也可以直接设置环境变量：`XAI_API_KEY` 或 `GEMINI_API_KEY`。

完整安装选项、校验和和凭据说明见 [INSTALL.md](INSTALL.md)。

### AI Agent 安装

给你的 AI 编程助手安装 searchub skill：

```bash
npx skills add marble810/searchub-cli
```

更多信息见 [LLM.md](LLM.md)。

## Provider 概览

| Provider | 默认模型 | 凭据键 | 说明 |
|---|---|---|---|
| `grok` | `grok-4.3` | `XAI_API_KEY` | Web + X 联合搜索 |
| `grok-web` | `grok-4.3` | `XAI_API_KEY` | 仅 web |
| `grok-x` | `grok-4.3` | `XAI_API_KEY` | 仅 X (Twitter) |
| `gemini` | `gemini-3-flash-preview` | `GEMINI_API_KEY` | Google Search grounding |
| `exa` | `exa` | `EXA_API_KEY` | 语义/关键词搜索 |
| `tavily` | `tavily` | `TAVILY_API_KEY` | AI Agent 优化搜索 |
| `bocha` | `bocha` | `BOCHA_API_KEY` | 网页搜索，时效过滤 |
| `bocha-ai` | `bocha-ai` | `BOCHA_API_KEY` | AI 生成回答 |

## 使用

搜索命令必须显式传入 `--provider`。`--tool` 已废弃——搜索范围通过 provider ID 编码（`grok`=both，`grok-web`=web，`grok-x`=x，其余=web）。

```bash
searchub --provider grok "最新 AI 新闻"
searchub --provider grok-x "产品发布" --allow-handle techcrunch --from-date 2026-01-01
searchub --provider gemini "最新 AI 新闻"
searchub --provider exa --include-domains arxiv.org "机器学习"
searchub --provider tavily --search-depth advanced --include-raw-content "AI research"
searchub --provider bocha-ai "解释量子计算"
```

输出为 stdout 上的一个 JSON 对象。详见 `searchub help` 和 [LLM.md](LLM.md) 中的完整参数表。

## 开发

### 前置条件

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### 构建

```bash
dotnet build src/searchub
```

### 源码运行

```bash
dotnet run --project src/searchub -- --provider grok "测试查询"
```

### 测试

```bash
dotnet test tests/searchub.Tests
```

### AOT 发布

```bash
dotnet publish src/searchub -c Release
```

发布和打 Tag 流程见 [RELEASE.md](RELEASE.md)。

## AI Agent 集成

本项目包含 6 个 Agent Skills（详见 [skills/](skills/) 目录）。安装方法见 [LLM.md](LLM.md)。

## 许可证

MIT

---

## Introduction

searchub is a search CLI designed for AI agents and shell pipelines. It supports 8 explicit provider IDs across 5 credential families: xAI Grok, Gemini, Exa, Tavily, and Bocha.

On success, stdout contains exactly one JSON result: `provider`, `tool`, `model`, `answer`, `citations`.

## Installation

### Windows (PowerShell)

```powershell
iex "& { $(iwr -useb https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.ps1) }"
```

### Linux / macOS (Bash)

```bash
curl -fsSL https://raw.githubusercontent.com/marble810/searchub-cli/main/scripts/install.sh | bash
```

Configure credentials:

```bash
searchub auth login --provider grok
searchub auth login --provider gemini
```

See [INSTALL.md](INSTALL.md) for full install options, checksums, and credential setup.

### AI Agent Setup

Install searchub skills into your coding agent:

```bash
npx skills add marble810/searchub-cli
```

See [LLM.md](LLM.md) for the full agent-readable reference.

## Provider Matrix

| Provider | Default model | Credential key | Notes |
|---|---|---|---|
| `grok` | `grok-4.3` | `XAI_API_KEY` | Web + X combined |
| `grok-web` | `grok-4.3` | `XAI_API_KEY` | Web only |
| `grok-x` | `grok-4.3` | `XAI_API_KEY` | X (Twitter) only |
| `gemini` | `gemini-3-flash-preview` | `GEMINI_API_KEY` | Google Search grounding |
| `exa` | `exa` | `EXA_API_KEY` | Semantic/keyword search |
| `tavily` | `tavily` | `TAVILY_API_KEY` | AI agent-optimized |
| `bocha` | `bocha` | `BOCHA_API_KEY` | Web search, freshness |
| `bocha-ai` | `bocha-ai` | `BOCHA_API_KEY` | AI-generated answers |

## Usage

Search requires `--provider`. `--tool` is deprecated.

```bash
searchub --provider grok "latest AI news"
searchub --provider grok-x "product launch" --allow-handle techcrunch --from-date 2026-01-01
searchub --provider gemini "latest AI news"
searchub --provider exa --include-domains arxiv.org "machine learning"
searchub --provider tavily --search-depth advanced --include-raw-content "AI research"
searchub --provider bocha-ai "explain quantum computing"
```

Output is one JSON object on stdout. See `searchub help` and [LLM.md](LLM.md) for the full flag reference.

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
```

### Tests

```bash
dotnet test tests/searchub.Tests
```

### AOT publish

```bash
dotnet publish src/searchub -c Release
```

See [RELEASE.md](RELEASE.md) for the release and tagging process.

## AI Agent Integration

This project includes 6 Agent Skills in [skills/](skills/). See [LLM.md](LLM.md) for the installation and usage reference.

## License

MIT
