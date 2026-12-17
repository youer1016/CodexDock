# CodexDock for macOS

适用于 macOS 13 及以上。随附应用在 Apple 芯片 Mac 上构建，采用本地临时签名，未经 Apple 公证。Intel Mac 可尝试在本机编译，尚未测试。

## 使用

将 CodexDock.app 放入应用程序目录后打开。点击菜单栏图标或按 ⌥⇧C 显示面板。在设置中点击快捷键后按新组合，Delete 清除，Esc 取消。⌘1、⌘2、⌘3 切换页面，⌘R 刷新。

- 已通过 Codex 登录时，点击「保存当前」读取 CODEX_HOME 下的 auth.json。默认目录为 ~/.codex。Finder 启动的应用可能不继承终端变量。仅支持含 ChatGPT tokens 的文件。
- 也可以导入 JSON 或通过浏览器授权。回调使用 localhost:1455，自动回调失败时可在面板粘贴完整回调网址。请勿将该网址发给他人。
- 切换会先保存已有登录，再覆盖 auth.json。首次切换前建议自行备份。Codex 已打开时可能需要重启。未设置过此选项时默认启用自动重启。确认切换后先请求退出 Codex，再写入并复核登录文件，最后重新打开客户端。已有偏好设置会保留。
- 账号凭据保存在登录钥匙串中。重新构建或替换临时签名应用后可能需要再次允许钥匙串访问。邮箱、别名、额度和偏好保存在本机用户偏好中。删除保存的账号不会清除当前 auth.json。
- 用量查询和续期沿用原仓库的服务地址。热力图在本机读取 sessions，按每周重置时间在五分钟内就近匹配。账号重置时间接近时归属可能有误。消耗速度按当前窗口已使用比例及经过时间估算。
- 系统通知和登录时启动受 macOS 权限控制。GitHub 按钮打开版本页面。未迁移 Windows 旧账号扫描、自动检查版本、托盘右键快捷菜单和提前 15 分钟提醒。

## 构建与检查

在仓库根目录执行 macOS/build.sh，输出 macOS/build/CodexDock.app。依赖 Xcode Command Line Tools、Python 3。使用系统 AppKit、WebKit、Security、Network 和 UserNotifications，无需 Node 或 Codex CLI。

执行 macOS/test.sh 会使用临时目录检查模拟登录切换、文件权限、会话增量统计，以及五种语言、两种主题和三个页面的渲染。测试未进行真实 OAuth、钥匙串授权、线上额度请求、系统通知或 Codex 重启。
