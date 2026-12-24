using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace CodexDock {
    internal static class Program {
        private const string MutexName = @"Local\CodexDock.Windows.Tray";
        private const string ShowEventName = @"Local\CodexDock.Windows.ShowEvent";
        internal const string AppUserModelId = "com.youer1016.CodexDock";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string AppID);

        [STAThread]
        private static void Main(string[] args) {
            var minimized = args != null && args.Any(a => String.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));

            bool first;
            using (var mutex = new Mutex(true, MutexName, out first)) {
                if (!first) {
                    try {
                        using (var showEvt = EventWaitHandle.OpenExisting(ShowEventName)) {
                            showEvt.Set();
                        }
                    } catch {
                        WinForms.MessageBox.Show("CodexDock 已在运行，请点击任务栏托盘图标打开。", "CodexDock");
                    }
                    return;
                }

                try {
                    if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware();
                } catch {
                    try { SetProcessDPIAware(); } catch {}
                }

                WinForms.Application.EnableVisualStyles();
                WinForms.Application.SetCompatibleTextRenderingDefault(false);
                EnsureNotificationBranding();

                var home = Environment.GetEnvironmentVariable("CODEX_HOME");
                if (String.IsNullOrWhiteSpace(home))
                    home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
                var vault = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CodexDock", "Accounts");
                var store = new AccountStore(Path.GetFullPath(home), vault);
                store.MigrateLegacyDataIfNeeded();

                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += (s, e) => {
                    LogStartupError("DispatcherUnhandledException", e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                    LogStartupError("UnhandledException", e.ExceptionObject as Exception);
                };
                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (var controller = new TrayController(app, store, showEvent, minimized)) {
                    app.Run();
                }
            }
        }

        private static void LogStartupError(string kind, Exception ex) {
            try {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexDock");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "last_error.txt"), kind + ": " + (ex == null ? "null" : ex.ToString()));
            } catch {}
        }

        private static void EnsureNotificationBranding() {
            try {
                SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
            } catch {}

            try {
                var appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexDock");
                Directory.CreateDirectory(appDir);
                var iconPngPath = Path.Combine(appDir, "brand_logo_06.png");
                byte[] pngBytes = ExtractEmbeddedLogoPng();
                if (pngBytes != null && pngBytes.Length > 0) {
                    var writeNeeded = !File.Exists(iconPngPath);
                    if (!writeNeeded) {
                        var existing = File.ReadAllBytes(iconPngPath);
                        if (existing.Length != pngBytes.Length || !existing.SequenceEqual(pngBytes)) writeNeeded = true;
                    }
                    if (writeNeeded) File.WriteAllBytes(iconPngPath, pngBytes);
                }

                // Register explicit AUMID branding for Windows 10/11 notification header logo & app name
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\" + AppUserModelId)) {
                    if (key != null) {
                        key.SetValue("DisplayName", "CodexDock", RegistryValueKind.String);
                        key.SetValue("IconUri", iconPngPath, RegistryValueKind.String);
                        key.SetValue("IconBackgroundColor", "0", RegistryValueKind.String);
                    }
                }
                using (var nKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\" + AppUserModelId)) {
                    if (nKey != null) {
                        nKey.SetValue("ShowInActionCenter", 1, RegistryValueKind.DWord);
                        nKey.SetValue("IconUri", iconPngPath, RegistryValueKind.String);
                    }
                }

                // Refresh any stale Explorer NotifyIconGeneratedAumid_* entries that cached the old icon
                using (var aumids = Registry.CurrentUser.OpenSubKey(@"Software\Classes\AppUserModelId", true)) {
                    if (aumids != null) {
                        foreach (var subName in aumids.GetSubKeyNames()) {
                            if (!subName.StartsWith("NotifyIconGeneratedAumid_", StringComparison.OrdinalIgnoreCase)) continue;
                            using (var sub = aumids.OpenSubKey(subName, true)) {
                                if (sub == null) continue;
                                var disp = sub.GetValue("DisplayName") as string;
                                if (String.IsNullOrEmpty(disp)) continue;
                                if (disp.IndexOf("CodexDock", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    disp.IndexOf("CodexSwitch", StringComparison.OrdinalIgnoreCase) < 0) continue;

                                var cachedUri = sub.GetValue("IconUri") as string;
                                if (pngBytes != null && !String.IsNullOrEmpty(cachedUri) && File.Exists(cachedUri)) {
                                    try { File.WriteAllBytes(cachedUri, pngBytes); } catch {}
                                }
                                sub.SetValue("DisplayName", "CodexDock", RegistryValueKind.String);
                                sub.SetValue("IconUri", iconPngPath, RegistryValueKind.String);
                                sub.SetValue("IconBackgroundColor", "0", RegistryValueKind.String);

                                using (var ns = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\" + subName, true)) {
                                    if (ns != null) ns.SetValue("IconUri", iconPngPath, RegistryValueKind.String);
                                }
                            }
                        }
                    }
                }
            } catch {}
        }

        private static byte[] ExtractEmbeddedLogoPng() {
            try {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.ico")) {
                    if (stream == null) return null;
                    var dec = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    var best = dec.Frames.OrderByDescending(f => f.PixelWidth).FirstOrDefault();
                    if (best == null) return null;
                    var enc = new PngBitmapEncoder();
                    enc.Frames.Add(BitmapFrame.Create(best));
                    using (var ms = new MemoryStream()) {
                        enc.Save(ms);
                        return ms.ToArray();
                    }
                }
            } catch {
                return null;
            }
        }
    }

    internal sealed class TrayController : IDisposable {
        private const string AppTitle = "CodexDock";
        private readonly Application wpfApp;
        private readonly AccountStore store;
        private readonly EventWaitHandle showEvent;
        private readonly AppState state;
        private readonly TelemetryStore telemetry;
        private readonly Dictionary<string, AccountQuota> quotas = new Dictionary<string, AccountQuota>();
        private readonly Dictionary<string, AccountQuota> prevNotifyQuotas = new Dictionary<string, AccountQuota>();
        private readonly HashSet<string> sentNotificationTokens = new HashSet<string>();
        private readonly HashSet<string> refreshingKeys = new HashSet<string>();
        private static readonly System.Windows.Media.Color[] AccountColors = new[] {
            System.Windows.Media.Color.FromRgb(0, 122, 255),   // Apple Blue
            System.Windows.Media.Color.FromRgb(52, 199, 89),   // Apple Green
            System.Windows.Media.Color.FromRgb(175, 82, 222),  // Apple Purple
            System.Windows.Media.Color.FromRgb(255, 149, 0),   // Apple Orange
            System.Windows.Media.Color.FromRgb(255, 45, 85),   // Apple Pink
            System.Windows.Media.Color.FromRgb(0, 199, 190)    // Apple Teal
        };
        private readonly WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
        private readonly WinForms.NotifyIcon notifyIcon;
        private readonly Icon trayIcon;
        private readonly ImageSource brandImage;
        private readonly MainWindow window;
        private readonly DispatcherTimer autoRefreshTimer = new DispatcherTimer();
        private readonly CancellationTokenSource lifetimeCts = new CancellationTokenSource();
        private GlobalHotkeyWindow hotkeyWindow;

        private OAuthLoginSession currentOAuth;
        private CancellationTokenSource oauthCts;
        private bool operationBusy;
        private bool desktopRunning;
        private bool statusIsError;
        private string statusMessage;
        private string cliInfo = "检测中…";
        private WinForms.ToolStripMenuItem exitMenuItem;
        private DateTime lastRefreshAllUtc = DateTime.MinValue;
        private DateTime lastReleaseAttemptUtc = DateTime.MinValue;
        private bool releaseChecking;
        private bool disposed;

        internal TrayController(Application app, AccountStore store, EventWaitHandle showEvent, bool startMinimized) {
            wpfApp = app;
            this.store = store;
            this.showEvent = showEvent;
            state = store.LoadState();
            L10n.SetLanguage(state.Settings.Language);
            var appDataRoot = Path.GetDirectoryName(store.StatePath) ?? Path.GetDirectoryName(store.Vault) ?? store.Home;
            telemetry = new TelemetryStore(store.Home, appDataRoot);
            foreach (var kv in state.CachedQuotas) {
                quotas[kv.Key] = kv.Value;
                prevNotifyQuotas[kv.Key] = kv.Value;
                UpdateWeeklyAnchor(kv.Key, kv.Value);
            }

            trayIcon = ReadTrayIcon();
            brandImage = ReadBrandImage();

            // Initial auto-save & scan of .codex/accounts
            InitializeAccountsOnStartup();

            window = new MainWindow(brandImage) {
                RefreshAllRequested = () => { var ignored = RefreshAllAsync(true); },
                AddAccountRequested = () => StartOAuthLogin(null),
                CancelOAuthRequested = CancelOAuthLogin,
                SubmitOAuthCallbackRequested = SubmitManualOAuthCallback,
                SaveCurrentRequested = SaveCurrentAccount,
                ImportFileRequested = ImportFromFileDialog,
                ScanCodexAccountsRequested = ScanCodexAccounts,
                OpenCodexRequested = OpenCodexDesktop,
                OpenCodexHomeRequested = OpenCodexHomeFolder,
                QuitRequested = QuitApp,
                SwitchAccountRequested = SwitchAccount,
                RefreshOneRequested = acc => { var ignored = RefreshOneAsync(acc); },
                ReloginAccountRequested = acc => StartOAuthLogin(acc),
                DeleteAccountRequested = DeleteAccount,
                RenameAccountRequested = RenameAccount,
                SettingsChanged = OnSettingsChanged,
                TestNotificationRequested = SendTestNotification,
                GetStartupEnabled = () => StartupManager.IsEnabled(),
                SetStartupEnabled = OnSetStartupEnabled,
                CheckUpdateRequested = () => { var ignored = CheckUpdatesAsync(); },
                OpenRepoRequested = OpenGithubRepo,
                RepoUrlChanged = OnRepoUrlChanged,
                AddManualResetRequested = AddManualReset,
                DeleteManualResetRequested = DeleteManualReset
            };

            menu.Opening += (s, e) => BuildTrayMenu();
            notifyIcon = new WinForms.NotifyIcon {
                Icon = trayIcon,
                Text = AppTitle,
                Visible = true,
                ContextMenuStrip = menu
            };
            notifyIcon.MouseClick += (s, e) => {
                if (e.Button == WinForms.MouseButtons.Left) {
                    var pos = WinForms.Cursor.Position;
                    wpfApp.Dispatcher.BeginInvoke(new Action(() => ToggleOrShowWindow(pos)));
                }
            };

            ConfigureAutoRefreshTimer();
            ConfigureGlobalHotkey();
            StartIpcListener();
            DetectEnvironmentAsync();
            ScanTelemetryAsync();
            var ignoredRelease = MaybeAutoCheckUpdatesAsync();

            desktopRunning = CodexClient.IsDesktopRunning();
            RefreshUi();

            if (!startMinimized) {
                wpfApp.Dispatcher.BeginInvoke(new Action(() => {
                    ShowWindowNearBottomRight();
                    var ignored = RefreshAllAsync(false);
                }), DispatcherPriority.Loaded);
            } else {
                var ignored = RefreshAllAsync(false);
            }
        }

        private void InitializeAccountsOnStartup() {
            try {
                if (state.Settings.AutoSaveCurrent) {
                    var current = store.Current();
                    if (current != null) {
                        var saved = store.Saved();
                        if (!saved.Any(a => a.Key == current.Key)) store.Save(current);
                    }
                }
            } catch {}

            try {
                var imported = store.ImportFromCodexAccountsDir();
                if (imported > 0) {
                    statusMessage = "已自动导入 " + imported + " 个历史 Codex 账号";
                    statusIsError = false;
                }
            } catch {}
        }

        private void StartIpcListener() {
            var thread = new Thread(() => {
                while (!disposed && !lifetimeCts.IsCancellationRequested) {
                    try {
                        if (showEvent.WaitOne(1000)) {
                            if (disposed) break;
                            wpfApp.Dispatcher.BeginInvoke(new Action(ShowWindowNearBottomRight));
                        }
                    } catch {
                        if (disposed) break;
                    }
                }
            }) { IsBackground = true, Name = "CodexDock.IPC" };
            thread.Start();
        }

        private void DetectEnvironmentAsync() {
            Task.Run(() => {
                var cli = CodexClient.TryResolveCli();
                var desktop = CodexClient.IsDesktopRunning();
                string info;
                if (String.IsNullOrEmpty(cli)) info = "未检测到本地 CLI（已启用纯原生直连模式）";
                else if (cli.IndexOf(@"\WindowsApps\OpenAI.Codex_", StringComparison.OrdinalIgnoreCase) >= 0)
                    info = "已检测到 Microsoft Store 版 Codex 内置引擎";
                else
                    info = "已检测到本地 CLI: " + cli;

                if (!disposed) {
                    wpfApp.Dispatcher.BeginInvoke(new Action(() => {
                        cliInfo = info;
                        desktopRunning = desktop;
                        RefreshUi();
                    }));
                }
            });
        }

        private void ConfigureAutoRefreshTimer() {
            autoRefreshTimer.Stop();
            autoRefreshTimer.Tick -= OnAutoRefreshTick;
            var mins = state.Settings.AutoRefreshMinutes;
            if (mins > 0) {
                autoRefreshTimer.Interval = TimeSpan.FromMinutes(mins);
                autoRefreshTimer.Tick += OnAutoRefreshTick;
                autoRefreshTimer.Start();
            }
        }

        private void ConfigureGlobalHotkey() {
            if (hotkeyWindow == null) {
                hotkeyWindow = new GlobalHotkeyWindow(() => {
                    wpfApp.Dispatcher.BeginInvoke(new Action(ToggleFromHotkey));
                });
            }
            var ok = hotkeyWindow.Apply(state.Settings.ToggleHotkey);
            if (!ok && !String.IsNullOrEmpty(state.Settings.ToggleHotkey) && state.Settings.ToggleHotkey != "none") {
                statusMessage = L10n.F("hotkey_conflict", GlobalHotkeyWindow.FormatDisplay(state.Settings.ToggleHotkey));
                statusIsError = true;
            }
        }

        private void ToggleFromHotkey() {
            if (disposed) return;
            if (window.IsVisible) {
                window.Hide();
            } else {
                ShowWindowNearBottomRight();
                if ((DateTime.UtcNow - lastRefreshAllUtc).TotalSeconds >= 60) {
                    var ignored = RefreshAllAsync(false);
                }
            }
        }

        private void OnAutoRefreshTick(object sender, EventArgs e) {
            desktopRunning = CodexClient.IsDesktopRunning();
            var ignoredRelease = MaybeAutoCheckUpdatesAsync();
            var ignored = RefreshAllAsync(false);
        }

        private void ToggleOrShowWindow(System.Drawing.Point anchor) {
            if (window.IsVisible && window.IsActive) {
                window.Hide();
                return;
            }
            desktopRunning = CodexClient.IsDesktopRunning();
            RefreshUi();
            window.Present(anchor);
            if ((DateTime.UtcNow - lastRefreshAllUtc).TotalSeconds >= 60) {
                var ignored = RefreshAllAsync(false);
            }
        }

        private void ShowWindowNearBottomRight() {
            var area = WinForms.Screen.PrimaryScreen.WorkingArea;
            var anchor = new System.Drawing.Point(area.Right - 28, area.Bottom - 8);
            desktopRunning = CodexClient.IsDesktopRunning();
            RefreshUi();
            window.Present(anchor);
        }

        private List<AccountViewItem> CollectItems(out Account current, out string warning) {
            current = null;
            warning = null;
            try {
                current = store.Current();
            } catch (Exception err) {
                warning = ErrorMessage(err);
            }

            string vaultWarning;
            var saved = store.Saved(out vaultWarning);
            if (warning == null && !String.IsNullOrEmpty(vaultWarning)) warning = vaultWarning;

            var cur = current;
            var items = new List<AccountViewItem>();
            if (cur != null) {
                var isSaved = saved.Any(a => a.Key == cur.Key);
                items.Add(BuildViewItem(cur, true, isSaved));
            }
            foreach (var acc in saved) {
                if (cur != null && acc.Key == cur.Key) continue;
                items.Add(BuildViewItem(acc, false, true));
            }
            var orderedKeys = items.Select(x => x.Account.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
            foreach (var it in items) {
                var idx = orderedKeys.IndexOf(it.Account.Key);
                it.AccentColor = AccountColors[(idx >= 0 ? idx : 0) % AccountColors.Length];
            }
            return items;
        }

        private AccountViewItem BuildViewItem(Account account, bool active, bool saved) {
            AccountQuota q;
            quotas.TryGetValue(account.Key, out q);
            string alias;
            state.Aliases.TryGetValue(account.Key, out alias);
            List<QuotaRateSample> hist;
            state.RateHistory.TryGetValue(account.Key, out hist);
            return new AccountViewItem {
                Account = account,
                Alias = alias,
                Active = active,
                Saved = saved,
                Refreshing = refreshingKeys.Contains(account.Key),
                Quota = q,
                Burn = QuotaBurnAnalyzer.Analyze(q, hist),
                AccentColor = PickAccountColor(account.Key)
            };
        }

        private static System.Windows.Media.Color PickAccountColor(string key) {
            if (String.IsNullOrEmpty(key)) return AccountColors[0];
            uint h = 2166136261u;
            for (var i = 0; i < key.Length; i++) {
                h ^= key[i];
                h *= 16777619u;
            }
            return AccountColors[h % (uint)AccountColors.Length];
        }

        private void RefreshUi() {
            if (disposed) return;
            Account current;
            string warning;
            var items = CollectItems(out current, out warning);
            var msg = statusMessage ?? warning;
            var isErr = statusMessage != null ? statusIsError : !String.IsNullOrEmpty(warning);
            var area = WinForms.Screen.PrimaryScreen.WorkingArea;
            double scaleY = 1.0;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scaleY = g.DpiY / 96.0;
            var maxDipH = (int)Math.Round(area.Height / scaleY);

            window.UpdateData(
                items,
                state.Settings,
                desktopRunning,
                operationBusy,
                store.Home,
                cliInfo,
                msg,
                isErr,
                maxDipH,
                telemetry,
                state.WeeklyAnchors,
                state.CreditRecords,
                state.EarlyObservations,
                state.ManualResets,
                state.LatestReleaseVersion);
            UpdateTrayTooltip(current);
        }

        private void UpdateTrayTooltip(Account current) {
            string tip;
            if (current == null) {
                tip = "CodexDock · 点击打开面板";
            } else {
                string alias;
                state.Aliases.TryGetValue(current.Key, out alias);
                var name = !String.IsNullOrWhiteSpace(alias) ? alias : current.Email;
                AccountQuota q;
                if (quotas.TryGetValue(current.Key, out q) && q != null && q.Windows.Count > 0) {
                    var parts = new List<string>();
                    if (q.PrimaryWindow != null) parts.Add("5h:" + q.PrimaryWindow.RemainingPercent.ToString("0", CultureInfo.InvariantCulture) + "%");
                    if (q.SecondaryWindow != null) parts.Add("周:" + q.SecondaryWindow.RemainingPercent.ToString("0", CultureInfo.InvariantCulture) + "%");
                    tip = name + " (" + String.Join(" ", parts.ToArray()) + ")";
                } else {
                    tip = "CodexDock · " + name;
                }
            }
            if (tip.Length > 62) tip = tip.Substring(0, 61) + "…";
            try { notifyIcon.Text = tip; } catch {}
        }

        private void BuildTrayMenu() {
            menu.Items.Clear();
            var hkDisp = GlobalHotkeyWindow.FormatDisplay(state.Settings.ToggleHotkey);
            var openText = String.IsNullOrEmpty(hkDisp)
                ? L10n.T("tray_open")
                : L10n.T("tray_open") + "  (" + hkDisp + ")";
            var openItem = new WinForms.ToolStripMenuItem(openText);
            openItem.Font = new Font(menu.Font, System.Drawing.FontStyle.Bold);
            openItem.Click += (s, e) => ShowWindowNearBottomRight();
            menu.Items.Add(openItem);

            var refreshItem = new WinForms.ToolStripMenuItem(L10n.T("tray_refresh"));
            refreshItem.Enabled = !operationBusy;
            refreshItem.Click += (s, e) => { var ignored = RefreshAllAsync(true); };
            menu.Items.Add(refreshItem);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            Account current;
            string ignoredWarn;
            var items = CollectItems(out current, out ignoredWarn);
            if (items.Count > 0) {
                var header = new WinForms.ToolStripMenuItem(L10n.T("tray_switch_hdr")) { Enabled = false };
                menu.Items.Add(header);
                foreach (var item in items) {
                    var acc = item.Account;
                    var title = !String.IsNullOrWhiteSpace(item.Alias) ? item.Alias + " (" + acc.Email + ")" : acc.Email;
                    var summary = "";
                    if (item.Quota != null && item.Quota.Windows.Count > 0) {
                        var p = item.Quota.PrimaryWindow;
                        var s = item.Quota.SecondaryWindow;
                        var segs = new List<string>();
                        if (p != null) segs.Add("5h " + p.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%");
                        if (s != null) segs.Add(L10n.T("win_7d") + " " + s.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%");
                        if (segs.Count > 0) summary = "  [" + String.Join(" · ", segs.ToArray()) + "]";
                    }
                    var mi = new WinForms.ToolStripMenuItem(title + summary) {
                        Checked = item.Active,
                        Enabled = !item.Active && !operationBusy
                    };
                    mi.Click += (s, e) => SwitchAccount(acc);
                    menu.Items.Add(mi);
                }
                menu.Items.Add(new WinForms.ToolStripSeparator());
            }

            var codexItem = new WinForms.ToolStripMenuItem(L10n.T("tray_open_codex"));
            codexItem.Click += (s, e) => OpenCodexDesktop();
            menu.Items.Add(codexItem);

            var notifyItem = new WinForms.ToolStripMenuItem(L10n.T("tray_notify")) { Checked = state.Settings.NotificationsEnabled };
            notifyItem.Click += (s, e) => {
                state.Settings.NotificationsEnabled = !state.Settings.NotificationsEnabled;
                store.SaveState(state);
                RefreshUi();
            };
            menu.Items.Add(notifyItem);

            var startupItem = new WinForms.ToolStripMenuItem(L10n.T("tray_startup")) { Checked = StartupManager.IsEnabled() };
            startupItem.Click += (s, e) => OnSetStartupEnabled(!StartupManager.IsEnabled());
            menu.Items.Add(startupItem);

            exitMenuItem = new WinForms.ToolStripMenuItem(L10n.T("tray_quit")) { Enabled = !operationBusy };
            exitMenuItem.Click += (s, e) => QuitApp();
            menu.Items.Add(exitMenuItem);
        }

        private async Task RefreshAllAsync(bool showFeedback) {
            if (disposed) return;
            Account current;
            string ignoredWarn;
            var items = CollectItems(out current, out ignoredWarn);
            if (items.Count == 0) return;

            lastRefreshAllUtc = DateTime.UtcNow;
            var accounts = items.Select(x => x.Account).ToList();
            foreach (var a in accounts) refreshingKeys.Add(a.Key);
            if (showFeedback) {
                statusMessage = "正在刷新 " + accounts.Count + " 个账号的实时用量…";
                statusIsError = false;
            }
            RefreshUi();

            var tasks = accounts.Select(a => CodexClient.FetchQuotaAsync(a, store, lifetimeCts.Token)).ToArray();
            QuotaFetchResult[] results;
            try {
                results = await Task.WhenAll(tasks);
            } catch {
                foreach (var a in accounts) refreshingKeys.Remove(a.Key);
                RefreshUi();
                return;
            }

            var okCount = 0;
            for (var i = 0; i < accounts.Count; i++) {
                var acc = accounts[i];
                var key = acc.Key;
                refreshingKeys.Remove(key);
                var r = results[i];
                if (r != null && r.Quota != null) {
                    AccountQuota priorQuota;
                    quotas.TryGetValue(key, out priorQuota);
                    quotas[key] = r.Quota;
                    if (String.IsNullOrEmpty(r.Quota.ErrorMessage)) {
                        ProcessQuotaSuccess(r.UpdatedAccount ?? acc, priorQuota, r.Quota);
                        state.CachedQuotas[key] = r.Quota;
                        RecordRateSample(key, r.Quota);
                        UpdateWeeklyAnchor(key, r.Quota);
                        okCount++;
                    }
                }
            }
            store.SaveState(state);
            EvaluateNotifications(items, current);
            ScanTelemetryAsync();

            if (showFeedback) {
                statusMessage = okCount == accounts.Count
                    ? "已刷新全部 " + okCount + " 个账号的实时用量"
                    : "已刷新 " + okCount + "/" + accounts.Count + " 个账号（部分账号需关注状态）";
                statusIsError = okCount == 0;
            } else if (statusMessage != null && statusMessage.StartsWith("正在刷新", StringComparison.Ordinal)) {
                statusMessage = null;
            }
            RefreshUi();
        }

        private async Task RefreshOneAsync(Account account) {
            if (disposed || account == null || refreshingKeys.Contains(account.Key)) return;
            refreshingKeys.Add(account.Key);
            RefreshUi();
            try {
                var res = await CodexClient.FetchQuotaAsync(account, store, lifetimeCts.Token);
                if (res != null && res.Quota != null) {
                    AccountQuota priorQuota;
                    quotas.TryGetValue(account.Key, out priorQuota);
                    quotas[account.Key] = res.Quota;
                    if (String.IsNullOrEmpty(res.Quota.ErrorMessage)) {
                        ProcessQuotaSuccess(res.UpdatedAccount ?? account, priorQuota, res.Quota);
                        state.CachedQuotas[account.Key] = res.Quota;
                        RecordRateSample(account.Key, res.Quota);
                        UpdateWeeklyAnchor(account.Key, res.Quota);
                        store.SaveState(state);
                        statusMessage = "已刷新 " + account.Email + " 的实时用量";
                        statusIsError = false;
                        Account cur; string w;
                        var curItems = CollectItems(out cur, out w);
                        EvaluateNotifications(curItems, cur);
                    } else {
                        Account cur; string w;
                        var curItems = CollectItems(out cur, out w);
                        EvaluateNotifications(curItems, cur);
                        statusMessage = res.Quota.ErrorMessage;
                        statusIsError = true;
                    }
                }
            } finally {
                refreshingKeys.Remove(account.Key);
                RefreshUi();
            }
        }

        private async void StartOAuthLogin(Account reloginTarget) {
            if (operationBusy || currentOAuth != null) return;
            operationBusy = true;
            oauthCts = new CancellationTokenSource();
            currentOAuth = new OAuthLoginSession();
            currentOAuth.StartListening(oauthCts.Token);

            var msg = currentOAuth.PortListening
                ? (reloginTarget != null
                    ? "请在浏览器中重新登录 " + reloginTarget.Email + "…"
                    : "已在浏览器中打开 OpenAI 登录页面，等待授权回调…")
                : "本地 1455 端口被占用，请在浏览器完成登录后把回调地址粘贴到下方。";

            window.ShowOAuthWaiting(currentOAuth, msg);
            RefreshUi();

            try {
                Process.Start(new ProcessStartInfo(currentOAuth.AuthorizeUrl) { UseShellExecute = true });
            } catch {
                window.UpdateOAuthStatus("无法自动打开浏览器，请点击「复制登录链接」并在浏览器中手动打开。");
            }

            try {
                var account = await currentOAuth.WaitForAccountAsync(oauthCts.Token);
                store.Save(account);
                var current = SafeCurrent();
                if (current != null && current.Key == account.Key)
                    store.TrySyncActiveAuthIfMatch(current, account);

                quotas.Remove(account.Key);
                statusMessage = "已保存账号 " + account.Email;
                statusIsError = false;
                CleanupOAuth();
                ShowWindowNearBottomRight();
                await RefreshOneAsync(account);
            } catch (OperationCanceledException) {
                CleanupOAuth();
                statusMessage = "已取消登录";
                statusIsError = false;
                RefreshUi();
            } catch (Exception err) {
                CleanupOAuth();
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                ShowWindowNearBottomRight();
            }
        }

        private string SubmitManualOAuthCallback(string url) {
            if (currentOAuth == null) return "当前没有进行中的登录会话。";
            string err;
            if (currentOAuth.TryCompleteFromCallbackUrl(url, out err)) {
                window.UpdateOAuthStatus("正在交换登录令牌，请稍候…");
                return null;
            }
            return err;
        }

        private void CancelOAuthLogin() {
            if (oauthCts != null) {
                try { oauthCts.Cancel(); } catch {}
            }
            CleanupOAuth();
        }

        private void CleanupOAuth() {
            if (currentOAuth != null) {
                try { currentOAuth.Dispose(); } catch {}
                currentOAuth = null;
            }
            if (oauthCts != null) {
                try { oauthCts.Dispose(); } catch {}
                oauthCts = null;
            }
            operationBusy = false;
            window.CloseOAuthWaiting();
        }

        private void SaveCurrentAccount() {
            try {
                var current = store.Current();
                if (current == null) throw new UserError("当前尚未登录 Codex，请点击「添加账号」。");
                store.Save(current);
                statusMessage = "已保存当前账号 " + current.Email;
                statusIsError = false;
            } catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
            }
            RefreshUi();
        }

        private async void ImportFromFileDialog() {
            var dlg = new Microsoft.Win32.OpenFileDialog {
                Title = "选择 Codex auth.json 或导出的账号文件",
                Filter = "JSON 凭据文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                InitialDirectory = Directory.Exists(store.Home) ? store.Home : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };
            bool? ok;
            try { ok = dlg.ShowDialog(window); }
            catch { ok = dlg.ShowDialog(); }
            if (ok != true || String.IsNullOrWhiteSpace(dlg.FileName)) return;

            try {
                var acc = store.ImportFile(dlg.FileName);
                statusMessage = "已导入账号 " + acc.Email;
                statusIsError = false;
                RefreshUi();
                await RefreshOneAsync(acc);
            } catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                RefreshUi();
            }
        }

        private async void ScanCodexAccounts() {
            try {
                var count = store.ImportFromCodexAccountsDir();
                statusMessage = count > 0
                    ? "已从 .codex\\accounts 导入 " + count + " 个账号"
                    : "未在 .codex\\accounts 中发现新的可导入账号";
                statusIsError = false;
                RefreshUi();
                if (count > 0) await RefreshAllAsync(false);
            } catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                RefreshUi();
            }
        }

        private void SwitchAccount(Account target) {
            if (operationBusy || target == null) return;
            Account current;
            try { current = store.Current(); }
            catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                RefreshUi();
                return;
            }
            if (current != null && current.Key == target.Key) return;

            string alias;
            state.Aliases.TryGetValue(target.Key, out alias);
            var shortTarget = !String.IsNullOrWhiteSpace(alias) ? alias : target.Email.Split('@')[0];
            var running = CodexClient.IsDesktopRunning();
            var hint = running
                ? L10n.T(state.Settings.AutoRestartDesktop ? "switch_hint_restart" : "switch_hint_manual")
                : "";
            var body = String.IsNullOrEmpty(hint) ? target.Email : (target.Email + "\n\n" + hint);

            window.ShowConfirm(shortTarget, body, L10n.T("btn_switch"), false, () => ExecuteSwitch(target, current));
        }

        private async void ExecuteSwitch(Account target, Account expectedCurrent) {
            if (operationBusy) return;
            operationBusy = true;
            statusMessage = "正在切换到 " + target.Email + "…";
            statusIsError = false;
            RefreshUi();

            try {
                await Task.Run(() => {
                    var shouldReopen = false;
                    if (state.Settings.AutoRestartDesktop) {
                        shouldReopen = CodexClient.CloseDesktop();
                        store.Switch(target, expectedCurrent, CodexClient.EnsureDesktopIdle, () => {
                            if (shouldReopen) CodexClient.OpenDesktop();
                        });
                    } else {
                        store.Switch(target, expectedCurrent, () => {}, () => {});
                    }
                });
                desktopRunning = CodexClient.IsDesktopRunning();
                statusMessage = "已切换到 " + target.Email;
                statusIsError = false;
                if (!window.IsVisible)
                    ShowBalloon("已切换账号", statusMessage, WinForms.ToolTipIcon.Info);
                var ignored = RefreshOneAsync(target);
            } catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                if (!window.IsVisible)
                    ShowBalloon("切换未完成", statusMessage, WinForms.ToolTipIcon.Warning);
            } finally {
                operationBusy = false;
                RefreshUi();
            }
        }

        private void DeleteAccount(Account account) {
            if (operationBusy || account == null) return;
            window.ShowConfirm("删除本地账号档案",
                "确定删除 “" + account.Label + "” 的本地离线凭据？\n\n此操作仅移除 CodexDock 保存的副本，不会影响你的 OpenAI 账号。",
                "删除档案", true, () => {
                    try {
                        store.Remove(account);
                        quotas.Remove(account.Key);
                        state.CachedQuotas.Remove(account.Key);
                        state.Aliases.Remove(account.Key);
                        state.CreditRecords.Remove(account.Key);
                        state.CreditFetchedAtUnix.Remove(account.Key);
                        state.EarlyObservations.Remove(account.Key);
                        state.ManualResets.RemoveAll(e => e.AccountKey == account.Key);
                        store.SaveState(state);
                        statusMessage = "已删除档案 " + account.Email;
                        statusIsError = false;
                    } catch (Exception err) {
                        statusMessage = ErrorMessage(err);
                        statusIsError = true;
                    }
                    RefreshUi();
                });
        }

        private void RenameAccount(Account account, string alias) {
            if (account == null) return;
            if (String.IsNullOrWhiteSpace(alias)) state.Aliases.Remove(account.Key);
            else state.Aliases[account.Key] = alias.Trim();
            store.SaveState(state);
            RefreshUi();
        }

        private void OnSettingsChanged(AppSettings updated) {
            state.Settings = updated ?? new AppSettings();
            L10n.SetLanguage(state.Settings.Language);
            store.SaveState(state);
            ConfigureAutoRefreshTimer();
            ConfigureGlobalHotkey();
            RefreshUi();
        }

        private void OnSetStartupEnabled(bool enable) {
            try {
                var exe = Assembly.GetExecutingAssembly().Location;
                StartupManager.SetEnabled(enable, exe);
                statusMessage = enable ? "已开启开机自启动" : "已关闭开机自启动";
                statusIsError = false;
            } catch (Exception err) {
                statusMessage = "设置开机自启动失败: " + err.Message;
                statusIsError = true;
            }
            RefreshUi();
        }

        private void OpenCodexDesktop() {
            try {
                CodexClient.OpenDesktop();
                desktopRunning = true;
                window.Hide();
            } catch (Exception err) {
                statusMessage = ErrorMessage(err);
                statusIsError = true;
                RefreshUi();
            }
        }

        private void OpenCodexHomeFolder() {
            try {
                Directory.CreateDirectory(store.Home);
                Process.Start(new ProcessStartInfo("explorer.exe", store.Home) { UseShellExecute = true });
            } catch (Exception err) {
                statusMessage = "无法打开目录: " + err.Message;
                statusIsError = true;
                RefreshUi();
            }
        }

        private string EffectiveRepoUrl() {
            return !String.IsNullOrWhiteSpace(state.Settings.RepoUrl)
                ? state.Settings.RepoUrl.Trim()
                : AppMeta.DefaultRepoUrl;
        }

        private void OnRepoUrlChanged(string url) {
            state.Settings.RepoUrl = url ?? "";
            store.SaveState(state);
            RefreshUi();
        }

        private void OpenGithubRepo() {
            var url = EffectiveRepoUrl();
            if (String.IsNullOrWhiteSpace(url)) {
                window.ShowRepoUrlDialog("", saved => OpenGithubRepo());
                return;
            }
            try {
                Process.Start(new ProcessStartInfo(GithubUpdater.NormalizeRepoUrl(url)) { UseShellExecute = true });
            } catch (Exception err) {
                statusMessage = err.Message;
                statusIsError = true;
                RefreshUi();
            }
        }

        private async Task MaybeAutoCheckUpdatesAsync() {
            if (releaseChecking || disposed) return;
            var url = EffectiveRepoUrl();
            if (String.IsNullOrWhiteSpace(url)) return;
            var nowUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);
            if (nowUnix - state.ReleaseCheckedAtUnix < 21600) return;
            if ((DateTime.UtcNow - lastReleaseAttemptUtc).TotalSeconds < 1800) return;

            lastReleaseAttemptUtc = DateTime.UtcNow;
            releaseChecking = true;
            try {
                var res = await GithubUpdater.CheckLatestAsync(url, lifetimeCts.Token);
                if (disposed || res == null || !res.Success || res.NoReleasesYet || String.IsNullOrEmpty(res.LatestVersion)) return;
                wpfApp.Dispatcher.BeginInvoke(new Action(() => {
                    state.LatestReleaseVersion = res.LatestVersion;
                    state.ReleaseCheckedAtUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);
                    store.SaveState(state);
                    RefreshUi();
                }));
            } catch {} finally {
                releaseChecking = false;
            }
        }

        private async Task CheckUpdatesAsync() {
            var url = EffectiveRepoUrl();
            if (String.IsNullOrWhiteSpace(url)) {
                window.ShowRepoUrlDialog("", saved => {
                    var ignored = CheckUpdatesAsync();
                });
                return;
            }
            if (releaseChecking) return;
            releaseChecking = true;
            lastReleaseAttemptUtc = DateTime.UtcNow;

            window.SetUpdateStatus(true, null, false, false, null);
            var res = await GithubUpdater.CheckLatestAsync(url, lifetimeCts.Token);
            releaseChecking = false;
            if (disposed) return;

            wpfApp.Dispatcher.BeginInvoke(new Action(() => {
                if (res.Success) {
                    if (res.NoReleasesYet) {
                        window.SetUpdateStatus(false, L10n.F("upd_none", AppMeta.Version), false, false, res.ReleaseUrl);
                    } else {
                        state.LatestReleaseVersion = res.LatestVersion ?? "";
                        state.ReleaseCheckedAtUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);
                        store.SaveState(state);
                        if (res.HasUpdate) {
                            window.SetUpdateStatus(false, L10n.F("upd_found", "v" + res.LatestVersion), true, false, res.ReleaseUrl);
                        } else {
                            window.SetUpdateStatus(false, L10n.F("upd_latest", AppMeta.Version), false, false, res.ReleaseUrl);
                        }
                    }
                    RefreshUi();
                } else {
                    window.SetUpdateStatus(false, L10n.F("upd_fail", res.ErrorMessage ?? "Error"), false, true, null);
                }
            }));
        }

        private void AddManualReset(string accountKey, int kind, long timestampUnix) {
            if (String.IsNullOrEmpty(accountKey) || timestampUnix <= 0) return;
            var id = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow) * 1000L + (DateTime.UtcNow.Millisecond % 1000);
            state.ManualResets.Add(new ManualResetEntry {
                Id = id,
                AccountKey = accountKey,
                Kind = kind,
                TimestampUnix = timestampUnix
            });
            store.SaveState(state);
            RefreshUi();
        }

        private void DeleteManualReset(long id) {
            state.ManualResets.RemoveAll(e => e.Id == id);
            store.SaveState(state);
            RefreshUi();
        }

        private void ProcessQuotaSuccess(Account account, AccountQuota priorQuota, AccountQuota liveQuota) {
            if (account == null || liveQuota == null) return;
            var key = account.Key;
            var nowUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);

            // Track early recovery observations separately from confirmed credit grants/redemptions
            if (priorQuota != null && priorQuota.Windows.Count > 0 && liveQuota.Windows.Count > 0) {
                var earlyRecovered = false;
                foreach (var prevW in priorQuota.Windows) {
                    if (prevW.ResetAtUnix <= nowUnix + 60) continue;
                    if (prevW.UsedPercent < 5.0) continue;
                    var curW = liveQuota.Windows.FirstOrDefault(w => w.WindowMinutes > 0 && prevW.WindowMinutes > 0
                        ? w.WindowMinutes == prevW.WindowMinutes
                        : String.Equals(w.Kind, prevW.Kind, StringComparison.Ordinal));
                    if (curW != null && curW.UsedPercent <= 1.0) {
                        earlyRecovered = true;
                        break;
                    }
                }
                if (earlyRecovered) {
                    List<long> obs;
                    if (!state.EarlyObservations.TryGetValue(key, out obs) || obs == null) {
                        obs = new List<long>();
                        state.EarlyObservations[key] = obs;
                    }
                    obs.Add(nowUnix);
                    while (obs.Count > 60) obs.RemoveAt(0);
                }
            }

            if (liveQuota.ResetCards.HasValue) {
                var priorCards = priorQuota != null ? priorQuota.ResetCards : null;
                long lastFetched;
                state.CreditFetchedAtUnix.TryGetValue(key, out lastFetched);
                if (priorCards != liveQuota.ResetCards || (nowUnix - lastFetched) > 3600) {
                    var capturedAcc = account;
                    var capturedNow = nowUnix;
                    Task.Run(async () => {
                        try {
                            var fetched = await CodexClient.FetchResetCreditsAsync(capturedAcc, lifetimeCts.Token).ConfigureAwait(false);
                            if (disposed || fetched == null) return;
                            wpfApp.Dispatcher.BeginInvoke(new Action(() => {
                                if (disposed) return;
                                List<ResetCreditRecord> records;
                                if (!state.CreditRecords.TryGetValue(key, out records) || records == null) {
                                    records = new List<ResetCreditRecord>();
                                    state.CreditRecords[key] = records;
                                }
                                foreach (var rec in fetched) {
                                    records.RemoveAll(r => r.Id == rec.Id);
                                    records.Add(rec);
                                }
                                while (records.Count > 200) records.RemoveAt(0);
                                state.CreditFetchedAtUnix[key] = capturedNow;
                                store.SaveState(state);
                                RefreshUi();
                            }));
                        } catch {}
                    });
                }
            }
        }

        private void ScanTelemetryAsync() {
            Task.Run(() => {
                try {
                    telemetry.ScanIncremental();
                    if (!disposed) {
                        wpfApp.Dispatcher.BeginInvoke(new Action(RefreshUi));
                    }
                } catch {}
            });
        }

        private void RecordRateSample(string key, AccountQuota q) {
            if (q == null || q.Windows.Count == 0) return;
            var nowUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);
            List<QuotaRateSample> list;
            if (!state.RateHistory.TryGetValue(key, out list) || list == null) {
                list = new List<QuotaRateSample>();
                state.RateHistory[key] = list;
            }
            var p = q.PrimaryWindow;
            var s = q.SecondaryWindow;
            var last = list.Count > 0 ? list[list.Count - 1] : null;
            if (last != null && (nowUnix - last.TimestampUnix) < 50) return;

            list.Add(new QuotaRateSample {
                TimestampUnix = nowUnix,
                PrimaryUsed = p != null ? p.UsedPercent : 0,
                PrimaryResetAt = p != null ? p.ResetAtUnix : 0,
                SecondaryUsed = s != null ? s.UsedPercent : 0,
                SecondaryResetAt = s != null ? s.ResetAtUnix : 0
            });
            while (list.Count > 48) list.RemoveAt(0);
        }

        private void UpdateWeeklyAnchor(string key, AccountQuota q) {
            if (q == null || q.SecondaryWindow == null || q.SecondaryWindow.ResetAtUnix <= 0) return;
            state.WeeklyAnchors[key] = q.SecondaryWindow.ResetAtUnix;
        }

        private void EvaluateNotifications(List<AccountViewItem> items, Account current) {
            if (items == null || items.Count == 0) return;
            var enabled = state.Settings.NotificationsEnabled;
            var threshold = state.Settings.LowQuotaThreshold;
            var nowUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);

            AccountViewItem bestAlternative = null;
            if (current != null) {
                bestAlternative = items
                    .Where(x => !x.Active && x.Quota != null && !x.Quota.AuthExpired && String.IsNullOrEmpty(x.Quota.ErrorMessage) && x.Quota.ScoreForSwitch() >= 40)
                    .OrderByDescending(x => x.Quota.ScoreForSwitch())
                    .FirstOrDefault();
            }

            foreach (var item in items) {
                var key = item.Account.Key;
                var q = item.Quota;
                if (q == null) continue;

                AccountQuota prev;
                prevNotifyQuotas.TryGetValue(key, out prev);
                var label = !String.IsNullOrWhiteSpace(item.Alias) ? item.Alias : item.Account.Email;

                if (q.AuthExpired) {
                    var tok = "expired:" + key;
                    if (enabled && !sentNotificationTokens.Contains(tok)) {
                        sentNotificationTokens.Add(tok);
                        ShowBalloon("登录授权已过期", label + " 的登录凭证已失效，请打开面板重新授权。", WinForms.ToolTipIcon.Warning);
                    }
                    prevNotifyQuotas[key] = q;
                    continue;
                }

                if (!String.IsNullOrEmpty(q.ErrorMessage)) {
                    prevNotifyQuotas[key] = q;
                    continue;
                }

                sentNotificationTokens.Remove("expired:" + key);

                // 1. Active account low / exhausted alerts
                if (item.Active && q.Windows.Count > 0) {
                    var minWin = q.Windows.OrderBy(w => w.RemainingPercent).FirstOrDefault();
                    if (minWin != null) {
                        var rem = minWin.RemainingPercent;
                        var wName = minWin.Duration.Replace("窗口", "").Trim();
                        var switchHint = bestAlternative != null
                            ? "；建议切换至 " + (!String.IsNullOrWhiteSpace(bestAlternative.Alias) ? bestAlternative.Alias : bestAlternative.Account.Email)
                            : "";

                        if (rem <= 0 || q.LimitReached || !q.Allowed) {
                            var exTok = "exhausted:" + key + ":" + minWin.ResetAtUnix;
                            if (enabled && !sentNotificationTokens.Contains(exTok)) {
                                sentNotificationTokens.Add(exTok);
                                var recoverStr = minWin.ResetAtUnix > 0 ? "，预计 " + minWin.FormatShortCountdown() + "恢复" : "";
                                ShowBalloon("当前账号额度已耗尽", label + " 的" + wName + "额度已用尽" + recoverStr + switchHint + "。", WinForms.ToolTipIcon.Warning);
                            }
                        } else if (rem <= threshold) {
                            var lowTok = "low:" + key + ":" + minWin.ResetAtUnix + ":" + threshold;
                            if (enabled && !sentNotificationTokens.Contains(lowTok)) {
                                sentNotificationTokens.Add(lowTok);
                                var recoverStr = minWin.ResetAtUnix > 0 ? "（" + minWin.FormatShortCountdown() + "重置）" : "";
                                ShowBalloon("当前账号额度偏低", label + " 的" + wName + "仅剩 " + rem.ToString("0.#", CultureInfo.InvariantCulture) + "%" + recoverStr + switchHint + "。", WinForms.ToolTipIcon.Warning);
                            }
                        }
                    }
                }

                // 2. Recovery & imminent reset alerts across all accounts
                if (state.Settings.NotifyRecovery) {
                    foreach (var w in q.Windows) {
                        var wName = w.Duration.Replace("窗口", "").Trim();
                        // Imminent recovery (<= 15 mins) when account is exhausted or <= 10%
                        if (w.RemainingPercent <= 10 && w.ResetAtUnix > nowUnix) {
                            var minsLeft = (w.ResetAtUnix - nowUnix) / 60.0;
                            if (minsLeft > 0 && minsLeft <= 15) {
                                var immTok = "imminent:" + key + ":" + w.Kind + ":" + w.ResetAtUnix;
                                if (enabled && !sentNotificationTokens.Contains(immTok)) {
                                    sentNotificationTokens.Add(immTok);
                                    var clock = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(w.ResetAtUnix).ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
                                    ShowBalloon("额度即将恢复", label + " 的" + wName + "额度将在 " + Math.Max(1, (int)Math.Ceiling(minsLeft)) + " 分钟后（" + clock + "）恢复。", WinForms.ToolTipIcon.Info);
                                }
                            }
                        }

                        // Actually recovered since previous snapshot
                        if (prev != null) {
                            var prevWin = prev.Windows.FirstOrDefault(pw => pw.Kind == w.Kind);
                            if (prevWin != null && (prevWin.RemainingPercent <= 15 || prev.LimitReached) && w.RemainingPercent >= 90 && !q.LimitReached) {
                                var recTok = "recovered:" + key + ":" + w.Kind + ":" + w.ResetAtUnix;
                                if (enabled && !sentNotificationTokens.Contains(recTok)) {
                                    sentNotificationTokens.Add(recTok);
                                    ShowBalloon("额度已恢复可用", label + " 的" + wName + "额度已重置（当前剩余 " + w.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%）。", WinForms.ToolTipIcon.Info);
                                }
                            }
                        }
                    }
                }

                prevNotifyQuotas[key] = q;
            }
        }

        private void ShowBalloon(string title, string text, WinForms.ToolTipIcon icon) {
            try {
                notifyIcon.ShowBalloonTip(4500, "CodexDock · " + title, text, icon);
            } catch {}
        }

        private void SendTestNotification() {
            Account cur; string w;
            var items = CollectItems(out cur, out w);
            var active = items.FirstOrDefault(x => x.Active);
            string body;
            if (active != null && active.Quota != null && active.Quota.PrimaryWindow != null) {
                var pw = active.Quota.PrimaryWindow;
                body = ShortNameFor(active) + " 当前 5h 剩余 " + pw.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%，预计 " + pw.FormatShortCountdown() + "重置。";
            } else {
                body = "通知功能工作正常！额度偏低、即将恢复或已重置时将自动提醒。";
            }
            ShowBalloon("通知测试", body, WinForms.ToolTipIcon.Info);
            statusMessage = "已发送测试通知到 Windows 通知中心";
            statusIsError = false;
            RefreshUi();
        }

        private static string ShortNameFor(AccountViewItem item) {
            return !String.IsNullOrWhiteSpace(item.Alias) ? item.Alias : item.Account.Email;
        }

        private Account SafeCurrent() {
            try { return store.Current(); }
            catch { return null; }
        }

        private void QuitApp() {
            lifetimeCts.Cancel();
            if (oauthCts != null) {
                try { oauthCts.Cancel(); } catch {}
            }
            Dispose();
            wpfApp.Shutdown();
        }

        private static string ErrorMessage(Exception error) {
            return error is UserError ? error.Message : "操作失败，请检查网络连接或本地权限。";
        }

        private static Icon ReadTrayIcon() {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.ico"))
                return new Icon(stream, WinForms.SystemInformation.SmallIconSize);
        }

        private static ImageSource ReadBrandImage() {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.ico")) {
                var dec = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                var best = dec.Frames.OrderByDescending(f => f.PixelWidth).First();
                best.Freeze();
                return best;
            }
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;
            autoRefreshTimer.Stop();
            if (hotkeyWindow != null) {
                try { hotkeyWindow.Dispose(); } catch {}
                hotkeyWindow = null;
            }
            CleanupOAuth();
            lifetimeCts.Cancel();
            lifetimeCts.Dispose();
            try { window.Close(); } catch {}
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            menu.Dispose();
            trayIcon.Dispose();
        }
    }

    internal sealed class GlobalHotkeyWindow : WinForms.NativeWindow, IDisposable {
        private const int HotkeyId = 0x4344;
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly Action onTriggered;
        private bool registered;
        private bool disposed;

        internal GlobalHotkeyWindow(Action onTriggered) {
            this.onTriggered = onTriggered;
            CreateHandle(new WinForms.CreateParams());
        }

        internal bool Apply(string spec) {
            if (disposed || Handle == IntPtr.Zero) return true;
            if (registered) {
                UnregisterHotKey(Handle, HotkeyId);
                registered = false;
            }
            if (String.IsNullOrEmpty(spec) || spec == "none") return true;

            uint mods;
            uint vk;
            if (!TryParse(spec, out mods, out vk)) return false;
            registered = RegisterHotKey(Handle, HotkeyId, mods | MOD_NOREPEAT, vk);
            return registered;
        }

        internal static string FormatDisplay(string spec) {
            if (String.IsNullOrWhiteSpace(spec) || spec == "none") return "";
            var parts = spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            var outParts = new List<string>();
            foreach (var raw in parts) {
                var p = raw.Trim().ToLowerInvariant();
                if (p == "ctrl" || p == "control") outParts.Add("Ctrl");
                else if (p == "alt") outParts.Add("Alt");
                else if (p == "shift") outParts.Add("Shift");
                else if (p == "space") outParts.Add("Space");
                else if (p == "oem3") outParts.Add("`");
                else outParts.Add(p.ToUpperInvariant());
            }
            return outParts.Count >= 2 ? String.Join("+", outParts.ToArray()) : "";
        }

        private static bool TryParse(string spec, out uint mods, out uint vk) {
            mods = 0;
            vk = 0;
            if (String.IsNullOrWhiteSpace(spec) || spec == "none") return false;
            var parts = spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            string keyPart = null;
            foreach (var raw in parts) {
                var p = raw.Trim().ToLowerInvariant();
                if (p == "ctrl" || p == "control") mods |= MOD_CONTROL;
                else if (p == "alt") mods |= MOD_ALT;
                else if (p == "shift") mods |= MOD_SHIFT;
                else keyPart = p;
            }
            if (mods == 0 || String.IsNullOrEmpty(keyPart)) return false;
            if (keyPart.Length == 1) {
                var ch = Char.ToUpperInvariant(keyPart[0]);
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) {
                    vk = (uint)ch;
                    return true;
                }
            }
            if (keyPart.StartsWith("f", StringComparison.Ordinal) && keyPart.Length >= 2) {
                int fn;
                if (Int32.TryParse(keyPart.Substring(1), out fn) && fn >= 1 && fn <= 12) {
                    vk = (uint)(0x70 + fn - 1);
                    return true;
                }
            }
            if (keyPart == "space") { vk = 0x20; return true; }
            if (keyPart == "oem3" || keyPart == "`") { vk = 0xC0; return true; }
            return false;
        }

        protected override void WndProc(ref WinForms.Message m) {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId) {
                if (onTriggered != null) onTriggered();
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;
            if (Handle != IntPtr.Zero) {
                if (registered) {
                    UnregisterHotKey(Handle, HotkeyId);
                    registered = false;
                }
                DestroyHandle();
            }
        }
    }
}
