<p align="right">
  <a href="README.md">English</a> | <strong>简体中文</strong>
</p>

<p align="center">
  <img src="docs/screenshots/accounts-zh.png" width="380" alt="CodexDock v1.3.7 中文主界面" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/accounts-dark.png" width="380" alt="CodexDock v1.3.7 深色模式" />
</p>

# CodexDock（Windows & macOS 双端原生版）

轻量、无需安装 Codex CLI 的桌面端多账号 OpenAI 管理工具：实时监控 5 小时与每周额度、追踪消耗速率与续航、可视化 24 小时重置时钟日历与 12 周 Token 热力图，并支持一键秒切账号。

双端均采用各自系统原生技术栈构建——**Windows**（`.NET Framework 4.x / WPF + WinForms`，单文件 `.exe` 免运行库）与 **macOS**（`macOS 13+ / Swift / AppKit + WebKit`，Apple Silicon + Intel 通用包），零 Node.js、零 Electron、零命令行依赖。

---

## v1.3.8 更新亮点

- **双端免手动退出一键秒切与通知品牌焕新**：
  - **Windows**：自动识别并安全退出商店版 `OpenAI.Codex` 主程序及后台子进程、原子切换 `auth.json` 后自动重开客户端；并显式注册 `AppUserModelID` 修复系统通知左上角旧图标缓存。
  - **macOS**：支持隐藏窗口后二次请求退出、实时显示切换进度与强制退出确认、校验客户端启动完成（`macOS/Desktop.swift`）。
- **额度进度条与多语言对齐加固**：5h / 每周两栏成对自适应紧排与换行，确保 `100%` 与多语言长文案下进度条严格对齐。

- **重置卡明细、`＋ 补记` 弹窗与提前恢复追踪**：
  - 自动接入 `/backend-api/wham/rate-limit-reset-credits` 接口显示可用重置卡数量及发放/使用/到期明细，并将系统未确认原因的提前额度恢复单独标注为「观测到提前恢复 · 原因待确认」。
  - 重置日历新增 **`＋ 补记`** 入口：居中的账号/事件下拉、紧凑居中 `YYYY-MM-DD · HH:mm` 时间栏及闰年精确的内嵌迷你日历选日器；手动记录带 `✎` 标记并支持列表单条删除。
- **即时跟随鼠标悬浮气泡（`#hint`）**：
  - 在 **24 小时重置表盘弧线与圆点**、**月历多号圆环日期**、**「回到今天」图标**、**账号刷新时间** 以及 **底部 `i` 帮助说明** 上实现 0 延迟即时悬浮提示卡片。
- **账号与用量文字排版双端 1:1 对齐**：
  - 精简顶栏当前账号状态摘要；支持长别名/长邮箱完整折行（同一邮箱多工作区自动显示 workspace 尾标）；时间统一紧凑 `d / h / m` 缩写（如 `4h 21m`、`6d 16h`）；重置倒计时置于对齐后的 5px 进度条上方、速率置于下方；统一高/中/低电量色阶（`#16B84C / #ED9200 / #EF2929`）。
- **自动版本更新检查与设置红点提示**：
  - 启动及每 6 小时自动探测 GitHub Releases 最新正式版；检测到新版时在「偏好设置」标签亮起红点并显示高亮下载按钮 `vX.Y.Z ↗`。
- **macOS 通用 `.pkg` 安装包与钥匙串缓存**：
  - macOS 新增 `macOS/package.sh` 生成 `arm64 + x86_64` 双架构 `.pkg` 安装包，并加入会话内钥匙串访问缓存以减少重复授权弹窗。

---

## 核心功能

- **零 CLI 浏览器原生授权**：基于 OpenAI OAuth 2.0 PKCE 授权接入（自动监听 `localhost:1455` 并支持手动粘贴回调 URL），自动续期过期令牌并直连 HTTPS 拉取实时用量与重置卡数据。
- **Apple 极简无框设计**：三账号及以上直接完整展示；支持自动 / 浅色 / 深色主题、剩余 / 已用百分比切换、自定义别名、当前账号偏低时的一键推荐切换栏。
- **消耗速度与续航甘特图**：对比 **5 小时** 与 **每周 (7天)** 实时消耗速率（`%/h`、`%/d`）、预计续航时长、耗尽后等待冷却区间与准确重置刻度。
- **近 12 周 Token 热力图 & 24 小时重置时钟日历**：读取本地 `.codex/sessions` 并按每周重置锚点归因到对应账号；左侧 4 轨 24h 表盘与右侧分段彩色日历环联动，点击任意日期或悬停圆弧即可查看详细计划。
- **全局热键与快捷键**：
  - 全局一键呼出/隐藏：Windows 默认 **`Alt + Shift + C`**，macOS 默认 **`⌥⇧C`**（可在设置内自由录制自定义快捷键，`Del` 清除）。
  - 面板内快捷操作：`Esc` 关闭弹窗或隐藏、`F5` / `Ctrl+R` / `⌘R` 刷新全部、`Ctrl+1/2/3`（`⌘1/2/3`）及 `Ctrl+Tab` 切换页面。
- **智能提醒与 5 国语言**：支持低额度阈值（`10%–30%`）与恢复/重置预警开关，内置 `自动`、`简体中文`、`繁體中文`、`English`、`日本語`、`한국어` 实时切换。

---

## 数据分析与偏好设置预览

<p align="center">
  <img src="docs/screenshots/insights-zh.png" width="380" alt="消耗甘特图、Token 热力图与 24h 时钟悬浮提示" />
  &nbsp;&nbsp;
  <img src="docs/screenshots/settings.png" width="380" alt="偏好设置、快捷键录制与版本更新红点" />
</p>

---

## 快速安装与源码构建

### Windows 版（Windows 10 / 11）
前往 [Releases 页面](https://github.com/youer1016/CodexDock/releases) 下载单文件 `CodexDock.exe` 直接运行，或用系统自带 `.NET Framework 4.x` 编译器一键构建（无需安装 .NET SDK 或 Visual Studio）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

### macOS 版（macOS 13+，Apple Silicon / Intel 通用）
可从 [Releases 页面](https://github.com/youer1016/CodexDock/releases) 下载 `CodexDock-1.3.8.pkg` 安装包，或在仓库根目录编译构建（详情见 [`macOS/README.md`](macOS/README.md)）：

```bash
chmod +x macOS/build.sh macOS/package.sh macOS/test.sh
./macOS/build.sh      # 构建双架构 macOS/build/CodexDock.app
./macOS/package.sh    # 校验签名与架构并生成 .pkg 安装包
./macOS/test.sh       # 运行本地自动化测试
```

---

## 凭据与隐私安全

- 切换账号仅读写 `%USERPROFILE%\.codex\auth.json`（Windows）或 `~/.codex/auth.json`（macOS）/ `$CODEX_HOME` 中的登录凭据。
- **Windows**：已保存凭据使用 **Windows DPAPI**（`CurrentUser`）本地加密存放在 `%LOCALAPPDATA%\CodexDock\Accounts`；其余配置、补记事件与统计缓存存放在 `state.json` 与 `telemetry_cache.json`。
- **macOS**：账号凭据保存于系统**登录钥匙串**（`com.youer1016.CodexDock`）并在进程内做权限缓存以减少重复弹窗，不向任何第三方上传隐私数据。

---

## 请我喝杯咖啡 (Buy Me a Coffee)

如果 CodexDock 提升了你的开发效率，欢迎请作者喝杯咖啡：

<p align="center">
  <img src="docs/buy-me-a-coffee-qr.png" width="420" alt="赞赏二维码" />
</p>
