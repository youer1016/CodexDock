<p align="center">
  <img src="docs/screenshots/accounts-light.png" width="380" alt="CodexDock Light UI" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/accounts-dark.png" width="380" alt="CodexDock Dark UI" />
</p>

# CodexDock for Windows

A lightweight, CLI-free Windows system tray manager for multi-account OpenAI Codex usage monitoring, burn-rate analytics, reset scheduling, and instant account switching.

Built purely with native **WPF + WinForms + .NET Framework 4.x** (`csc.exe`), requiring zero Node.js, Electron, or external CLI installation.

---

## Features

- **CLI-Free OAuth & Direct API**: Connects accounts directly through OpenAI OAuth 2.0 PKCE in your browser (`localhost:1455` callback with manual fallback), automatically refreshes tokens, and queries live 5-hour and weekly quota windows directly over HTTPS.
- **Clean Frameless Account List**: Minimalist divider layout that expands cleanly for 3+ accounts without unnecessary scrollbars, supports custom aliases, workspace badges, smart low-quota switch recommendations, and Light / Dark / Auto themes.
- **Burn Speed & Runway Gantt Chart**: Compares how fast each account is consuming quota (`%/h` or `%/d`), projects remaining runway vs. reset ticks, and highlights cooldown windows across **5-hour** and **7-day** horizons.
- **12-Week Token Heatmap & Reset Calendar**: Aggregates local `.codex/sessions` logs attributed to each account's weekly reset anchor, paired with an interactive monthly reset calendar and upcoming reset timeline.
- **Smart Tray Alerts**: Optional Windows tray notifications for low quota (configurable `10%–30%` threshold), exhausted accounts with best-alternative recommendations, recovery within 15 minutes, completed resets, and expired auth.
- **Global Toggle Hotkey & Keyboard Shortcuts**:
  - System-wide hotkey (`Alt+Shift+C` by default, customizable to any `Ctrl/Alt/Shift + Key` shortcut in Settings) toggles showing and hiding the panel from anywhere.
  - In-panel shortcuts: `Esc` (close overlay / return / hide), `F5` or `Ctrl+R` (refresh all), `Ctrl+1/2/3` or `Ctrl+Tab` (switch tabs).
- **Multi-Language UI**: Instant live switching between `Auto`, `简体中文`, `繁體中文`, `English`, `日本語`, and `한국어`.

---

## More Screenshots

<p align="center">
  <img src="docs/screenshots/insights.png" width="380" alt="Burn Gantt, Token Heatmap, and Reset Calendar" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings.png" width="380" alt="Settings, Hotkey Recorder, and Multi-Language UI" />
</p>

---

## Build from Source

No `.NET SDK` or Visual Studio installation is required on Windows 10/11 — the build script uses the inbox `.NET Framework 4.x` C# compiler:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

This outputs `CodexDock.exe` with `AppIcon.ico` embedded.

---

## Storage & Privacy

- Reads and switches the active ChatGPT login file under `%USERPROFILE%\.codex\auth.json` (or `%CODEX_HOME%`).
- Saved account profiles are encrypted locally using **Windows DPAPI** (`DataProtectionScope.CurrentUser`) under `%LOCALAPPDATA%\CodexDock\Accounts`.
- Cached quota snapshots, aliases, hotkey settings, and session telemetry caches are stored locally in `%LOCALAPPDATA%\CodexDock\state.json` and `%LOCALAPPDATA%\CodexDock\telemetry_cache.json` without access/refresh tokens.

---

## Buy Me a Coffee

If CodexDock saves you time switching accounts and tracking quota limits, feel free to buy me a coffee!

<p align="center">
  <img src="docs/buy-me-a-coffee-qr.png" width="420" alt="Buy Me a Coffee QR Codes" />
</p>

<!-- Maintainer note: replace docs/buy-me-a-coffee-qr.png with your personal QR code image before or after pushing to GitHub. -->
