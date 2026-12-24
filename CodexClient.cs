using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace CodexDock {
    internal sealed class QuotaFetchResult {
        internal Account UpdatedAccount;
        internal AccountQuota Quota;
        internal bool TokenRefreshed;
    }

    internal sealed class OAuthLoginSession : IDisposable {
        private const string ClientId = "app_EMoamEEZ73f0CkXaXp7hrann";
        private const string RedirectUri = "http://localhost:1455/auth/callback";
        private readonly string verifier;
        private readonly string state;
        private readonly TaskCompletionSource<string> codeTcs = new TaskCompletionSource<string>();
        private readonly List<TcpListener> listeners = new List<TcpListener>();
        private bool disposed;

        internal string AuthorizeUrl { get; private set; }
        internal bool PortListening { get; private set; }

        internal OAuthLoginSession() {
            verifier = RandomBase64Url(32);
            state = RandomBase64Url(24);
            string challenge;
            using (var sha = SHA256.Create()) {
                challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            }

            AuthorizeUrl = "https://auth.openai.com/oauth/authorize" +
                "?response_type=code" +
                "&client_id=" + Uri.EscapeDataString(ClientId) +
                "&redirect_uri=" + Uri.EscapeDataString(RedirectUri) +
                "&scope=" + Uri.EscapeDataString("openid profile email offline_access") +
                "&code_challenge=" + Uri.EscapeDataString(challenge) +
                "&code_challenge_method=S256" +
                "&id_token_add_organizations=true" +
                "&codex_cli_simplified_flow=true" +
                "&state=" + Uri.EscapeDataString(state) +
                "&originator=codex_cli_rs";
        }

        internal void StartListening(CancellationToken ct) {
            TryListen(IPAddress.Loopback, ct);
            TryListen(IPAddress.IPv6Loopback, ct);
        }

        private void TryListen(IPAddress address, CancellationToken ct) {
            try {
                var listener = new TcpListener(address, 1455);
                listener.Start();
                listeners.Add(listener);
                PortListening = true;
                Task.Run(() => AcceptLoopAsync(listener, ct));
            } catch {
                // Another listener or process may occupy one stack or port 1455; manual URL paste remains available.
            }
        }

        private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct) {
            while (!disposed && !ct.IsCancellationRequested && !codeTcs.Task.IsCompleted) {
                TcpClient client = null;
                try {
                    client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    var handled = await HandleClientAsync(client).ConfigureAwait(false);
                    if (handled) break;
                } catch {
                    if (disposed || ct.IsCancellationRequested) break;
                } finally {
                    if (client != null) {
                        try { client.Close(); } catch {}
                    }
                }
            }
        }

        private async Task<bool> HandleClientAsync(TcpClient client) {
            using (var stream = client.GetStream()) {
                stream.ReadTimeout = 5000;
                var buffer = new byte[16384];
                var read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (read <= 0) return false;

                var request = Encoding.ASCII.GetString(buffer, 0, read);
                var firstLineEnd = request.IndexOf('\n');
                var firstLine = firstLineEnd > 0 ? request.Substring(0, firstLineEnd).Trim() : request.Trim();
                var parts = firstLine.Split(' ');
                if (parts.Length < 2) return false;

                var target = parts[1];
                if (target.StartsWith("/favicon.ico", StringComparison.OrdinalIgnoreCase)) {
                    await WriteHttpResponseAsync(stream, "404 Not Found", "text/plain", "").ConfigureAwait(false);
                    return false;
                }

                string errorText;
                if (TryExtractCode(target, out errorText)) {
                    var html = "<!doctype html><html><head><meta charset=\"utf-8\"><title>CodexDock 登录成功</title>" +
                        "<style>body{font-family:-apple-system,'Segoe UI','Microsoft YaHei UI',sans-serif;background:#F5F5F7;color:#1D1D1F;display:flex;align-items:center;justify-content:center;height:100vh;margin:0;}" +
                        ".card{background:#FFFFFF;border:1px solid #E5E5EA;border-radius:18px;padding:34px 42px;text-align:center;max-width:400px;box-shadow:0 18px 44px rgba(0,0,0,.08);}" +
                        ".badge{width:48px;height:48px;border-radius:14px;background:#34C759;color:#fff;font-size:24px;line-height:48px;margin:0 auto 14px;}" +
                        "h1{font-size:19px;font-weight:600;margin:0 0 8px;}p{font-size:13.5px;color:#6E6E73;margin:0;line-height:1.6;}</style></head>" +
                        "<body><div class=\"card\"><div class=\"badge\">&#10003;</div><h1>CodexDock 授权成功</h1><p>账号凭据已安全保存，可以关闭此页面并返回 CodexDock。</p></div>" +
                        "<script>setTimeout(function(){window.close();},1500);</script></body></html>";
                    await WriteHttpResponseAsync(stream, "200 OK", "text/html; charset=utf-8", html).ConfigureAwait(false);
                    return true;
                }

                var failHtml = "<!doctype html><html><head><meta charset=\"utf-8\"><title>CodexDock 登录失败</title></head>" +
                    "<body style=\"font-family:sans-serif;padding:32px;\"><h2>授权未完成</h2><p>" +
                    WebUtility.HtmlEncode(errorText ?? "无效的回调参数") + "</p></body></html>";
                await WriteHttpResponseAsync(stream, "400 Bad Request", "text/html; charset=utf-8", failHtml).ConfigureAwait(false);
                return false;
            }
        }

        private static async Task WriteHttpResponseAsync(NetworkStream stream, string status, string contentType, string body) {
            var bodyBytes = Encoding.UTF8.GetBytes(body ?? "");
            var header = "HTTP/1.1 " + status + "\r\n" +
                "Content-Type: " + contentType + "\r\n" +
                "Content-Length: " + bodyBytes.Length + "\r\n" +
                "Connection: close\r\n\r\n";
            var headerBytes = Encoding.ASCII.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length).ConfigureAwait(false);
            if (bodyBytes.Length > 0)
                await stream.WriteAsync(bodyBytes, 0, bodyBytes.Length).ConfigureAwait(false);
        }

        internal bool TryCompleteFromCallbackUrl(string callbackUrl, out string error) {
            error = null;
            if (String.IsNullOrWhiteSpace(callbackUrl)) {
                error = "请粘贴浏览器地址栏中完整的回调链接。";
                return false;
            }
            var trimmed = callbackUrl.Trim();
            Uri uri;
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out uri)) {
                return TryExtractCode(uri.PathAndQuery, out error);
            }
            if (!trimmed.StartsWith("/", StringComparison.Ordinal) && !trimmed.StartsWith("?", StringComparison.Ordinal))
                trimmed = "/auth/callback?" + trimmed.TrimStart('?');
            return TryExtractCode(trimmed, out error);
        }

        private bool TryExtractCode(string pathAndQuery, out string error) {
            error = null;
            var qIdx = pathAndQuery.IndexOf('?');
            if (qIdx < 0) {
                error = "回调链接缺少查询参数。";
                return false;
            }
            var query = ParseQueryString(pathAndQuery.Substring(qIdx + 1));
            string oauthError;
            if (query.TryGetValue("error", out oauthError) && !String.IsNullOrEmpty(oauthError)) {
                string desc;
                query.TryGetValue("error_description", out desc);
                error = String.IsNullOrWhiteSpace(desc) ? oauthError : desc;
                codeTcs.TrySetException(new UserError("OpenAI 登录失败: " + error));
                return false;
            }

            string returnedState;
            string code;
            if (!query.TryGetValue("state", out returnedState) || returnedState != state) {
                error = "登录状态校验失败 (state 不匹配)，请重新发起添加账号。";
                return false;
            }
            if (!query.TryGetValue("code", out code) || String.IsNullOrWhiteSpace(code)) {
                error = "回调链接中未包含授权码 (code)。";
                return false;
            }

            codeTcs.TrySetResult(code);
            return true;
        }

        internal async Task<Account> WaitForAccountAsync(CancellationToken ct) {
            using (ct.Register(() => codeTcs.TrySetCanceled())) {
                var code = await codeTcs.Task.ConfigureAwait(false);
                return await CodexClient.ExchangeAuthorizationCodeAsync(code, RedirectUri, verifier, ct).ConfigureAwait(false);
            }
        }

        private static Dictionary<string, string> ParseQueryString(string query) {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in query.Split('&')) {
                if (String.IsNullOrEmpty(part)) continue;
                var eq = part.IndexOf('=');
                if (eq < 0) dict[Uri.UnescapeDataString(part.Replace('+', ' '))] = "";
                else {
                    var k = Uri.UnescapeDataString(part.Substring(0, eq).Replace('+', ' '));
                    var v = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
                    dict[k] = v;
                }
            }
            return dict;
        }

        private static string RandomBase64Url(int byteCount) {
            var bytes = new byte[byteCount];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Base64Url(bytes);
        }

        private static string Base64Url(byte[] bytes) {
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        public void Dispose() {
            disposed = true;
            foreach (var listener in listeners) {
                try { listener.Stop(); } catch {}
            }
            listeners.Clear();
            codeTcs.TrySetCanceled();
        }
    }

    internal static class CodexClient {
        private const string DesktopAppId = "OpenAI.Codex_2p2nqsd0c76g0!App";
        private const string OAuthClientId = "app_EMoamEEZ73f0CkXaXp7hrann";
        private const string TokenEndpoint = "https://auth.openai.com/oauth/token";
        private const string UsageEndpoint = "https://chatgpt.com/backend-api/wham/usage";
        private const string ResetCreditsEndpoint = "https://chatgpt.com/backend-api/wham/rate-limit-reset-credits";
        private static readonly HttpClient Http = CreateHttpClient();
        private static string cachedCliPath;
        private static bool cliSearched;

        private static HttpClient CreateHttpClient() {
            try {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;
            } catch {}
            var handler = new HttpClientHandler {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(16) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CodexDock-Windows/1.0");
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return client;
        }

        internal static string PowerShellPath {
            get { return Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"); }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private static string TryGetProcessPath(Process process) {
            if (process == null) return null;
            try {
                var h = OpenProcess(0x1000u, false, process.Id);
                if (h != IntPtr.Zero) {
                    try {
                        var sb = new StringBuilder(1024);
                        var cap = sb.Capacity;
                        if (QueryFullProcessImageName(h, 0, sb, ref cap))
                            return sb.ToString();
                    } finally {
                        CloseHandle(h);
                    }
                }
            } catch {}
            try { return process.MainModule.FileName; }
            catch { return null; }
        }

        internal static Process[] Running() {
            int sessionId;
            int selfId;
            using (var self = Process.GetCurrentProcess()) {
                sessionId = self.SessionId;
                selfId = self.Id;
            }
            var running = new List<Process>();
            foreach (var name in new[] { "codex", "codex-app-server", "ChatGPT" }) {
                foreach (var process in Process.GetProcessesByName(name)) {
                    try {
                        if (process.Id == selfId || process.HasExited || process.SessionId != sessionId) {
                            process.Dispose();
                            continue;
                        }
                        var path = TryGetProcessPath(process);
                        if (name == "ChatGPT" && !IsCodexPackage(path)) {
                            process.Dispose();
                            continue;
                        }
                        running.Add(process);
                    } catch {
                        process.Dispose();
                    }
                }
            }
            return running.ToArray();
        }

        internal static Process[] RunningDesktop() {
            var all = Running();
            var desktop = new List<Process>();
            foreach (var p in all) {
                var path = TryGetProcessPath(p);
                if (IsCodexPackage(path)) {
                    desktop.Add(p);
                } else {
                    p.Dispose();
                }
            }
            return desktop.ToArray();
        }

        internal static bool IsDesktopRunning() {
            var processes = RunningDesktop();
            try {
                return processes.Length > 0;
            } finally {
                foreach (var p in processes) p.Dispose();
            }
        }

        private static bool IsCodexPackage(string path) {
            return !String.IsNullOrEmpty(path) &&
                path.IndexOf(@"\WindowsApps\OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static void EnsureDesktopIdle() {
            var processes = RunningDesktop();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var process in processes) {
                try { names.Add(process.ProcessName); } catch {}
                process.Dispose();
            }
            if (processes.Length != 0) {
                var detail = names.Count > 0 ? "（检测到进程: " + String.Join(", ", names.ToArray()) + "）" : "";
                throw new UserError("Codex 桌面版仍在运行" + detail + "，正在重试退出。");
            }
        }

        internal static void EnsureIdle() {
            EnsureDesktopIdle();
        }

        internal static bool CloseDesktop() {
            var processes = RunningDesktop();
            if (processes.Length == 0) return false;

            var closing = new List<Process>();
            try {
                foreach (var process in processes) {
                    var exe = TryGetProcessPath(process);
                    if (!String.IsNullOrEmpty(exe) &&
                        Path.GetFileName(Path.GetDirectoryName(exe)).Equals("resources", StringComparison.OrdinalIgnoreCase))
                        continue;
                    try {
                        if (process.MainWindowHandle != IntPtr.Zero && process.CloseMainWindow())
                            closing.Add(process);
                    } catch {}
                }

                // Wait briefly for graceful Electron shutdown so state flushes cleanly.
                var timer = Stopwatch.StartNew();
                foreach (var process in closing) {
                    try {
                        var rem = Math.Max(0, 2500 - (int)timer.ElapsedMilliseconds);
                        if (rem > 0) process.WaitForExit(rem);
                    } catch {}
                }
            } finally {
                foreach (var process in processes) process.Dispose();
            }

            // Force-close remaining packaged Codex host / tray / bundled helper processes (like macOS terminate).
            var lingering = RunningDesktop();
            try {
                foreach (var p in lingering) {
                    try {
                        if (!p.HasExited) {
                            p.Kill();
                            p.WaitForExit(2000);
                        }
                    } catch {}
                }
            } finally {
                foreach (var p in lingering) p.Dispose();
            }

            for (var attempt = 0; attempt < 12; attempt++) {
                var left = RunningDesktop();
                var count = left.Length;
                foreach (var p in left) p.Dispose();
                if (count == 0) return true;
                Thread.Sleep(150);
            }

            EnsureDesktopIdle();
            return true;
        }

        [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationActivationManager {
            [PreserveSig]
            int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId,
                [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out uint processId);
        }

        internal static void OpenDesktop() {
            var type = Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"));
            var activation = (IApplicationActivationManager)Activator.CreateInstance(type);
            try {
                uint processId;
                if (activation.ActivateApplication(DesktopAppId, null, 0, out processId) < 0)
                    throw new UserError("无法启动 Microsoft Store 版 Codex。请确认已安装 Codex 桌面版或从开始菜单打开。");
            } finally { Marshal.ReleaseComObject(activation); }
        }

        internal static async Task<Account> ExchangeAuthorizationCodeAsync(string code, string redirectUri, string codeVerifier, CancellationToken ct) {
            var form = new FormUrlEncodedContent(new[] {
                new KeyValuePair<string, string>("grant_type", "authorization_code"),
                new KeyValuePair<string, string>("client_id", OAuthClientId),
                new KeyValuePair<string, string>("code", code),
                new KeyValuePair<string, string>("redirect_uri", redirectUri),
                new KeyValuePair<string, string>("code_verifier", codeVerifier)
            });
            using (var resp = await Http.PostAsync(TokenEndpoint, form, ct).ConfigureAwait(false)) {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) {
                    var errMsg = TryReadOAuthError(body) ?? ("HTTP " + (int)resp.StatusCode);
                    throw new UserError("交换登录令牌失败: " + errMsg);
                }
                var map = Json.Read(body);
                var idToken = Json.String(map, "id_token");
                var accessToken = Json.String(map, "access_token");
                var refreshToken = Json.String(map, "refresh_token");
                if (String.IsNullOrWhiteSpace(idToken) || String.IsNullOrWhiteSpace(accessToken) ||
                    String.IsNullOrWhiteSpace(refreshToken))
                    throw new UserError("OpenAI 返回的登录凭据不完整。");
                return Account.FromOAuthTokens(idToken, accessToken, refreshToken);
            }
        }

        private static async Task<Account> RefreshAccountTokensAsync(Account account, CancellationToken ct) {
            var form = new FormUrlEncodedContent(new[] {
                new KeyValuePair<string, string>("grant_type", "refresh_token"),
                new KeyValuePair<string, string>("client_id", OAuthClientId),
                new KeyValuePair<string, string>("refresh_token", account.RefreshToken)
            });
            using (var resp = await Http.PostAsync(TokenEndpoint, form, ct).ConfigureAwait(false)) {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) {
                    if (resp.StatusCode == HttpStatusCode.BadRequest || resp.StatusCode == HttpStatusCode.Unauthorized)
                        throw new AuthExpiredException("登录授权已过期，请重新登录。");
                    throw new HttpRequestException("Token refresh HTTP " + (int)resp.StatusCode);
                }
                var map = Json.Read(body);
                var newAccess = Json.String(map, "access_token");
                if (String.IsNullOrWhiteSpace(newAccess))
                    throw new AuthExpiredException("刷新令牌未返回新的 access_token。");
                var newRefresh = Json.String(map, "refresh_token");
                var newId = Json.String(map, "id_token");
                return account.WithUpdatedTokens(newAccess, newRefresh, newId);
            }
        }

        internal static async Task<QuotaFetchResult> FetchQuotaAsync(Account account, AccountStore store, CancellationToken ct) {
            var current = account;
            var refreshed = false;
            Exception directError = null;

            try {
                if (current.AccessExpiresAtUtc.HasValue && current.AccessExpiresAtUtc.Value <= DateTime.UtcNow.AddMinutes(1)) {
                    current = await RefreshAccountTokensAsync(current, ct).ConfigureAwait(false);
                    refreshed = true;
                    PersistRefreshed(store, account, current);
                }

                var quota = await RequestWhamUsageAsync(current, ct).ConfigureAwait(false);
                if (quota == null && !refreshed) {
                    // 401 Unauthorized -> refresh once and retry
                    current = await RefreshAccountTokensAsync(current, ct).ConfigureAwait(false);
                    refreshed = true;
                    PersistRefreshed(store, account, current);
                    quota = await RequestWhamUsageAsync(current, ct).ConfigureAwait(false);
                }

                if (quota != null) {
                    return new QuotaFetchResult {
                        UpdatedAccount = current,
                        Quota = quota,
                        TokenRefreshed = refreshed
                    };
                }

                return new QuotaFetchResult {
                    UpdatedAccount = current,
                    Quota = ExpiredQuota(current, "登录授权已过期，请重新登录该账号。"),
                    TokenRefreshed = refreshed
                };
            } catch (AuthExpiredException expired) {
                return new QuotaFetchResult {
                    UpdatedAccount = current,
                    Quota = ExpiredQuota(current, expired.Message),
                    TokenRefreshed = refreshed
                };
            } catch (Exception err) {
                directError = err;
            }

            // Optional fallback to local Codex CLI app-server if available
            var cli = TryResolveCli();
            if (!String.IsNullOrEmpty(cli)) {
                try {
                    var cliQuota = await Task.Run(() => QuotaViaCli(cli, current), ct).ConfigureAwait(false);
                    return new QuotaFetchResult {
                        UpdatedAccount = current,
                        Quota = cliQuota,
                        TokenRefreshed = refreshed
                    };
                } catch {}
            }

            var message = directError is UserError
                ? directError.Message
                : "网络连接失败 (" + (directError != null ? directError.Message : "未知错误") + ")";
            return new QuotaFetchResult {
                UpdatedAccount = current,
                Quota = new AccountQuota {
                    PlanType = current.PlanType,
                    FetchedAtUtc = DateTime.UtcNow,
                    Source = "error",
                    ErrorMessage = message
                },
                TokenRefreshed = refreshed
            };
        }

        private static void PersistRefreshed(AccountStore store, Account original, Account updated) {
            if (store == null) return;
            try {
                store.Save(updated);
                store.TrySyncActiveAuthIfMatch(original, updated);
            } catch {
                // Keep in-memory updated token even if disk save encounters contention.
            }
        }

        private static AccountQuota ExpiredQuota(Account account, string message) {
            return new AccountQuota {
                PlanType = account.PlanType,
                FetchedAtUtc = DateTime.UtcNow,
                Source = "error",
                AuthExpired = true,
                ErrorMessage = message
            };
        }

        private static async Task<AccountQuota> RequestWhamUsageAsync(Account account, CancellationToken ct) {
            using (var req = new HttpRequestMessage(HttpMethod.Get, UsageEndpoint)) {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.AccessToken);
                if (!String.IsNullOrWhiteSpace(account.Workspace))
                    req.Headers.TryAddWithoutValidation("ChatGPT-Account-Id", account.Workspace);

                using (var resp = await Http.SendAsync(req, ct).ConfigureAwait(false)) {
                    if (resp.StatusCode == HttpStatusCode.Unauthorized)
                        return null;
                    var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode) {
                        if ((int)resp.StatusCode == 403 && body.IndexOf("token", StringComparison.OrdinalIgnoreCase) >= 0)
                            return null;
                        throw new UserError("查询额度失败 (HTTP " + (int)resp.StatusCode + ")");
                    }
                    return ParseWhamUsage(body, account.PlanType);
                }
            }
        }

        internal static AccountQuota ParseWhamUsage(string jsonBody, string fallbackPlan) {
            var root = Json.Read(jsonBody);
            var quota = new AccountQuota {
                PlanType = Account.NormalizePlan(Json.String(root, "plan_type") ?? fallbackPlan),
                FetchedAtUtc = DateTime.UtcNow,
                Source = "live"
            };

            var rateLimit = Json.Map(root, "rate_limit");
            if (rateLimit != null) {
                quota.Allowed = Json.Bool(rateLimit, "allowed") ?? true;
                quota.LimitReached = Json.Bool(rateLimit, "limit_reached") ?? false;
                AddWindowIfPresent(quota.Windows, Json.Map(rateLimit, "primary_window"), "primary", null);
                AddWindowIfPresent(quota.Windows, Json.Map(rateLimit, "secondary_window"), "secondary", null);
            }

            var codeReview = Json.Map(root, "code_review_rate_limit");
            if (codeReview != null) {
                AddWindowIfPresent(quota.ExtraWindows, Json.Map(codeReview, "primary_window"), "code_review", "代码审查");
            }

            var additional = Json.Array(root, "additional_rate_limits");
            if (additional != null) {
                foreach (var item in additional) {
                    var map = item as Dictionary<string, object>;
                    if (map == null) continue;
                    var title = Json.String(map, "title") ?? Json.String(map, "limit_name") ?? Json.String(map, "id") ?? "附加额度";
                    var inner = Json.Map(map, "rate_limit") ?? map;
                    AddWindowIfPresent(quota.ExtraWindows, Json.Map(inner, "primary_window"), "extra", title);
                }
            }

            var credits = Json.Map(root, "credits");
            if (credits != null) {
                var balObj = Json.Value(credits, "balance");
                quota.Credits = new CreditsInfo {
                    HasCredits = Json.Bool(credits, "has_credits") ?? false,
                    Unlimited = Json.Bool(credits, "unlimited") ?? false,
                    OverageLimitReached = Json.Bool(credits, "overage_limit_reached") ?? false,
                    Balance = balObj == null ? "" : Convert.ToString(balObj, CultureInfo.InvariantCulture)
                };
            }

            var resetCredits = Json.Map(root, "rate_limit_reset_credits");
            if (resetCredits != null) {
                quota.ResetCards = Json.Int(resetCredits, "available_count");
            }

            return quota;
        }

        internal static async Task<List<ResetCreditRecord>> FetchResetCreditsAsync(Account account, CancellationToken ct) {
            if (account == null || String.IsNullOrEmpty(account.AccessToken)) return null;
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct)) {
                cts.CancelAfter(TimeSpan.FromSeconds(6));
                using (var req = new HttpRequestMessage(HttpMethod.Get, ResetCreditsEndpoint)) {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.AccessToken);
                    if (!String.IsNullOrWhiteSpace(account.Workspace))
                        req.Headers.TryAddWithoutValidation("ChatGPT-Account-Id", account.Workspace);

                    using (var resp = await Http.SendAsync(req, cts.Token).ConfigureAwait(false)) {
                        if (!resp.IsSuccessStatusCode) return null;
                        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var root = Json.Read(body);
                        var arr = Json.Array(root, "credits");
                        if (arr == null) return null;

                        var list = new List<ResetCreditRecord>();
                        foreach (var item in arr) {
                            var cm = item as Dictionary<string, object>;
                            if (cm == null) continue;
                            var rawId = Json.String(cm, "id");
                            if (String.IsNullOrEmpty(rawId)) continue;
                            var usedObj = Json.Value(cm, "redeemed_at") ?? Json.Value(cm, "used_at");
                            list.Add(new ResetCreditRecord {
                                Id = HashCreditId(rawId),
                                GrantedAtUnix = ParseUnixSeconds(Json.Value(cm, "granted_at")),
                                ExpiresAtUnix = ParseUnixSeconds(Json.Value(cm, "expires_at")),
                                UsedAtUnix = ParseUnixSeconds(usedObj),
                                Status = Json.String(cm, "status") ?? ""
                            });
                        }
                        return list;
                    }
                }
            }
        }

        private static string HashCreditId(string rawId) {
            using (var sha = SHA256.Create()) {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(rawId));
                return Convert.ToBase64String(hash).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            }
        }

        private static long ParseUnixSeconds(object value) {
            if (value == null) return 0;
            var s = value as string;
            if (!String.IsNullOrWhiteSpace(s)) {
                double num;
                if (Double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out num) && num > 0)
                    return num < 100000000000.0 ? (long)Math.Round(num) : (long)Math.Round(num / 1000.0);
                DateTimeOffset dto;
                if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out dto))
                    return dto.ToUnixTimeSeconds();
                return 0;
            }
            try {
                var d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (d <= 0) return 0;
                return d < 100000000000.0 ? (long)Math.Round(d) : (long)Math.Round(d / 1000.0);
            } catch {
                return 0;
            }
        }

        private static void AddWindowIfPresent(List<QuotaWindow> target, Dictionary<string, object> windowMap, string kind, string customTitle) {
            if (windowMap == null) return;
            var used = Json.Double(windowMap, "used_percent");
            if (!used.HasValue) return;
            var secs = Json.Int(windowMap, "limit_window_seconds") ?? 0;
            var mins = secs > 0 ? secs / 60 : (Json.Int(windowMap, "windowDurationMins") ?? 0);
            var resetAt = Json.Long(windowMap, "reset_at") ?? 0;
            if (resetAt <= 0) {
                var afterSecs = Json.Long(windowMap, "reset_after_seconds") ?? 0;
                if (afterSecs > 0)
                    resetAt = (long)(DateTime.UtcNow.AddSeconds(afterSecs) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            }
            var duration = !String.IsNullOrEmpty(customTitle)
                ? customTitle
                : (mins == 300 ? "5 小时窗口" : mins == 10080 ? "每周窗口" : mins == 1440 ? "24 小时窗口" : mins > 0 ? mins + " 分钟" : "额度窗口");

            target.Add(new QuotaWindow {
                Kind = kind,
                Duration = duration,
                UsedPercent = Math.Min(100.0, Math.Max(0.0, used.Value)),
                WindowMinutes = mins,
                ResetAtUnix = resetAt
            });
        }

        private static AccountQuota QuotaViaCli(string executable, Account account) {
            return WithIsolatedHome(true, home => {
                using (var process = StartCli(executable, home, "app-server --listen stdio://", true)) {
                    var timer = Stopwatch.StartNew();
                    try {
                        CallCli(process, timer, 1, "initialize", new {
                            clientInfo = new { name = "windows_codex_dock", title = "CodexDock Windows", version = "1.0.0" },
                            capabilities = new { experimentalApi = true }
                        });
                        process.StandardInput.WriteLine(Json.Write(new { method = "initialized" }));
                        var login = CallCli(process, timer, 2, "account/login/start", new {
                            type = "chatgptAuthTokens", accessToken = account.AccessToken, chatgptAccountId = account.Workspace
                        });
                        if (Json.String(login, "type") != "chatgptAuthTokens")
                            throw new UserError("Codex 未接受该账号的登录。");
                        var result = CallCli(process, timer, 3, "account/rateLimits/read", null);
                        return ParseAppServerQuota(result, account.PlanType);
                    } finally { Stop(process); }
                }
            });
        }

        private static AccountQuota ParseAppServerQuota(Dictionary<string, object> result, string fallbackPlan) {
            var limits = Json.Map(Json.Map(result, "rateLimitsByLimitId"), "codex") ?? Json.Map(result, "rateLimits");
            var quota = new AccountQuota {
                PlanType = fallbackPlan,
                FetchedAtUtc = DateTime.UtcNow,
                Source = "cli"
            };
            foreach (var name in new[] { "primary", "secondary" }) {
                var w = Json.Map(limits, name);
                var used = Json.Double(w, "usedPercent");
                if (!used.HasValue) continue;
                var mins = Json.Int(w, "windowDurationMins") ?? 0;
                var reset = Json.Long(w, "resetsAt") ?? 0;
                var duration = mins == 300 ? "5 小时窗口" : mins == 10080 ? "每周窗口" : mins > 0 ? mins + " 分钟" : "额度窗口";
                quota.Windows.Add(new QuotaWindow {
                    Kind = name,
                    Duration = duration,
                    UsedPercent = Math.Min(100.0, Math.Max(0.0, used.Value)),
                    WindowMinutes = mins,
                    ResetAtUnix = reset
                });
            }
            return quota;
        }

        private static Dictionary<string, object> CallCli(Process process, Stopwatch timer, int id, string method, object parameters) {
            var request = new Dictionary<string, object> { { "id", id }, { "method", method } };
            if (parameters != null) request["params"] = parameters;
            process.StandardInput.WriteLine(Json.Write(request));
            while (timer.ElapsedMilliseconds < 15000) {
                var read = process.StandardOutput.ReadLineAsync();
                if (!read.Wait(Math.Max(1, 15000 - (int)timer.ElapsedMilliseconds)) || read.Result == null) break;
                var message = Json.Read(read.Result);
                var received = Json.Value(message, "id");
                if (received is int && (int)received == id && Json.String(message, "method") == null) {
                    var result = Json.Map(message, "result");
                    if (result != null) return result;
                    throw new UserError("Codex CLI 未返回额度数据。");
                }
                if (received != null && Json.String(message, "method") == "account/chatgptAuthTokens/refresh") {
                    process.StandardInput.WriteLine(Json.Write(new {
                        id = received, error = new { code = -32000, message = "Sign in again" }
                    }));
                }
            }
            throw new UserError("Codex App Server 响应超时。");
        }

        private static T WithIsolatedHome<T>(bool ephemeral, Func<string, T> action) {
            var home = Path.Combine(Path.GetTempPath(), "CodexDock-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(home);
            try {
                if (ephemeral) File.WriteAllText(Path.Combine(home, "config.toml"), "cli_auth_credentials_store = \"ephemeral\"\n");
                return action(home);
            } finally {
                try { Directory.Delete(home, true); } catch {}
            }
        }

        private static Process StartCli(string executable, string home, string arguments, bool interactivePipe) {
            if (Path.GetExtension(executable).Equals(".cmd", StringComparison.OrdinalIgnoreCase)) {
                var entry = Path.Combine(Path.GetDirectoryName(executable), "node_modules", "@openai", "codex", "bin", "codex.js");
                if (!File.Exists(entry)) throw new UserError("无法启动 npm 版 Codex CLI。");
                executable = "node.exe";
                arguments = "\"" + entry + "\" " + arguments;
            }
            var info = new ProcessStartInfo(executable, arguments) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = interactivePipe,
                RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8,
                WorkingDirectory = home
            };
            info.EnvironmentVariables["CODEX_HOME"] = home;
            foreach (var name in new[] { "CODEX_ACCESS_TOKEN", "OPENAI_API_KEY", "CODEX_API_KEY", "CODEX_INTERNAL_ORIGINATOR_OVERRIDE" })
                info.EnvironmentVariables.Remove(name);
            var process = Process.Start(info);
            process.BeginErrorReadLine();
            if (!interactivePipe) process.BeginOutputReadLine();
            return process;
        }

        internal static string TryResolveCli() {
            if (cliSearched) return cachedCliPath;
            cliSearched = true;

            // 1. Common direct file locations (fast, zero process spawn)
            var candidates = new List<string>();
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            candidates.Add(Path.Combine(appData, "npm", "codex.cmd"));
            candidates.Add(Path.Combine(userProfile, ".bun", "bin", "codex.exe"));
            candidates.Add(Path.Combine(localAppData, "Programs", "Codex", "codex.exe"));

            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var dir in pathEnv.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) {
                var clean = dir.Trim().Trim('"');
                if (String.IsNullOrEmpty(clean)) continue;
                candidates.Add(Path.Combine(clean, "codex.exe"));
                candidates.Add(Path.Combine(clean, "codex.cmd"));
            }

            foreach (var c in candidates) {
                try {
                    if (File.Exists(c)) {
                        cachedCliPath = c;
                        return cachedCliPath;
                    }
                } catch {}
            }

            // 2. Microsoft Store OpenAI.Codex package (contains app\resources\codex.exe)
            try {
                var script = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; " +
                    "$p = Get-AppxPackage OpenAI.Codex -ErrorAction SilentlyContinue | Select-Object -First 1; " +
                    "if ($p) { Join-Path $p.InstallLocation 'app\\resources\\codex.exe' }";
                var info = new ProcessStartInfo(PowerShellPath, "-NoLogo -NoProfile -NonInteractive -EncodedCommand " +
                    Convert.ToBase64String(Encoding.Unicode.GetBytes(script))) {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                    StandardOutputEncoding = Encoding.UTF8, RedirectStandardError = true
                };
                using (var proc = Process.Start(info)) {
                    var outTask = proc.StandardOutput.ReadToEndAsync();
                    proc.BeginErrorReadLine();
                    if (proc.WaitForExit(4500)) {
                        var found = outTask.Result.Trim();
                        if (!String.IsNullOrWhiteSpace(found) && File.Exists(found)) {
                            cachedCliPath = found;
                            return cachedCliPath;
                        }
                    } else {
                        Stop(proc);
                    }
                }
            } catch {}

            return null;
        }

        private static string TryReadOAuthError(string body) {
            try {
                var map = Json.Read(body);
                return Json.String(map, "error_description") ?? Json.String(map, "error");
            } catch {
                return null;
            }
        }

        private static void Stop(Process process) {
            if (!process.HasExited) {
                try { process.Kill(); } catch (InvalidOperationException) {}
                process.WaitForExit(2000);
            }
        }

        private sealed class AuthExpiredException : Exception {
            internal AuthExpiredException(string message) : base(message) {}
        }
    }

    internal sealed class UpdateCheckResult {
        internal bool Success;
        internal bool NoReleasesYet;
        internal bool HasUpdate;
        internal string LatestVersion;
        internal string ReleaseUrl;
        internal string ErrorMessage;
    }

    internal static class StartupManager {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "CodexDock";

        internal static bool IsEnabled() {
            try {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false)) {
                    if (key == null) return false;
                    var val = key.GetValue(ValueName) as string;
                    return !String.IsNullOrWhiteSpace(val);
                }
            } catch {
                return false;
            }
        }

        internal static void SetEnabled(bool enabled, string exePath) {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true) ?? Registry.CurrentUser.CreateSubKey(RunKeyPath)) {
                if (enabled) key.SetValue(ValueName, "\"" + exePath + "\" --minimized");
                else if (key.GetValue(ValueName) != null) key.DeleteValue(ValueName, false);
            }
        }
    }

    internal static class GithubUpdater {
        internal static string NormalizeRepoUrl(string input) {
            if (String.IsNullOrWhiteSpace(input)) return "";
            var s = input.Trim().TrimEnd('/');
            if (s.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) {
                if (s.StartsWith("github.com/", StringComparison.OrdinalIgnoreCase)) s = "https://" + s;
                else if (s.IndexOf('/') > 0 && s.IndexOf('.') < 0) s = "https://github.com/" + s;
                else s = "https://" + s;
            }
            return s;
        }

        internal static bool TryParseOwnerRepo(string repoUrl, out string owner, out string repo) {
            owner = null;
            repo = null;
            try {
                var normalized = NormalizeRepoUrl(repoUrl);
                if (String.IsNullOrEmpty(normalized)) return false;
                var uri = new Uri(normalized);
                if (!uri.Host.EndsWith("github.com", StringComparison.OrdinalIgnoreCase)) return false;
                var segs = uri.AbsolutePath.Trim('/').Split('/');
                if (segs.Length < 2) return false;
                owner = segs[0];
                repo = segs[1];
                return !String.IsNullOrWhiteSpace(owner) && !String.IsNullOrWhiteSpace(repo);
            } catch {
                return false;
            }
        }

        internal static async Task<UpdateCheckResult> CheckLatestAsync(string repoUrl, CancellationToken ct) {
            string owner, repo;
            if (!TryParseOwnerRepo(repoUrl, out owner, out repo)) {
                return new UpdateCheckResult { ErrorMessage = "Invalid GitHub URL" };
            }
            var baseHtml = "https://github.com/" + owner + "/" + repo;
            try {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) }) {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("CodexDock/" + AppMeta.Version);
                    http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

                    var relUrl = "https://api.github.com/repos/" + owner + "/" + repo + "/releases/latest";
                    using (var resp = await http.GetAsync(relUrl, ct).ConfigureAwait(false)) {
                        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (resp.StatusCode == HttpStatusCode.NotFound) {
                            // Fall back to tags if no formal GitHub Release exists yet
                            using (var tresp = await http.GetAsync("https://api.github.com/repos/" + owner + "/" + repo + "/tags?per_page=1", ct).ConfigureAwait(false)) {
                                var tbody = await tresp.Content.ReadAsStringAsync().ConfigureAwait(false);
                                if (tresp.IsSuccessStatusCode) {
                                    var wrap = Json.Read("{\"items\":" + tbody + "}");
                                    var arr = Json.Array(wrap, "items");
                                    if (arr != null && arr.Length > 0) {
                                        var tm = arr[0] as Dictionary<string, object>;
                                        var tag = Json.String(tm, "name") ?? "";
                                        return EvaluateTag(tag, baseHtml + "/releases");
                                    }
                                }
                            }
                            return new UpdateCheckResult { Success = true, NoReleasesYet = true, ReleaseUrl = baseHtml };
                        }
                        if (!resp.IsSuccessStatusCode) {
                            return new UpdateCheckResult { ErrorMessage = "HTTP " + (int)resp.StatusCode };
                        }
                        var map = Json.Read(body);
                        var tagName = Json.String(map, "tag_name") ?? Json.String(map, "name") ?? "";
                        var htmlUrl = Json.String(map, "html_url") ?? (baseHtml + "/releases");
                        return EvaluateTag(tagName, htmlUrl);
                    }
                }
            } catch (Exception ex) {
                return new UpdateCheckResult { ErrorMessage = ex.Message };
            }
        }

        private static UpdateCheckResult EvaluateTag(string tag, string url) {
            if (String.IsNullOrWhiteSpace(tag)) {
                return new UpdateCheckResult { Success = true, NoReleasesYet = true, ReleaseUrl = url };
            }
            var cleanRemote = tag.Trim().TrimStart('v', 'V').Split('-')[0];
            var hasUpd = IsNewerVersion(cleanRemote, AppMeta.Version);
            return new UpdateCheckResult {
                Success = true,
                HasUpdate = hasUpd,
                LatestVersion = cleanRemote,
                ReleaseUrl = url
            };
        }

        internal static bool IsNewerVersion(string candidate, string baseline) {
            if (String.IsNullOrWhiteSpace(candidate) || String.IsNullOrWhiteSpace(baseline)) return false;
            var cleanCand = candidate.Trim().TrimStart('v', 'V').Split('-')[0];
            var cleanBase = baseline.Trim().TrimStart('v', 'V').Split('-')[0];
            var c = ParseVersion(cleanCand);
            var b = ParseVersion(cleanBase);
            if (c != null && b != null) return c > b;
            return !String.Equals(cleanCand, cleanBase, StringComparison.OrdinalIgnoreCase);
        }

        private static Version ParseVersion(string s) {
            if (String.IsNullOrWhiteSpace(s)) return null;
            var parts = s.Split('.');
            if (parts.Length == 2) s = s + ".0";
            else if (parts.Length == 1) s = s + ".0.0";
            Version v;
            return Version.TryParse(s, out v) ? v : null;
        }
    }
}
