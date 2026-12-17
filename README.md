<p align="right">
  <strong>English</strong> | <a href="README.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <img src="docs/screenshots/accounts-light.png" width="380" alt="CodexDock Light Mode" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/accounts-dark.png" width="380" alt="CodexDock Dark Mode" />
</p>

# CodexDock (Windows & macOS)

A lightweight, CLI-free desktop menu bar / system tray manager for multi-account OpenAI Codex quota monitoring, burn-rate analytics, 24-hour clock-calendar reset visualization, and instant account switching.

Built natively for both **Windows** (`.NET Framework 4.x / WPF + WinForms`, single `.exe`, zero runtime dependencies) and **macOS** (`macOS 13+ / Swift / AppKit + WebKit`), with zero Node.js, Electron, or `codex` CLI requirements.

---

## What's New in v1.3.0

- **Cross-Platform macOS + Windows Release**: Merged native macOS menu bar app ([`macOS/`](macOS/)) alongside Windows.
- **24-Hour Reset Clock & Segmented Calendar Split View**: Side-by-side 24h dial displaying upcoming resets on concentric orbital arcs paired with multi-account segmented ring badges around calendar dates (click any date to inspect its exact schedule and clock plot).
- **Refined Visualization & Polish**: Cleaner 3-column KPI dividers, crisp unclipped weekday axis labels, and instant flicker-free calendar switching.

---

## Core Features

- **CLI-Free OAuth & Live API**: Sign in directly via browser OpenAI OAuth 2.0 PKCE (`localhost:1455` callback with manual fallback), refresh tokens automatically, and fetch live 5-hour and weekly quota windows over HTTPS.
- **Frameless Apple-Inspired UI**: Clean divider list showing all connected accounts without unnecessary scrolling, with Light / Dark / Auto themes, remaining/used percentage mode, custom aliases, and smart low-quota switch suggestions.
- **Burn Speed & Runway Gantt Chart**: Compares live consumption speed (`%/h` or `%/d`), projects remaining runway before reset, and highlights cooldown windows across **5-hour** and **7-day** views.
- **12-Week Token Heatmap & 24h Clock-Calendar**: Attributes local `.codex/sessions` logs to each account by weekly reset anchor, paired with the 24h radial reset clock, circular day rings, and chronological timeline.
- **Global Hotkey & Keyboard Shortcuts**:
  - Toggle the panel from anywhere with a global shortcut (`Alt+Shift+C` / `⌥⇧C` default; click in Settings to record your own shortcut, `Delete` to clear).
  - In-panel shortcuts: `Esc` (dismiss / back / hide), `F5` / `Ctrl+R` / `⌘R` (refresh all), `Ctrl+1/2/3` or `⌘1/2/3` and `Ctrl+Tab` (switch tabs).
- **Smart Notifications & 5 Languages**: Configurable low-quota and reset recovery alerts, GitHub release check + repo link in Settings, and live switching between `Auto`, `简体中文`, `繁體中文`, `English`, `日本語`, and `한국어`.

---

## Insights & Settings Previews

<p align="center">
  <img src="docs/screenshots/insights.png" width="380" alt="Burn Gantt, 12-Week Token Heatmap, and 24h Clock-Calendar" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings.png" width="380" alt="Settings, Hotkey Recorder, Multi-Language, and Updates" />
</p>

---

## Quick Start & Build from Source

### Windows (Windows 10 / 11)
Download `CodexDock.exe` directly from [Releases](https://github.com/youer1016/CodexDock/releases), or build locally with the inbox `.NET Framework 4.x` C# compiler (no `.NET SDK` or Visual Studio required):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

### macOS (macOS 13+, Apple Silicon / Intel)
Build `macOS/build/CodexDock.app` natively using Xcode Command Line Tools + Python 3 (see [`macOS/README.md`](macOS/README.md) for full details and smoke tests):

```bash
chmod +x macOS/build.sh
./macOS/build.sh
open macOS/build/CodexDock.app
```

---

## Storage & Security

- Switches the active ChatGPT login in `%USERPROFILE%\.codex\auth.json` (Windows) or `~/.codex/auth.json` (macOS) / `$CODEX_HOME`.
- **Windows**: Saved account credentials are encrypted with **Windows DPAPI** (`CurrentUser`) under `%LOCALAPPDATA%\CodexDock\Accounts`. Non-secret state and telemetry caches reside in `state.json` and `telemetry_cache.json`.
- **macOS**: Account credentials are stored securely in the **macOS Keychain** (`com.youer1016.CodexDock`), while aliases, quota caches, and preferences stay in standard user defaults.

---

## Buy Me a Coffee

If CodexDock helps your workflow, feel free to support the project:

<p align="center">
  <img src="docs/buy-me-a-coffee-qr.png" width="420" alt="Buy Me a Coffee QR Codes" />
</p>
