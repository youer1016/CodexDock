import Cocoa

enum DesktopError: String, Error {
    case busy = "额度刷新尚未完成，暂未退出客户端。请稍后重试。"
    case missing = "找不到 Codex 客户端。请打开客户端后重试。"
    case refused = "客户端未接受退出请求，账号未切换。请检查是否有待确认的窗口。"
    case timeout = "客户端尚未退出，账号未切换。请先保存工作并退出客户端。"
    case reopened = "客户端在切换前又启动了，已停止切换。"
    case launch = "无法启动客户端，请手动打开。"
    case switched = "登录文件已切换，但客户端未能重新启动。请手动打开客户端。"
}

@MainActor
struct Desktop {
    let identifier: String
    var running: [NSRunningApplication] {
        NSWorkspace.shared.runningApplications.filter {
            !$0.isTerminated && $0.bundleIdentifier == identifier
        }
    }
    var location: URL? {
        running.first?.bundleURL ?? NSWorkspace.shared.urlForApplication(withBundleIdentifier: identifier)
    }

    func launch(_ url: URL, excluding old: Set<pid_t> = []) async throws {
        for attempt in 0..<3 {
            if attempt > 0 { try await Task.sleep(nanoseconds: 800_000_000) }
            let config = NSWorkspace.OpenConfiguration()
            config.activates = true
            config.createsNewApplicationInstance = false
            let launched: NSRunningApplication? = await withCheckedContinuation { continuation in
                NSWorkspace.shared.openApplication(at: url, configuration: config) { app, _ in
                    continuation.resume(returning: app)
                }
            }
            guard let app = launched,
                  app.bundleIdentifier == identifier, !old.contains(app.processIdentifier) else { continue }
            for _ in 0..<80 {
                if app.isTerminated { break }
                if app.isFinishedLaunching {
                    try await Task.sleep(nanoseconds: 500_000_000)
                    if !app.isTerminated { return }
                    break
                }
                try await Task.sleep(nanoseconds: 150_000_000)
            }
        }
        throw DesktopError.launch
    }

    func restart(progress: (String) -> Void = { _ in },
                 allowForce: () -> Bool = { false },
                 changing login: () throws -> Void) async throws {
        let hosts = running
        guard let url = hosts.first?.bundleURL ?? location else { throw DesktopError.missing }
        let old = Set(hosts.map { $0.processIdentifier })
        // A client can close its window and keep its original process alive.
        func survivors() -> [NSRunningApplication] {
            hosts.filter { !$0.isTerminated && NSRunningApplication(processIdentifier:$0.processIdentifier)?.bundleIdentifier == identifier }
        }
        if !hosts.isEmpty {
            progress("正在退出客户端…")
            for attempt in 0..<2 {
                let pending=survivors()
                if pending.isEmpty { break }
                if attempt==1 {progress("客户端仍在运行，正在再次请求退出…")}
                for host in pending { _=host.terminate() }
                for _ in 0..<25 {
                    if survivors().isEmpty {break}
                    try await Task.sleep(nanoseconds:200_000_000)
                }
            }
            if !survivors().isEmpty {
                guard allowForce() else{throw DesktopError.timeout}
                for host in survivors() {
                    guard host.forceTerminate() || host.isTerminated else{throw DesktopError.refused}
                }
            }
            for _ in 0..<40 {
                if survivors().isEmpty && running.isEmpty {break}
                try await Task.sleep(nanoseconds:150_000_000)
            }
            guard survivors().isEmpty else{throw DesktopError.timeout}
        }
        guard running.isEmpty else { throw DesktopError.reopened }
        progress("正在写入并核对登录文件…")
        do {
            try login()
        } catch {
            if !hosts.isEmpty { try await launch(url, excluding: old) }
            throw error
        }
        progress("正在重新打开客户端…")
        do { try await launch(url, excluding: old) }
        catch { throw DesktopError.switched }
    }
}
