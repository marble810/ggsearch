# Changelog

All notable changes to searchub will be documented in this file.

## [1.0.2] - 2026-06-04

### Fixed
- **Auth alias mapping**: `searchub auth status --provider grok-web` and `--provider grok-x` no longer report "unknown provider". Auth subcommands now normalize `grok-web`/`grok-x` → `grok` and `bocha-ai` → `bocha` to their canonical credential providers. ([#B1](PLAN.md#-b1--auth-命令别名映射高优先))
- **`--version` standalone**: `searchub --version` now works without requiring `--provider`. (O2)

### Changed
- **Disabled provider error**: Running a disabled provider (e.g. `bocha-ai` with default `enabled: false`) now shows `provider 'bocha-ai' is not enabled. Set 'enabled: true' in config.json to use it.` instead of the misleading `unknown provider` error. ([#O3](PLAN.md#-o3--bocha-ai-错误信息区分低优先))

### Build
- **NativeAOT hardening**: Added `IlcTrimMetadata`, `IlcOptimizationPreference=Size`, `DebuggerSupport=false`, and other AOT-optimization properties to reduce binary size and improve startup time. ([#O1](PLAN.md#-o1--aot-加固高优先))

## [1.0.0] - 2026-05-23

### Added
- Initial release with 8 search providers: `grok`, `grok-web`, `grok-x`, `gemini`, `exa`, `tavily`, `bocha`, `bocha-ai`
- Auth management: `login`, `status`, `logout` subcommands
- Credential resolution chain: env → .env → config.json
- Discovery commands: `help`, `describe`
- Platform support: win-x64, linux-x64, osx-arm64, osx-x64

[1.0.2]: https://github.com/user/searchub-cli/compare/v1.0.1...v1.0.2
[1.0.0]: https://github.com/user/searchub-cli/releases/tag/v1.0.0
