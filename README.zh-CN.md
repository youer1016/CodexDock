<p align="right">
  <a href="README.md">English</a> | <strong>简体中文</strong>
</p>

<p align="center">
  <img src="docs/screenshots/accounts-zh.png" width="380" alt="CodexDock 中文主界面" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/accounts-dark.png" width="380" alt="CodexDock 深色模式" />
</p>

# CodexDock（支持 Windows 与 macOS）

轻量、无需安装 CLI 的桌面端多账号 OpenAI Codex 管理工具：实时监测 5 小时 / 每周额度、分析消耗速率与续航时间、可视化 24 小时重置时钟与 Token 热力图，并支持一键秒切账号。

同时提供 **Windows 原生版**（`.NET Framework 4.x / WPF`，单文件 `.exe` 免运行库）与 **macOS 原生菜单栏版**（`macOS 13+ / Swift / AppKit + WebKit`），全程不依赖 Node.js、Electron 或终端里的 `codex` CLI。

---

## v1.3.0 更新亮点

- **Windows & macOS 双平台合并发布**：正式合入原生 macOS 菜单栏版本（[`macOS/`](macOS/)），统一界面风格与核心功能。
- **全新「24 小时重置时钟 + 彩色多号日历环」分栏视图**：左侧以 24 小时表盘直观画出指针时间与未来重置倒计时圆弧（实心=每周重置、空心=5 小时重置），右侧月历以分段彩色圆环标注每个日期涉及的账号，点击任意日期即可同步联动时钟、环选状态与重置时间线。
- **界面细节打磨**：优化热力图三栏指标竖线排版与星期标签对齐，日历切月改用局部平滑过渡动画，零整页闪烁。

---

## 核心功能

- **零 CLI 浏览器原生授权**：通过 OpenAI OAuth 2.0 PKCE 授权接入（自动监听 `localhost:1455` 并支持手动粘贴回调链接），自动刷新过期令牌并直连 HTTPS 查询实时用量。
- **无框极简设计**：去除冗余外框与胶囊包裹，多账号完整展开；支持自动 / 浅色 / 深色主题、剩余与已用百分比切换、账号备注名，以及当前额度偏低时的智能切换建议。
- **消耗速度与续航甘特图**：支持 **5 小时**与 **每周 (7天)** 两种视距，直观对比各账号当前消耗速率（`%/h`、`%/d`）、预计续航时长、耗尽后等待冷却区间与准确重置刻度。
- **近 12 周 Token 热力图**：自动扫描本地 `.codex/sessions` 对话日志，按每周重置锚点归因至对应账号，统计今日、近 7 天 Tokens 与活跃天数。
- **全局热键与快捷键**：
  - 任意界面一键呼出 / 隐藏面板：Windows 默认 **`Alt + Shift + C`**，macOS 默认 **`⌥⇧C`**（可在设置点击右侧按钮自由录制新快捷键，`Del` 清空）。
  - 面板内快捷键：`Esc` 返回或隐藏、`F5` / `Ctrl+R` / `⌘R` 刷新全部、`Ctrl+1/2/3` / `⌘1/2/3` 与 `Ctrl+Tab` 切换页面。
- **智能提醒与多语言**：支持可自由开关的低额度阈值（`10%–30%`）预警与重置恢复提醒；内置 `自动`、`简体中文`、`繁體中文`、`English`、`日本語`、`한국어` 五语实时切换及设置内 GitHub 版本更新检查。

---

## 数据分析与偏好设置预览

<p align="center">
  <img src="docs/screenshots/insights-zh.png" width="380" alt="消耗甘特图、Token 热力图与 24 小时重置时钟日历" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings.png" width="380" alt="偏好设置、快捷键录制与更新检查" />
</p>

---

## 快速使用与源码构建

### Windows 版（Windows 10 / 11）
可直接前往 [Releases 页面](https://github.com/youer1016/CodexDock/releases) 下载单文件 `CodexDock.exe` 双击运行，或使用系统自带的 `.NET Framework 4.x` 编译器一键源码构建（无需安装 .NET SDK 或 Visual Studio）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

### macOS 版（macOS 13+，Apple Silicon / Intel）
需安装 Xcode Command Line Tools 与 Python 3，在仓库根目录执行构建脚本输出 `macOS/build/CodexDock.app`（详细说明与自动化检查见 [`macOS/README.md`](macOS/README.md)）：

```bash
chmod +x macOS/build.sh
./macOS/build.sh
open macOS/build/CodexDock.app
```

---

## 凭据与隐私安全

- 切换账号时读写 `%USERPROFILE%\.codex\auth.json`（Windows）或 `~/.codex/auth.json`（macOS）/ `$CODEX_HOME` 中的 ChatGPT 文件登录。
- **Windows**：已保存账号使用 **Windows DPAPI**（`CurrentUser`）加密存放于 `%LOCALAPPDATA%\CodexDock\Accounts`；状态缓存、备注与设置（`state.json`、`telemetry_cache.json`）均不含任何登录令牌。
- **macOS**：账号凭据安全存放于系统**登录钥匙串**（`com.youer1016.CodexDock`），其余偏好与缓存保留在本机用户配置中。

---

## 请我喝杯咖啡 (Buy Me a Coffee)

如果 CodexDock 提升了你的开发效率，欢迎请作者喝杯咖啡：

<p align="center">
  <img src="docs/buy-me-a-coffee-qr.png" width="420" alt="赞赏二维码" />
</p>
