<p align="center">
  <img src="docs/assets/logo.svg" width="88" height="88" alt="AgentPulse Logo" />
</p>

<h1 align="center">AgentPulse</h1>

<p align="center">
  <b>Neutral Multi-Agent Telemetry, Subscription Quota &amp; Prompt-Cache Monitor for Windows</b><br/>
  Track <b>Claude Code</b>, <b>Codex</b>, <b>Antigravity</b>, <b>Gemini CLI</b>, <b>xAI Grok</b>, <b>Ollama</b> &amp; <b>LM Studio</b> from a single offline-first tray cockpit.
</p>

<p align="center">
  <img alt="Version" src="https://img.shields.io/badge/version-1.1.0-3FD47A?style=flat-square" />
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-64D2FF?style=flat-square" />
  <img alt="Runtime" src="https://img.shields.io/badge/.NET-8.0%20Self--Contained-512BD4?style=flat-square" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-FFFFFF?style=flat-square" />
</p>

---

## Why AgentPulse?

When orchestrating multiple frontier coding agents in parallel — running **Claude Code** in one terminal, **OpenAI Codex** in another, **Antigravity / Gemini CLI** across workspaces, **Grok** for rapid edits, and **Ollama** locally — it is hard to answer four simple questions at a glance:

1. **Which agent's 5-hour or 7-day subscription quota is about to run out, and when does it reset?**
2. **Are my prompts actually hitting provider prompt caches — or silently burning full input token cost?**
3. **Which main agents vs. spawned subagents are active right now, and in which repository?**
4. **Is a local LLM saturating GPU VRAM or System RAM while my IDE slows down?**

**AgentPulse** is a single-binary Windows tray app (WebView2 + loopback HTTP + vanilla JS frontend) that answers all four locally — with zero cloud uploads, zero Node/Electron bloat, and zero IDE vendor lock-in.

---

## Visual Tour & First-Time Guide

### 1. Full Dashboard Architecture

![AgentPulse Dashboard Overview](docs/assets/01-dashboard-overview.png)

> Need this guide inside the app anytime? Click **`?`** in the top-right bar to open the **8-language interactive Visual Guide & Activation Reference**.

### 2. Subscription Quotas (`LIVE` & `~EST`) vs. API PAYG Ledger

![Subscription and API PAYG Modes](docs/assets/02-quota-and-billing-modes.png)

- **Green Toggle clarity**: The active billing pill highlights in **Emerald Green** while letting you inspect both subscription usage windows and API PAYG estimates seamlessly.
- **Unified Pure-White 4-Frontier Quota Strip**:
  - **Claude Code**, **Codex**, **Antigravity** (with a collapsible **`▾ Gemini Separate Quota`** drawer), and **Grok** share identical 2-row 5h / Weekly track geometry.
  - **`LIVE`** badge = official percentage & reset timestamp directly reported by Claude Code `statusLine` hooks or Codex rollout JSONL `rate_limits`.
  - **`~EST`** badge = transparent local rolling estimate computed by pricing local 5h/7d session turns against editable USD caps (`Settings -> Estimated Subscription Quota Caps`) plus a predicted rolling reset timestamp (`Reset ≈HH:MM`), self-calibrating automatically when Claude Code reports live limits.
- **Zero False 100% Cache Hits**: Legacy log backfill preserves exact uncached input vs. cache-read ratios so cache efficiency reflects real savings rather than divide-by-zero artifacts.

### 3. Always-On-Top Compact Floating HUD

![Compact Floating HUD](docs/assets/03-compact-floating-hud.png)

Click **`Compact`** in the top-right header to shrink AgentPulse into a **420px always-on-top mini HUD**:
- **Pin** toggles Win32 TopMost placement above terminals or IDEs.
- **One-click language cycle** switches all labels live across **8 languages**.
- Shows stacked **RAM / VRAM** bars, **Sky Blue Prompt Cache Hit % & Net Savings**, currently active main agents with active count context (e.g. `2 (3 LIVE)`), live **Subagents / Skills / Plugins** tiles, and **Newest-First Recent Workspaces**.

### 4. Multi-Agent Orchestration, 7-Day Charts & Persistent Warehouse

![Orchestration and 7-Day Telemetry](docs/assets/04-orchestration-and-analytics.png)

- **3 Switchable 7-Day Chart Views**: Flip between `Efficiency % · Saved $`, `Tokens · Cost $`, and stacked per-agent `By Agent` attribution.
- **Subagent Hierarchy & Context Gauges**: Main sessions and nested spawned subagents are separated cleanly so subagent fan-outs never distort main agent counts.
- **30-Day Deletion Protection**: Local daily rollups persist in an incremental `warehouse.json` under `%LOCALAPPDATA%\AgentPulse` (or `./data/` in Portable mode) even after upstream CLIs prune old session logs.

---

## How Quotas & Telemetry Activate (First-Time Orchestrator Setup)

AgentPulse discovers local tools automatically — no manual config file editing required:

| Agent / Runtime | Auto-Discovery Path / Port | How to Activate Quota & Token Telemetry |
| :--- | :--- | :--- |
| **Claude Code** | `~/.claude/projects` + `~/.claude/settings.json` | Run at least one Claude Code CLI/App turn to populate local JSONL logs. For official **`LIVE`** 5h/7d quota percentages & exact reset times, click **`Link StatusLine Hook`** inside the Claude card (or in **API Balances · Hooks**) to non-destructively chain `"AgentPulse.exe" --statusline-forward`. |
| **OpenAI Codex** | `~/.codex/sessions/**/rollout-*.jsonl` | Start any Codex CLI or Codex Desktop turn. AgentPulse automatically parses `token_count` (`info.last_token_usage`) and official `rate_limits` (`primary` / `secondary`, including Pro weekly-only mode cleanly). |
| **Antigravity** | Local transcripts + workspace storage | Active agent sessions populate rolling 5h/7d token volume, cost estimates (`~EST`), predicted rolling resets, and active project paths automatically. |
| **Gemini CLI** *(Collapsible Drawer)* | `~/.gemini` + GEMINI telemetry logs | Expand **`▾ Gemini Separate Quota`** beneath Antigravity to inspect separate Gemini CLI / Gemini Code Assist 5h & Weekly usage independently from Antigravity. |
| **xAI Grok CLI** | `~/.grok`, `$GROK_HOME`, or `~/.grok-cli` | JSONL turns and `prompt_tokens_details.cached_tokens` sync automatically to populate the 4th card, estimated quota bars, and cache efficiency telemetry. |
| **Ollama / LM Studio / llama.cpp / vLLM** | `127.0.0.1:11434`, `:1234`, `:8080`, `:8000` | Launch any local inference server to stream loaded models, context lengths, and GPU VRAM + System RAM utilization. |

---

## Quick Start

### Option A — Portable Single Executable (Recommended)

1. Download **`AgentPulse-win-x64-v1.1.0.zip`** from [Releases](../../releases) and verify **`AgentPulse.exe`** against `SHA256SUMS.txt`. (Building locally via `build.ps1` outputs `dist\AgentPulse.exe` and `dist\SHA256SUMS.txt` directly.)
2. Extract `AgentPulse.exe` anywhere and double-click to launch into your Windows system tray.
3. **Optional Portable Data Mode**: Place an empty **`portable.flag`** file next to `AgentPulse.exe` to store settings, `warehouse.json`, `quota-cache.json`, and DPAPI-encrypted keys inside **`./data/`** beside the executable instead of `%LOCALAPPDATA%\AgentPulse`.

### Option B — Build from Source (Windows 10/11 + .NET 8 SDK)

```powershell
git clone https://github.com/Doc98-k/Doc_K_AgentPulse.git
cd Doc_K_AgentPulse
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` runs the full unit test suite first, then produces a self-contained single-file `dist\AgentPulse.exe` and writes `dist\SHA256SUMS.txt`.

To run tests directly:

```powershell
dotnet run --project tests\AgentPulse.Tests -c Release
```

---

## Supported UI Languages (Alphabetical Order)

Every dashboard card, tooltip, activation guide, and compact HUD label supports all **8 languages** with strict 1:1 translation key parity:

| Code | Language | Label in Selector |
| :--- | :--- | :--- |
| `en` | English | `EN · English` |
| `es` | Spanish | `ES · Español` |
| `ja` | Japanese | `JA · 日本語` |
| `ko` | Korean | `KO · 한국어` |
| `mn` | Mongolian | `MN · Монгол` |
| `ru` | Russian | `RU · Русский` |
| `zh-CN` | Simplified Chinese | `ZH-CN · 简体中文` |
| `zh-TW` | Traditional Chinese | `ZH-TW · 繁體中文` |

---

## Architecture & Privacy Design

![AgentPulse Local-Only Architecture and Privacy](docs/assets/05-architecture-and-privacy.png)

- **100% Loopback-Only Server**: Embedded Kestrel listens strictly on `127.0.0.1` (`127.0.0.1:17420–17429`, writing the bound port to `active-port.txt`). When explicitly enabled, the optional local LLM tap proxy also binds strictly to `127.0.0.1` (default port `17421`). No unauthenticated remote or LAN listener is exposed.
- **Session Authentication**: All `/api/*` endpoints and `/api/stream` require a valid `ap_session` HttpOnly SameSite=Strict cookie, `?token=` bootstrap query token, or `Authorization: Bearer <token>` header verified with constant-time comparison (`CryptographicOperations.FixedTimeEquals`), except two explicitly scoped local endpoints: `/api/health` (minimal readiness check) and `/api/hooks/claude` (loopback non-browser CLI hook receiver verified without a web Origin).
- **Windows DPAPI Secrets**: Any API key added for Pay-As-You-Go balance queries is encrypted via `ProtectedData` (`CurrentUser` scope).
- **Privacy Mask (`Mask ON`)**: Scrubs local OS usernames from displayed filesystem paths, masks your machine hostname as `Local PC`, and redacts secret/API-key prefixes automatically while keeping trailing project folder names readable.

See [`SECURITY.md`](SECURITY.md) for the complete security boundary specification.

---

## Open-Source Credits & Ecosystem References

AgentPulse is an independent, clean-room C# / .NET 8 implementation. Its telemetry conventions, multi-provider quota framing, cache accounting, and local hardware monitoring patterns were informed by studying the following **OSI-approved open-source projects** — deep thanks to their maintainers:

| Category | Repository | License | Ecosystem Pattern Referenced |
| :--- | :--- | :--- | :--- |
| **Windows Native & Tray** | [`dichiara19/ai-meter`](https://github.com/dichiara19/ai-meter) | Apache-2.0 | Windows tray UX, cloud quotas paired with local Ollama/LM Studio VRAM telemetry |
| **Windows Tray & Loopback** | [`datell1357/AI-Usage-for-Windows`](https://github.com/datell1357/AI-Usage-for-Windows) | MIT | Single-binary Windows tray packaging and loopback JSON API architecture |
| **Tray Bar & Pacing** | [`nooblk-98/burnbar`](https://github.com/nooblk-98/burnbar) | MIT | Zero-proxy local credential parsing and clean pace-bar quota framing |
| **Windows CodexBar Port** | [`nesszer/Win-CodexBar`](https://github.com/nesszer/Win-CodexBar) | MIT | Reset countdown formatting and burn-rate indicators for coding CLIs |
| **Multi-Provider Quotas** | [`steipete/CodexBar`](https://github.com/steipete/CodexBar) | MIT | Multi-provider 5h/weekly normalization across Codex, Claude, Antigravity & Grok |
| **Provider SWR Polling** | [`robinebers/openusage`](https://github.com/robinebers/openusage) | MIT | Zero-login local auth lookup and SWR-style throttling to avoid rate limits |
| **Single-Binary Go TUI** | [`janekbaraniewski/openusage`](https://github.com/janekbaraniewski/openusage) | MIT | Modular provider auto-discovery and unified rate-limit normalization |
| **5h Billing & Pricing** | [`ryoppippi/ccusage`](https://github.com/ryoppippi/ccusage) | MIT | Offline JSONL token/cost calculation split cleanly into uncached, cache-read, and cache-write |
| **Persistent Cache & Speed** | [`mag123c/toktrack`](https://github.com/mag123c/toktrack) | MIT | Local persistent warehouse pattern to survive Claude Code's 30-day JSONL auto-cleanup |
| **Inventory & File Watcher** | [`FlorianBruniaux/ccboard`](https://github.com/FlorianBruniaux/ccboard) | MIT / Apache-2.0 | Live inspection of active sessions, hooks, skills, plugins, and MCP servers |
| **Multi-CLI Config Switch** | [`farion1231/cc-switch`](https://github.com/farion1231/cc-switch) | MIT | Multi-tool configuration inventory and non-destructive CLI settings inspection |
| **Subagent Tree Trace** | [`lanegrid/agtrace`](https://github.com/lanegrid/agtrace) | MIT / Apache-2.0 | Normalized parent/child subagent hierarchy and per-agent context window tracking |
| **Multi-Session Dashboard** | [`tombelieber/claude-view`](https://github.com/tombelieber/claude-view) | MIT | Concurrent session cards with live nested tool & subagent visibility |
| **Cross-CLI Heatmap** | [`junhoyeo/tokscale`](https://github.com/junhoyeo/tokscale) | MIT | Multi-CLI daily aggregation across Claude, Codex, Gemini CLI, and frontier tools |
| **Zero-Config Tray** | [`jens-duttke/usage-monitor-for-claude`](https://github.com/jens-duttke/usage-monitor-for-claude) | MIT | Frictionless zero-config single-executable tray startup UX |
| **StatusLine Context** | [`jarrodwatts/claude-hud`](https://github.com/jarrodwatts/claude-hud) | MIT | Using Claude Code `statusLine` stdin telemetry (`rate_limits`, context window) non-destructively |
| **Antigravity UX** | [`n2ns/antigravity-panel`](https://github.com/n2ns/antigravity-panel) | Apache-2.0 | Antigravity quota tracking and depletion prediction UX |
| **API Credit Ledger** | [`monah-studio/openbalance`](https://github.com/monah-studio/openbalance) | MIT | Separating API Pay-As-You-Go balance adapters by provider capability tier |
| **Local LLM & VRAM** | [`elbruno/ElBruno.OllamaMonitor`](https://github.com/elbruno/ElBruno.OllamaMonitor) | MIT | .NET Ollama REST API (`/api/ps`, `/api/tags`) and process resource polling |
| **Rust Local VRAM HUD** | [`MedGm/Ollie`](https://github.com/MedGm/Ollie) | MIT | Side-by-side workstation RAM + GPU VRAM metrics with loaded Ollama models |
| **Runtime Memory Telemetry** | [`DingoOz/llm-visuals`](https://github.com/DingoOz/llm-visuals) | MIT | Unified local inference telemetry conventions across Ollama, LM Studio, llama.cpp & vLLM |
| **Local LLM TUI** | [`ProgrammerPeasant/llmtop`](https://github.com/ProgrammerPeasant/llmtop) | MIT | Real-time local GPU memory pressure monitoring alongside active inference sessions |

---

## License

Released under the [MIT License](LICENSE).
