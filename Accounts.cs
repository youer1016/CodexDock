using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CodexDock {
    internal sealed class Account {
        internal byte[] Data;
        internal string Key;
        internal string Subject;
        internal string Workspace;
        internal string Email;
        internal string DisplayName;
        internal string PlanType;
        internal string AccessToken;
        internal string RefreshToken;
        internal string IdToken;
        internal string LastRefresh;
        internal DateTime? AccessExpiresAtUtc;

        internal string ShortWorkspace {
            get {
                if (String.IsNullOrEmpty(Workspace)) return "";
                return Workspace.Substring(0, Math.Min(8, Workspace.Length));
            }
        }

        internal string Label {
            get { return Email + "  ·  " + ShortWorkspace; }
        }

        internal static Account Parse(byte[] data) {
            try {
                var rawText = Encoding.UTF8.GetString(data).TrimStart('\uFEFF');
                var root = Json.Read(rawText);
                var mode = Json.String(root, "auth_mode");
                if (mode != null && mode != "chatgpt") throw new FormatException();
                var tokens = Json.Map(root, "tokens");
                var idToken = Json.String(tokens, "id_token");
                var accessToken = Json.String(tokens, "access_token");
                var refreshToken = Json.String(tokens, "refresh_token");
                if (String.IsNullOrWhiteSpace(idToken) || String.IsNullOrWhiteSpace(accessToken) ||
                    String.IsNullOrWhiteSpace(refreshToken))
                    throw new FormatException();

                var claims = DecodeJwtClaims(idToken);
                var profileClaims = Json.Map(claims, "https://api.openai.com/profile");
                var authClaims = Json.Map(claims, "https://api.openai.com/auth");

                var subject = Json.String(claims, "sub");
                var email = Json.String(claims, "email") ?? Json.String(profileClaims, "email");
                var displayName = Json.String(claims, "name");
                var workspace = Json.String(tokens, "account_id") ?? Json.String(authClaims, "chatgpt_account_id");
                var planType = Json.String(authClaims, "chatgpt_plan_type");

                if (String.IsNullOrWhiteSpace(subject) || String.IsNullOrWhiteSpace(workspace))
                    throw new FormatException();

                DateTime? accessExp = TryReadJwtExpiryUtc(accessToken) ?? TryReadJwtExpiryUtc(idToken);

                using (var hash = SHA256.Create()) {
                    var keyBytes = hash.ComputeHash(Encoding.UTF8.GetBytes(subject + "\n" + workspace));
                    var key = BitConverter.ToString(keyBytes).Replace("-", "");
                    return new Account {
                        Data = data,
                        Key = key,
                        Subject = subject,
                        Workspace = workspace,
                        Email = String.IsNullOrWhiteSpace(email) ? "ChatGPT" : email,
                        DisplayName = displayName ?? "",
                        PlanType = NormalizePlan(planType),
                        AccessToken = accessToken,
                        RefreshToken = refreshToken,
                        IdToken = idToken,
                        LastRefresh = Json.String(root, "last_refresh") ?? "",
                        AccessExpiresAtUtc = accessExp
                    };
                }
            } catch (Exception error) {
                if (!(error is ArgumentException || error is FormatException ||
                      error is InvalidOperationException || error is NullReferenceException ||
                      error is IndexOutOfRangeException))
                    throw;
                throw new UserError("找不到可用的 ChatGPT 文件登录。请先登录 Codex 或直接点击「添加账号」。");
            }
        }

        internal static Account FromOAuthTokens(string idToken, string accessToken, string refreshToken) {
            var claims = DecodeJwtClaims(idToken);
            var authClaims = Json.Map(claims, "https://api.openai.com/auth");
            var accountId = Json.String(authClaims, "chatgpt_account_id");
            if (String.IsNullOrWhiteSpace(accountId)) {
                var accessClaims = TryDecodeJwtClaims(accessToken);
                var accessAuth = Json.Map(accessClaims, "https://api.openai.com/auth");
                accountId = Json.String(accessAuth, "chatgpt_account_id");
            }
            if (String.IsNullOrWhiteSpace(accountId))
                throw new UserError("登录成功但未获取到 ChatGPT 工作区 ID (account_id)。");

            var tokens = new Dictionary<string, object>();
            tokens["id_token"] = idToken;
            tokens["access_token"] = accessToken;
            tokens["refresh_token"] = refreshToken;
            tokens["account_id"] = accountId;

            var doc = new Dictionary<string, object>();
            doc["auth_mode"] = "chatgpt";
            doc["OPENAI_API_KEY"] = null;
            doc["tokens"] = tokens;
            doc["last_refresh"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture);

            return Parse(Encoding.UTF8.GetBytes(Json.Write(doc)));
        }

        internal Account WithUpdatedTokens(string newAccessToken, string newRefreshToken, string newIdToken) {
            var rawText = Encoding.UTF8.GetString(Data).TrimStart('\uFEFF');
            var root = Json.Read(rawText) ?? new Dictionary<string, object>();
            var tokens = Json.Map(root, "tokens") ?? new Dictionary<string, object>();
            if (!String.IsNullOrWhiteSpace(newAccessToken)) tokens["access_token"] = newAccessToken;
            if (!String.IsNullOrWhiteSpace(newRefreshToken)) tokens["refresh_token"] = newRefreshToken;
            if (!String.IsNullOrWhiteSpace(newIdToken)) tokens["id_token"] = newIdToken;
            root["tokens"] = tokens;
            root["last_refresh"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture);
            return Parse(Encoding.UTF8.GetBytes(Json.Write(root)));
        }

        internal static string NormalizePlan(string raw) {
            if (String.IsNullOrWhiteSpace(raw)) return "";
            return raw.Trim().ToLowerInvariant();
        }

        internal static Dictionary<string, object> DecodeJwtClaims(string jwt) {
            var parts = jwt.Split('.');
            if (parts.Length < 2) throw new FormatException();
            var segment = parts[1].Replace('-', '+').Replace('_', '/');
            segment = segment.PadRight((segment.Length + 3) / 4 * 4, '=');
            return Json.Read(Encoding.UTF8.GetString(Convert.FromBase64String(segment)));
        }

        internal static Dictionary<string, object> TryDecodeJwtClaims(string jwt) {
            try {
                if (String.IsNullOrWhiteSpace(jwt)) return null;
                return DecodeJwtClaims(jwt);
            } catch {
                return null;
            }
        }

        private static DateTime? TryReadJwtExpiryUtc(string jwt) {
            var claims = TryDecodeJwtClaims(jwt);
            if (claims == null) return null;
            var exp = Json.Long(claims, "exp");
            if (!exp.HasValue || exp.Value <= 0) return null;
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(exp.Value);
        }
    }

    internal sealed class QuotaWindow {
        internal string Kind;
        internal string Duration;
        internal double UsedPercent;
        internal int WindowMinutes;
        internal long ResetAtUnix;

        internal double RemainingPercent {
            get { return Math.Min(100.0, Math.Max(0.0, 100.0 - UsedPercent)); }
        }

        // The slot a window arrived in does not always match its length: an
        // account can report only a weekly window, in the primary slot.
        // Classify by length when it is known, and fall back to the slot
        // only when the response carries no window duration.
        internal bool IsPrimaryWindow {
            get { return WindowMinutes > 0 ? WindowMinutes <= 360 : Kind == "primary"; }
        }

        internal bool IsSecondaryWindow {
            get { return WindowMinutes > 0 ? WindowMinutes > 360 : Kind == "secondary"; }
        }

        internal string FormatShortCountdown() {
            return L10n.FormatResetCountdown(ResetAtUnix);
        }

        internal string FormatResetText() {
            return L10n.FormatResetLine(ResetAtUnix);
        }
    }

    internal sealed class CreditsInfo {
        internal bool HasCredits;
        internal bool Unlimited;
        internal bool OverageLimitReached;
        internal string Balance;

        internal string DisplayText() {
            if (Unlimited) return "无限额度";
            if (!HasCredits) return "";
            if (String.IsNullOrWhiteSpace(Balance)) return "有可用余额";
            double val;
            if (Double.TryParse(Balance, NumberStyles.Any, CultureInfo.InvariantCulture, out val)) {
                if (val <= 0) return "";
                return "余额 $" + val.ToString("0.##", CultureInfo.InvariantCulture);
            }
            return "余额 " + Balance;
        }
    }

    internal sealed class ResetCreditRecord {
        internal string Id;
        internal long GrantedAtUnix;
        internal long ExpiresAtUnix;
        internal long UsedAtUnix;
        internal string Status;
    }

    internal sealed class ManualResetEntry {
        internal long Id;
        internal string AccountKey;
        internal int Kind;
        internal long TimestampUnix;
    }

    internal sealed class AccountQuota {
        internal string PlanType;
        internal bool Allowed = true;
        internal bool LimitReached;
        internal List<QuotaWindow> Windows = new List<QuotaWindow>();
        internal List<QuotaWindow> ExtraWindows = new List<QuotaWindow>();
        internal CreditsInfo Credits;
        internal int? ResetCards;
        internal DateTime FetchedAtUtc;
        internal string Source;
        internal bool AuthExpired;
        internal string ErrorMessage;

        internal QuotaWindow PrimaryWindow {
            get {
                var primary = Windows.FirstOrDefault(w => w.Kind == "primary" && w.IsPrimaryWindow) ??
                              Windows.FirstOrDefault(w => w.IsPrimaryWindow);
                if (primary != null) return primary;
                // Keep the old catch-all for a lone window of unknown length,
                // but never let it claim a window already shown as weekly.
                return SecondaryWindow == null ? Windows.FirstOrDefault() : null;
            }
        }

        internal QuotaWindow SecondaryWindow {
            get {
                return Windows.FirstOrDefault(w => w.Kind == "secondary" && w.IsSecondaryWindow) ??
                       Windows.FirstOrDefault(w => w.IsSecondaryWindow);
            }
        }

        internal double ScoreForSwitch() {
            if (AuthExpired || !String.IsNullOrEmpty(ErrorMessage)) return -1.0;
            if (LimitReached || !Allowed) return 0.0;
            var p = PrimaryWindow;
            var s = SecondaryWindow;
            if (p != null && s != null) return Math.Min(p.RemainingPercent, s.RemainingPercent) * 0.7 + (p.RemainingPercent + s.RemainingPercent) * 0.15;
            if (p != null) return p.RemainingPercent;
            if (s != null) return s.RemainingPercent;
            return 50.0;
        }

        internal string FormatAge() {
            return L10n.FormatAge(FetchedAtUtc);
        }
    }

    internal static class AppMeta {
        internal const string Version = "1.3.7";
        internal const string DefaultRepoUrl = "https://github.com/youer1016/CodexDock";
    }

    internal sealed class AppSettings {
        internal int AutoRefreshMinutes = 3;
        internal bool ShowRemaining = true;
        internal string Theme = "auto";
        internal string Language = "auto";
        internal string ToggleHotkey = "alt+shift+c";
        internal string RepoUrl = "";
        internal bool AutoRestartDesktop = true;
        internal bool AutoSaveCurrent = true;
        internal bool NotificationsEnabled = true;
        internal int LowQuotaThreshold = 15;
        internal bool NotifyRecovery = true;
    }

    internal sealed class AppState {
        internal Dictionary<string, string> Aliases = new Dictionary<string, string>();
        internal Dictionary<string, AccountQuota> CachedQuotas = new Dictionary<string, AccountQuota>();
        internal Dictionary<string, List<QuotaRateSample>> RateHistory = new Dictionary<string, List<QuotaRateSample>>();
        internal Dictionary<string, long> WeeklyAnchors = new Dictionary<string, long>();
        internal Dictionary<string, List<ResetCreditRecord>> CreditRecords = new Dictionary<string, List<ResetCreditRecord>>();
        internal Dictionary<string, long> CreditFetchedAtUnix = new Dictionary<string, long>();
        internal Dictionary<string, List<long>> EarlyObservations = new Dictionary<string, List<long>>();
        internal List<ManualResetEntry> ManualResets = new List<ManualResetEntry>();
        internal string LatestReleaseVersion = "";
        internal long ReleaseCheckedAtUnix;
        internal AppSettings Settings = new AppSettings();
    }

    internal static class Json {
        internal static Dictionary<string, object> Read(string data) {
            return new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.Deserialize<Dictionary<string, object>>(data);
        }

        internal static string Write(object value) {
            return new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.Serialize(value);
        }

        internal static object Value(Dictionary<string, object> map, string name) {
            object value;
            return map != null && map.TryGetValue(name, out value) ? value : null;
        }

        internal static Dictionary<string, object> Map(Dictionary<string, object> map, string name) {
            return Value(map, name) as Dictionary<string, object>;
        }

        internal static object[] Array(Dictionary<string, object> map, string name) {
            var arr = Value(map, name) as object[];
            if (arr != null) return arr;
            var list = Value(map, name) as System.Collections.ArrayList;
            return list != null ? list.ToArray() : null;
        }

        internal static string String(Dictionary<string, object> map, string name) {
            return Value(map, name) as string;
        }

        internal static bool? Bool(Dictionary<string, object> map, string name) {
            var v = Value(map, name);
            if (v is bool) return (bool)v;
            return null;
        }

        internal static double? Double(Dictionary<string, object> map, string name) {
            var v = Value(map, name);
            if (v == null) return null;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch { return null; }
        }

        internal static long? Long(Dictionary<string, object> map, string name) {
            var v = Value(map, name);
            if (v == null) return null;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); }
            catch { return null; }
        }

        internal static int? Int(Dictionary<string, object> map, string name) {
            var v = Value(map, name);
            if (v == null) return null;
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); }
            catch { return null; }
        }
    }

    internal sealed class UserError : Exception {
        internal UserError(string message) : base(message) {}
    }

    internal sealed class AccountStore {
        internal readonly string Home;
        internal readonly string Vault;
        internal readonly string AuthPath;
        internal readonly string StatePath;

        internal AccountStore(string home, string vault) {
            Home = home;
            Vault = vault;
            AuthPath = Path.Combine(home, "auth.json");
            var appRoot = Path.GetDirectoryName(vault) ?? vault;
            StatePath = Path.Combine(appRoot, "state.json");
        }

        internal void RequireFileMode() {
            var config = Path.Combine(Home, "config.toml");
            if (!File.Exists(config)) return;
            foreach (var line in File.ReadLines(config)) {
                if (Regex.IsMatch(line, @"^\s*\[")) break;
                if (!Regex.IsMatch(line, @"^\s*[""']?cli_auth_credentials_store[""']?\s*=")) continue;
                if (!Regex.IsMatch(line, @"=\s*(""file""|'file')\s*(#.*)?$"))
                    throw new UserError("当前 Codex 配置使用系统凭据库或临时登录。请在 config.toml 顶层将 cli_auth_credentials_store 设为 \"file\" 并重新登录。");
            }
        }

        internal Account Current() {
            RequireFileMode();
            return File.Exists(AuthPath) ? Account.Parse(File.ReadAllBytes(AuthPath)) : null;
        }

        internal Account[] Saved(out string warning) {
            warning = null;
            if (!Directory.Exists(Vault)) return new Account[0];
            var accounts = new List<Account>();
            var undecryptable = 0;
            foreach (var path in Directory.EnumerateFiles(Vault, "*.vault")) {
                try {
                    var raw = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
                    var account = Account.Parse(raw);
                    if (String.Equals(Path.GetFileNameWithoutExtension(path), account.Key, StringComparison.Ordinal))
                        accounts.Add(account);
                } catch (CryptographicException) {
                    undecryptable++;
                } catch (UserError) {
                    // Skip malformed vault entries gracefully.
                }
            }
            if (undecryptable > 0)
                warning = "有 " + undecryptable + " 个档案无法解密（可能由其他 Windows 用户创建）。";
            return accounts.OrderBy(a => a.Label, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        internal Account[] Saved() {
            string ignored;
            return Saved(out ignored);
        }

        internal void MigrateLegacyDataIfNeeded() {
            try {
                var legacyRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CodexSwitchWindows");
                if (!Directory.Exists(legacyRoot)) return;
                var legacyVault = Path.Combine(legacyRoot, "Accounts");
                if (Directory.Exists(legacyVault)) {
                    var hasNewVault = Directory.Exists(Vault) && Directory.EnumerateFiles(Vault, "*.vault").Any();
                    if (!hasNewVault) {
                        Directory.CreateDirectory(Vault);
                        foreach (var file in Directory.EnumerateFiles(legacyVault, "*.vault")) {
                            var dest = Path.Combine(Vault, Path.GetFileName(file));
                            if (!File.Exists(dest)) File.Copy(file, dest, false);
                        }
                    }
                }
                var legacyState = Path.Combine(legacyRoot, "state.json");
                if (File.Exists(legacyState) && !File.Exists(StatePath)) {
                    var dir = Path.GetDirectoryName(StatePath);
                    if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.Copy(legacyState, StatePath, false);
                }
            } catch {}
        }

        internal void Save(Account account) {
            Directory.CreateDirectory(Vault);
            AtomicWrite(Path.Combine(Vault, account.Key + ".vault"),
                ProtectedData.Protect(account.Data, null, DataProtectionScope.CurrentUser));
        }

        internal void Remove(Account account) {
            Account current = null;
            try { current = Current(); }
            catch (UserError) {}
            if (current != null && current.Key == account.Key)
                throw new UserError("请先切换到其他账号，再删除这个档案。");
            var path = Path.Combine(Vault, account.Key + ".vault");
            if (File.Exists(path)) File.Delete(path);
        }

        internal int ImportFromCodexAccountsDir() {
            var dir = Path.Combine(Home, "accounts");
            if (!Directory.Exists(dir)) return 0;
            var existingKeys = new HashSet<string>(Saved().Select(a => a.Key), StringComparer.Ordinal);
            var imported = 0;
            foreach (var file in Directory.EnumerateFiles(dir, "*.json")) {
                try {
                    var account = Account.Parse(File.ReadAllBytes(file));
                    if (!existingKeys.Contains(account.Key)) {
                        Save(account);
                        existingKeys.Add(account.Key);
                        imported++;
                    }
                } catch {
                    // Ignore non-ChatGPT or invalid JSON files.
                }
            }
            return imported;
        }

        internal Account ImportFile(string filePath) {
            if (!File.Exists(filePath)) throw new UserError("所选文件不存在。");
            var account = Account.Parse(File.ReadAllBytes(filePath));
            Save(account);
            return account;
        }

        internal void TrySyncActiveAuthIfMatch(Account previous, Account refreshed) {
            if (previous == null || refreshed == null || previous.Key != refreshed.Key) return;
            try {
                if (!File.Exists(AuthPath)) return;
                var diskBytes = File.ReadAllBytes(AuthPath);
                var diskAccount = Account.Parse(diskBytes);
                if (diskAccount.Key == previous.Key && diskAccount.AccessToken == previous.AccessToken)
                    AtomicWrite(AuthPath, refreshed.Data);
            } catch {
                // Best effort sync; vault already holds the refreshed tokens.
            }
        }

        internal void Switch(Account target, Account expected, Action ensureIdle, Action reopen) {
            ensureIdle();
            var current = Current();
            if ((current == null ? null : current.Key) != (expected == null ? null : expected.Key))
                throw new UserError("确认后，当前账号发生了变化。请刷新后重试。");
            if (current != null && current.Key == target.Key) return;
            if (current != null) Save(current);
            Directory.CreateDirectory(Home);
            ensureIdle();
            if (File.Exists(AuthPath) != (current != null) ||
                (current != null && !File.ReadAllBytes(AuthPath).SequenceEqual(current.Data)))
                throw new UserError("登录文件刚刚被外部更新，请重试。");

            AtomicWrite(AuthPath, target.Data);
            try {
                if (!File.ReadAllBytes(AuthPath).SequenceEqual(target.Data))
                    throw new UserError("切换后登录文件被其他进程覆盖，请检查 Codex 当前账号。");
                reopen();
            } catch {
                if (File.Exists(AuthPath) && File.ReadAllBytes(AuthPath).SequenceEqual(target.Data)) {
                    if (current == null) File.Delete(AuthPath);
                    else AtomicWrite(AuthPath, current.Data);
                }
                throw;
            }
        }

        internal AppState LoadState() {
            var state = new AppState();
            try {
                if (!File.Exists(StatePath)) return state;
                var root = Json.Read(File.ReadAllText(StatePath, Encoding.UTF8));
                if (root == null) return state;

                var aliasesMap = Json.Map(root, "aliases");
                if (aliasesMap != null) {
                    foreach (var kv in aliasesMap) {
                        var s = kv.Value as string;
                        if (!String.IsNullOrWhiteSpace(s)) state.Aliases[kv.Key] = s.Trim();
                    }
                }

                var settingsMap = Json.Map(root, "settings");
                if (settingsMap != null) {
                    var refresh = Json.Int(settingsMap, "auto_refresh_minutes");
                    if (refresh.HasValue) state.Settings.AutoRefreshMinutes = refresh.Value;
                    var showRem = Json.Bool(settingsMap, "show_remaining");
                    if (showRem.HasValue) state.Settings.ShowRemaining = showRem.Value;
                    var theme = Json.String(settingsMap, "theme");
                    if (theme == "light" || theme == "dark" || theme == "auto") state.Settings.Theme = theme;
                    var lang = Json.String(settingsMap, "language");
                    if (lang == "auto" || lang == "zh-CN" || lang == "zh-TW" || lang == "en" || lang == "ja" || lang == "ko")
                        state.Settings.Language = lang;
                    var hk = Json.String(settingsMap, "toggle_hotkey");
                    if (!String.IsNullOrWhiteSpace(hk))
                        state.Settings.ToggleHotkey = hk.Trim().ToLowerInvariant();
                    var repo = Json.String(settingsMap, "repo_url");
                    if (!String.IsNullOrWhiteSpace(repo))
                        state.Settings.RepoUrl = repo.Trim();
                    var restart = Json.Bool(settingsMap, "auto_restart_desktop");
                    if (restart.HasValue) state.Settings.AutoRestartDesktop = restart.Value;
                    var autoSave = Json.Bool(settingsMap, "auto_save_current");
                    if (autoSave.HasValue) state.Settings.AutoSaveCurrent = autoSave.Value;
                    var notifyOn = Json.Bool(settingsMap, "notifications_enabled");
                    if (notifyOn.HasValue) state.Settings.NotificationsEnabled = notifyOn.Value;
                    var lowPct = Json.Int(settingsMap, "low_quota_threshold");
                    if (lowPct.HasValue && lowPct.Value >= 5 && lowPct.Value <= 50) state.Settings.LowQuotaThreshold = lowPct.Value;
                    var notifyRec = Json.Bool(settingsMap, "notify_recovery");
                    if (notifyRec.HasValue) state.Settings.NotifyRecovery = notifyRec.Value;
                }

                var cacheMap = Json.Map(root, "quotas");
                if (cacheMap != null) {
                    foreach (var kv in cacheMap) {
                        var qm = kv.Value as Dictionary<string, object>;
                        if (qm == null) continue;
                        var q = DeserializeQuota(qm);
                        if (q != null) state.CachedQuotas[kv.Key] = q;
                    }
                }

                var anchorsMap = Json.Map(root, "weekly_anchors");
                if (anchorsMap != null) {
                    foreach (var kv in anchorsMap) {
                        var v = Json.Long(anchorsMap, kv.Key);
                        if (v.HasValue && v.Value > 0) state.WeeklyAnchors[kv.Key] = v.Value;
                    }
                }

                var histMap = Json.Map(root, "rate_history");
                if (histMap != null) {
                    foreach (var kv in histMap) {
                        var arr = Json.Array(histMap, kv.Key);
                        if (arr == null) continue;
                        var list = new List<QuotaRateSample>();
                        foreach (var elem in arr) {
                            var sm = elem as Dictionary<string, object>;
                            if (sm == null) continue;
                            list.Add(new QuotaRateSample {
                                TimestampUnix = Json.Long(sm, "ts") ?? 0,
                                PrimaryUsed = Json.Double(sm, "pu") ?? 0,
                                PrimaryResetAt = Json.Long(sm, "pr") ?? 0,
                                SecondaryUsed = Json.Double(sm, "su") ?? 0,
                                SecondaryResetAt = Json.Long(sm, "sr") ?? 0
                            });
                        }
                        if (list.Count > 0) state.RateHistory[kv.Key] = list;
                    }
                }

                var recMap = Json.Map(root, "credit_records");
                if (recMap != null) {
                    foreach (var kv in recMap) {
                        var arr = Json.Array(recMap, kv.Key);
                        if (arr == null) continue;
                        var list = new List<ResetCreditRecord>();
                        foreach (var elem in arr) {
                            var rm = elem as Dictionary<string, object>;
                            if (rm == null) continue;
                            var id = Json.String(rm, "id");
                            if (String.IsNullOrEmpty(id)) continue;
                            list.Add(new ResetCreditRecord {
                                Id = id,
                                GrantedAtUnix = Json.Long(rm, "granted_at") ?? 0,
                                ExpiresAtUnix = Json.Long(rm, "expires_at") ?? 0,
                                UsedAtUnix = Json.Long(rm, "used_at") ?? 0,
                                Status = Json.String(rm, "status") ?? ""
                            });
                        }
                        if (list.Count > 0) state.CreditRecords[kv.Key] = list;
                    }
                }

                var crAtMap = Json.Map(root, "credit_fetched_at");
                if (crAtMap != null) {
                    foreach (var kv in crAtMap) {
                        var v = Json.Long(crAtMap, kv.Key);
                        if (v.HasValue && v.Value > 0) state.CreditFetchedAtUnix[kv.Key] = v.Value;
                    }
                }

                var obsMap = Json.Map(root, "early_observations");
                if (obsMap != null) {
                    foreach (var kv in obsMap) {
                        var arr = Json.Array(obsMap, kv.Key);
                        if (arr == null) continue;
                        var list = new List<long>();
                        foreach (var elem in arr) {
                            try {
                                var ts = Convert.ToInt64(elem, CultureInfo.InvariantCulture);
                                if (ts > 0) list.Add(ts);
                            } catch {}
                        }
                        if (list.Count > 0) state.EarlyObservations[kv.Key] = list;
                    }
                }

                var manArr = Json.Array(root, "manual_resets");
                if (manArr != null) {
                    foreach (var elem in manArr) {
                        var mm = elem as Dictionary<string, object>;
                        if (mm == null) continue;
                        var acc = Json.String(mm, "account");
                        var ts = Json.Long(mm, "ts") ?? 0;
                        if (String.IsNullOrEmpty(acc) || ts <= 0) continue;
                        state.ManualResets.Add(new ManualResetEntry {
                            Id = Json.Long(mm, "id") ?? 0,
                            AccountKey = acc,
                            Kind = Json.Int(mm, "kind") ?? 0,
                            TimestampUnix = ts
                        });
                    }
                }

                state.LatestReleaseVersion = Json.String(root, "latest_release") ?? "";
                state.ReleaseCheckedAtUnix = Json.Long(root, "release_checked_at") ?? 0;
            } catch {
                // Corrupt state file falls back cleanly to defaults.
            }
            return state;
        }

        internal void SaveState(AppState state) {
            try {
                var dir = Path.GetDirectoryName(StatePath);
                if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var root = new Dictionary<string, object>();
                root["aliases"] = state.Aliases;
                var settingsMap = new Dictionary<string, object>();
                settingsMap["auto_refresh_minutes"] = state.Settings.AutoRefreshMinutes;
                settingsMap["show_remaining"] = state.Settings.ShowRemaining;
                settingsMap["theme"] = state.Settings.Theme;
                settingsMap["language"] = state.Settings.Language;
                settingsMap["toggle_hotkey"] = state.Settings.ToggleHotkey;
                settingsMap["repo_url"] = state.Settings.RepoUrl ?? "";
                settingsMap["auto_restart_desktop"] = state.Settings.AutoRestartDesktop;
                settingsMap["auto_save_current"] = state.Settings.AutoSaveCurrent;
                settingsMap["notifications_enabled"] = state.Settings.NotificationsEnabled;
                settingsMap["low_quota_threshold"] = state.Settings.LowQuotaThreshold;
                settingsMap["notify_recovery"] = state.Settings.NotifyRecovery;
                root["settings"] = settingsMap;

                var cacheMap = new Dictionary<string, object>();
                foreach (var kv in state.CachedQuotas) {
                    if (kv.Value == null) continue;
                    cacheMap[kv.Key] = SerializeQuota(kv.Value);
                }
                root["quotas"] = cacheMap;
                root["weekly_anchors"] = state.WeeklyAnchors;

                var histObj = new Dictionary<string, object>();
                foreach (var kv in state.RateHistory) {
                    if (kv.Value == null || kv.Value.Count == 0) continue;
                    histObj[kv.Key] = kv.Value.Select(s => {
                        var m = new Dictionary<string, object>();
                        m["ts"] = s.TimestampUnix;
                        m["pu"] = s.PrimaryUsed;
                        m["pr"] = s.PrimaryResetAt;
                        m["su"] = s.SecondaryUsed;
                        m["sr"] = s.SecondaryResetAt;
                        return m;
                    }).ToArray();
                }
                root["rate_history"] = histObj;

                var recObj = new Dictionary<string, object>();
                foreach (var kv in state.CreditRecords) {
                    if (kv.Value == null || kv.Value.Count == 0) continue;
                    recObj[kv.Key] = kv.Value.Select(r => {
                        var m = new Dictionary<string, object>();
                        m["id"] = r.Id ?? "";
                        if (r.GrantedAtUnix > 0) m["granted_at"] = r.GrantedAtUnix;
                        if (r.ExpiresAtUnix > 0) m["expires_at"] = r.ExpiresAtUnix;
                        if (r.UsedAtUnix > 0) m["used_at"] = r.UsedAtUnix;
                        if (!String.IsNullOrEmpty(r.Status)) m["status"] = r.Status;
                        return m;
                    }).ToArray();
                }
                root["credit_records"] = recObj;
                root["credit_fetched_at"] = state.CreditFetchedAtUnix;

                var obsObj = new Dictionary<string, object>();
                foreach (var kv in state.EarlyObservations) {
                    if (kv.Value == null || kv.Value.Count == 0) continue;
                    obsObj[kv.Key] = kv.Value.ToArray();
                }
                root["early_observations"] = obsObj;

                root["manual_resets"] = state.ManualResets.Select(e => {
                    var m = new Dictionary<string, object>();
                    m["id"] = e.Id;
                    m["account"] = e.AccountKey ?? "";
                    m["kind"] = e.Kind;
                    m["ts"] = e.TimestampUnix;
                    return m;
                }).ToArray();

                if (!String.IsNullOrEmpty(state.LatestReleaseVersion))
                    root["latest_release"] = state.LatestReleaseVersion;
                if (state.ReleaseCheckedAtUnix > 0)
                    root["release_checked_at"] = state.ReleaseCheckedAtUnix;

                AtomicWrite(StatePath, Encoding.UTF8.GetBytes(Json.Write(root)));
            } catch {
                // Ignore non-critical state persistence error.
            }
        }

        private static Dictionary<string, object> SerializeQuota(AccountQuota q) {
            var m = new Dictionary<string, object>();
            m["plan_type"] = q.PlanType ?? "";
            m["allowed"] = q.Allowed;
            m["limit_reached"] = q.LimitReached;
            m["fetched_at_unix"] = ToUnixSeconds(q.FetchedAtUtc);
            m["source"] = "cache";
            m["auth_expired"] = q.AuthExpired;
            m["windows"] = q.Windows.Select(SerializeWindow).ToArray();
            m["extra_windows"] = q.ExtraWindows.Select(SerializeWindow).ToArray();
            if (q.ResetCards.HasValue) {
                m["cards"] = q.ResetCards.Value;
            }
            if (q.Credits != null) {
                var c = new Dictionary<string, object>();
                c["has_credits"] = q.Credits.HasCredits;
                c["unlimited"] = q.Credits.Unlimited;
                c["overage_limit_reached"] = q.Credits.OverageLimitReached;
                c["balance"] = q.Credits.Balance ?? "";
                m["credits"] = c;
            }
            return m;
        }

        private static Dictionary<string, object> SerializeWindow(QuotaWindow w) {
            var m = new Dictionary<string, object>();
            m["kind"] = w.Kind;
            m["duration"] = w.Duration;
            m["used_percent"] = w.UsedPercent;
            m["window_minutes"] = w.WindowMinutes;
            m["reset_at"] = w.ResetAtUnix;
            return m;
        }

        private static AccountQuota DeserializeQuota(Dictionary<string, object> m) {
            var q = new AccountQuota();
            q.PlanType = Json.String(m, "plan_type") ?? "";
            q.Allowed = Json.Bool(m, "allowed") ?? true;
            q.LimitReached = Json.Bool(m, "limit_reached") ?? false;
            q.Source = "cache";
            q.AuthExpired = Json.Bool(m, "auth_expired") ?? false;
            var fetched = Json.Long(m, "fetched_at_unix") ?? 0;
            q.FetchedAtUtc = fetched > 0
                ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(fetched)
                : DateTime.MinValue;
            var wins = Json.Array(m, "windows");
            if (wins != null) {
                foreach (var item in wins) {
                    var wm = item as Dictionary<string, object>;
                    if (wm != null) q.Windows.Add(DeserializeWindow(wm));
                }
            }
            var extras = Json.Array(m, "extra_windows");
            if (extras != null) {
                foreach (var item in extras) {
                    var wm = item as Dictionary<string, object>;
                    if (wm != null) q.ExtraWindows.Add(DeserializeWindow(wm));
                }
            }
            q.ResetCards = Json.Int(m, "cards");
            var cm = Json.Map(m, "credits");
            if (cm != null) {
                q.Credits = new CreditsInfo {
                    HasCredits = Json.Bool(cm, "has_credits") ?? false,
                    Unlimited = Json.Bool(cm, "unlimited") ?? false,
                    OverageLimitReached = Json.Bool(cm, "overage_limit_reached") ?? false,
                    Balance = Json.String(cm, "balance") ?? ""
                };
            }
            return q;
        }

        private static QuotaWindow DeserializeWindow(Dictionary<string, object> wm) {
            var mins = Json.Int(wm, "window_minutes") ?? 0;
            var duration = Json.String(wm, "duration") ?? "额度窗口";
            if (mins == 300) duration = "5 小时窗口";
            else if (mins == 10080) duration = "每周窗口";
            else if (mins == 1440) duration = "24 小时窗口";
            return new QuotaWindow {
                Kind = Json.String(wm, "kind") ?? "primary",
                Duration = duration,
                UsedPercent = Json.Double(wm, "used_percent") ?? 0.0,
                WindowMinutes = mins,
                ResetAtUnix = Json.Long(wm, "reset_at") ?? 0
            };
        }

        private static long ToUnixSeconds(DateTime utc) {
            if (utc == DateTime.MinValue) return 0;
            return (long)(utc.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        internal static void AtomicWrite(string path, byte[] data) {
            var pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            } finally {
                if (File.Exists(pending)) File.Delete(pending);
            }
        }
    }
}
