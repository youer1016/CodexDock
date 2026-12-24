<p align="right">
  <strong>English</strong> | <a href="README.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <img src="docs/screenshots/accounts-light.png" width="380" alt="CodexDock v1.3.7 Light Mode" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/accounts-dark.png" width="380" alt="CodexDock v1.3.7 Dark Mode" />
</p>

# CodexDock (Windows & macOS)

A lightweight, CLI-free desktop menu bar and system tray manager for multi-account OpenAI Codex quota monitoring, burn-rate analytics, 24-hour clock-calendar reset scheduling, and instant account switching.

Built natively for both **Windows** (`.NET Framework 4.x / WPF + WinForms`, single `.exe`, zero external runtime) and **macOS** (`macOS 13+ / Swift / AppKit + WebKit`, Universal `arm64 + x86_64`), without requiring Node.js, Electron, or `codex` CLI.

---

## What's New in v1.3.8

- **Seamless Client Exit & Relaunch Across Both Platforms**:
  - **Windows**: Automatically closes all packaged `OpenAI.Codex` desktop/helper processes (`CloseMainWindow` + clean helper termination), swaps `auth.json`, and relaunches Codex Desktop without requiring manual exit; refreshed tray notification `AppUserModelID` branding (`brand_logo_06.png`) so Windows 11 notifications show the new logo cleanly.
  - **macOS**: Retries exit when Codex hides its window, surfaces switch progress inline, supports forced-quit confirmation when needed, and verifies relaunch (`macOS/Desktop.swift`).
- **Quota Bar & Layout Alignment**: Pairwise aligned 5h/weekly quota bars and tight/stacked responsive formatting across `100%` values and all 5 languages.

- **Reset Credits, Early Recovery Tracking & Manual Reset Logging**:
  - Reads live `/backend-api/wham/rate-limit-reset-credits` counts and event history (`granted`, `used`, `expires`), plus separate detection of unconfirmed early quota recoveries.
  - Added **`+ Log`** (`＋ 补记`) directly in the Reset Calendar header with a centered date-time stamp (`YYYY-MM-DD · HH:mm`) and inline leap-year calendar picker.
- **Instant Hover Hint Popovers (`#hint`)**:
  - Zero-delay cursor-tracking tooltips across **24h clock arcs & dots**, **calendar date rings**, **Go-to-Today icon**, **account sync age** (`Last quota refresh · YYYY-MM-DD HH:mm`), and the **footer `i` help guide**.
- **Unified Windows & macOS Accounts Typography**:
  - Clean single-line active summary in the header, non-truncated wrapping titles (with workspace badges for multi-workspace emails), unified semantic colors (`#16B84C` / `#ED9200` / `#EF2929`), compact `d` / `h` / `m` durations, reset countdown + clock above the aligned 5h/weekly bars, and burn speed below.
- **Automatic Release Check & Red Settings Badge**:
  - Checks GitHub Releases at startup and every 6 hours, displaying a red indicator dot on **Settings** and a direct `vX.Y.Z ↗` button when a newer version is available.
- **Universal macOS Installer & Keychain Caching**:
  - Added `macOS/package.sh` producing a Universal (`arm64` + `x86_64`) `.pkg` installer alongside cached session Keychain reads to prevent repeated authorization prompts.

---

## Core Features

- **CLI-Free OAuth & Live API**: Sign in directly via browser OpenAI OAuth 2.0 PKCE (`localhost:1455` callback with manual paste fallback), refresh expired tokens automatically, and query 5-hour/weekly quotas and reset credits over HTTPS.
- **Frameless Apple-Inspired UI**: Displays all connected accounts cleanly without card clutter; supports Light / Dark / Auto themes, Left % vs. Used % display, aliases, and smart low-quota switch recommendations.
- **Burn Speed & Runway Gantt Chart**: Compares live consumption speed (`%/h` or `%/d`), projects runway time before reset, and visualizes cooldown tracks across **5-hour** and **7-day** views.
- **12-Week Token Heatmap & 24h Clock-Calendar**: Attributes local `.codex/sessions` logs to each account by weekly reset anchor, paired with a 4-track 24h radial reset clock, segmented date rings, reset credit counts, and chronological timeline.
- **Global Hotkey & Keyboard Shortcuts**:
  - Toggle the panel anywhere via customizable global hotkey (`Alt+Shift+C` on Windows / `⌥⇧C` on macOS; click to record in Settings, `Del` to clear).
  - In-panel shortcuts: `Esc` (close dialog / back / hide), `F5` / `Ctrl+R` / `⌘R` (refresh all), `Ctrl+1/2/3` or `⌘1/2/3` & `Ctrl+Tab` (switch tabs).
- **Smart Alerts & 5 Languages**: Configurable low-quota threshold (`10%–30%`) and recovery notifications, plus instant switching between `Auto`, `简体中文`, `繁體中文`, `English`, `日本語`, and `한국어`.

---

## Insights & Settings Previews

<p align="center">
  <img src="docs/screenshots/insights.png" width="380" alt="Burn Gantt, Token Heatmap, 24h Clock Hover Hint, and Reset Calendar" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings.png" width="380" alt="Settings, Hotkey Recorder, Multi-Language, and Release Dot" />
</p>

---

## Quick Start & Build from Source

### Windows (Windows 10 / 11)
Download `CodexDock.exe` from [Releases](https://github.com/youer1016/CodexDock/releases), or compile locally with the built-in `.NET Framework 4.x` compiler (no `.NET SDK` or Visual Studio required):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

### macOS (macOS 13+, Apple Silicon & Intel)
Install via `CodexDock-1.3.8.pkg` from [Releases](https://github.com/youer1016/CodexDock/releases) (Universal binary), or build/package locally with Xcode Command Line Tools + Python 3 (see [`macOS/README.md`](macOS/README.md)):

```bash
chmod +x macOS/build.sh macOS/package.sh macOS/test.sh
./macOS/build.sh      # builds macOS/build/CodexDock.app (arm64 + x86_64)
./macOS/package.sh    # verifies signing & architecture and outputs .pkg
./macOS/test.sh       # runs headless smoke & persistence checks
```

---

## Storage & Security

- Switches the active ChatGPT login in `%USERPROFILE%\.codex\auth.json` (Windows) or `~/.codex/auth.json` (macOS) / `$CODEX_HOME`.
- **Windows**: Saved account tokens are encrypted locally using **Windows DPAPI** (`CurrentUser`) under `%LOCALAPPDATA%\CodexDock\Accounts`. Non-secret preferences, manual logs, and quota/telemetry caches reside in `state.json` and `telemetry_cache.json`.
- **macOS**: Credentials are secured in the **macOS Keychain** (`com.youer1016.CodexDock`) with in-process caching to avoid unnecessary prompts; non-secret preferences, reset records, and observations stay in user defaults.

---

## Buy Me a Coffee

If CodexDock helps your daily workflow, feel free to support the project:

<p align="center">
  <img src="docs/buy-me-a-coffee-qr.png" width="420" alt="Buy Me a Coffee QR Codes" />
</p>
