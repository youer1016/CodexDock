using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace CodexDock {
    internal sealed class AccountViewItem {
        internal Account Account;
        internal string Alias;
        internal bool Active;
        internal bool Saved;
        internal bool Refreshing;
        internal AccountQuota Quota;
        internal QuotaBurnAnalysis Burn;
        internal Color AccentColor;
    }

    internal sealed class ThemePalette {
        internal bool IsDark;
        internal Brush ShellBg;
        internal Brush ShellBorder;
        internal Brush Divider;
        internal Brush SubtleSurface;
        internal Brush ActiveRowTint;
        internal Brush TrackBg;
        internal Brush TextPrimary;
        internal Brush TextSecondary;
        internal Brush TextMuted;
        internal Brush Accent;
        internal Brush AccentHover;
        internal Brush AccentSoft;
        internal Brush AccentText;
        internal Brush Green;
        internal Brush GreenText;
        internal Brush Orange;
        internal Brush OrangeText;
        internal Brush Red;
        internal Brush RedSoft;
        internal Brush RedText;
        internal Brush HoverGhostBg;
        internal Brush ActiveGhostBg;
        internal Brush BtnBg;
        internal Brush BtnHover;
        internal Brush BtnBorder;
        internal Brush SwitchOffBg;
        internal Brush OverlayBackdrop;

        internal static ThemePalette Create(string themeSetting) {
            bool dark;
            if (themeSetting == "dark") dark = true;
            else if (themeSetting == "light") dark = false;
            else dark = IsWindowsDarkMode();

            if (dark) {
                return new ThemePalette {
                    IsDark = true,
                    ShellBg = BrushOf("#1A1A1C"),
                    ShellBorder = BrushOf("#2F2F33"),
                    Divider = BrushOf("#2A2A2E"),
                    SubtleSurface = BrushOf("#232326"),
                    ActiveRowTint = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)),
                    TrackBg = BrushOf("#323237"),
                    TextPrimary = BrushOf("#F4F4F5"),
                    TextSecondary = BrushOf("#A1A1AA"),
                    TextMuted = BrushOf("#71717A"),
                    Accent = BrushOf("#E4E4E7"),
                    AccentHover = BrushOf("#FFFFFF"),
                    AccentSoft = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
                    AccentText = BrushOf("#F4F4F5"),
                    Green = BrushOf("#30D158"),
                    GreenText = BrushOf("#32D74B"),
                    Orange = BrushOf("#FF9F0A"),
                    OrangeText = BrushOf("#FFB340"),
                    Red = BrushOf("#FF453A"),
                    RedSoft = new SolidColorBrush(Color.FromArgb(34, 255, 69, 58)),
                    RedText = BrushOf("#FF6961"),
                    HoverGhostBg = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)),
                    ActiveGhostBg = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                    BtnBg = BrushOf("#262629"),
                    BtnHover = BrushOf("#313136"),
                    BtnBorder = BrushOf("#38383E"),
                    SwitchOffBg = BrushOf("#3F3F46"),
                    OverlayBackdrop = new SolidColorBrush(Color.FromArgb(145, 0, 0, 0))
                };
            }

            return new ThemePalette {
                IsDark = false,
                ShellBg = BrushOf("#FAFAFA"),
                ShellBorder = BrushOf("#E2E2E6"),
                Divider = BrushOf("#EBEBEF"),
                SubtleSurface = BrushOf("#F3F3F6"),
                ActiveRowTint = new SolidColorBrush(Color.FromArgb(10, 0, 0, 0)),
                TrackBg = BrushOf("#E4E4E9"),
                TextPrimary = BrushOf("#18181B"),
                TextSecondary = BrushOf("#52525B"),
                TextMuted = BrushOf("#8A8A93"),
                Accent = BrushOf("#18181B"),
                AccentHover = BrushOf("#27272A"),
                AccentSoft = new SolidColorBrush(Color.FromArgb(14, 24, 24, 27)),
                AccentText = BrushOf("#18181B"),
                Green = BrushOf("#28B84D"),
                GreenText = BrushOf("#1F8E3D"),
                Orange = BrushOf("#F08C00"),
                OrangeText = BrushOf("#C45B00"),
                Red = BrushOf("#E53935"),
                RedSoft = new SolidColorBrush(Color.FromArgb(20, 229, 57, 53)),
                RedText = BrushOf("#C62828"),
                HoverGhostBg = new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)),
                ActiveGhostBg = new SolidColorBrush(Color.FromArgb(26, 0, 0, 0)),
                BtnBg = BrushOf("#FFFFFF"),
                BtnHover = BrushOf("#F0F0F4"),
                BtnBorder = BrushOf("#DCDCE2"),
                SwitchOffBg = BrushOf("#D4D4D8"),
                OverlayBackdrop = new SolidColorBrush(Color.FromArgb(88, 16, 16, 20))
            };
        }

        private static bool IsWindowsDarkMode() {
            try {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false)) {
                    if (key == null) return false;
                    var val = key.GetValue("AppsUseLightTheme");
                    if (val is int) return (int)val == 0;
                }
            } catch {}
            return false;
        }

        internal static SolidColorBrush BrushOf(string hex) {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }

    internal sealed class MainWindow : Window {
        private static readonly FontFamily SansFont = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
        private readonly ImageSource logoSource;
        private readonly Grid rootHost = new Grid();
        private readonly Border shellBorder = new Border();
        private readonly Grid shellGrid = new Grid();
        private readonly ScrollViewer listScroller = new ScrollViewer();
        private readonly StackPanel cardsPanel = new StackPanel();
        private readonly Border statusBanner = new Border();
        private readonly TextBlock statusText = new TextBlock();
        private readonly Grid overlayHost = new Grid();
        private readonly Canvas hintCanvas = new Canvas { IsHitTestVisible = false, ClipToBounds = false };
        private readonly Border hintBox = new Border {
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 15, ShadowDepth = 3, Opacity = 0.16 }
        };

        private ThemePalette palette;
        private bool pinned;
        private bool modalOpen;
        private bool recordingHotkey;
        private bool checkingUpdate;
        private string updateStatusMsg;
        private bool updateHasNew;
        private bool updateIsError;
        private string updateReleaseUrl;
        private int activeTab;
        private int pendingAnimDir;
        private bool pendingSubFade;
        private bool desktopRunning;
        private bool busy;
        private List<AccountViewItem> currentItems = new List<AccountViewItem>();
        private AppSettings currentSettings = new AppSettings();
        private string currentHome = "";
        private string currentCliInfo = "";
        private string currentMessage;
        private bool currentMessageIsError;
        private int maxWorkingDip = 900;
        private TelemetryStore telemetryStore;
        private Dictionary<string, long> currentWeeklyAnchors = new Dictionary<string, long>();
        private Dictionary<string, List<ResetCreditRecord>> currentCreditRecords = new Dictionary<string, List<ResetCreditRecord>>();
        private Dictionary<string, List<long>> currentEarlyObservations = new Dictionary<string, List<long>>();
        private List<ManualResetEntry> currentManualResets = new List<ManualResetEntry>();
        private string latestReleaseVersion = "";
        private string selectedVizAccountKey;
        private bool ganttWeeklyMode;
        private DateTime calendarMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        private DateTime? selectedCalendarDate;
        private OAuthLoginSession activeOAuth;
        private TextBox oauthUrlInput;
        private TextBlock oauthHintLabel;
        private string lastOAuthStatusMessage;
        private System.Drawing.Point? lastAnchorPhysical;

        internal Action RefreshAllRequested;
        internal Action AddAccountRequested;
        internal Action CancelOAuthRequested;
        internal Func<string, string> SubmitOAuthCallbackRequested;
        internal Action SaveCurrentRequested;
        internal Action ImportFileRequested;
        internal Action ScanCodexAccountsRequested;
        internal Action OpenCodexRequested;
        internal Action OpenCodexHomeRequested;
        internal Action QuitRequested;
        internal Action<Account> SwitchAccountRequested;
        internal Action<Account> RefreshOneRequested;
        internal Action<Account> ReloginAccountRequested;
        internal Action<Account> DeleteAccountRequested;
        internal Action<Account, string> RenameAccountRequested;
        internal Action<AppSettings> SettingsChanged;
        internal Action TestNotificationRequested;
        internal Func<bool> GetStartupEnabled;
        internal Action<bool> SetStartupEnabled;
        internal Action CheckUpdateRequested;
        internal Action OpenRepoRequested;
        internal Action<string> RepoUrlChanged;
        internal Action<string, int, long> AddManualResetRequested;
        internal Action<long> DeleteManualResetRequested;

        internal MainWindow(ImageSource logo) {
            logoSource = logo;
            Title = "CodexDock";
            Width = 456;
            SizeToContent = SizeToContent.Height;
            MaxHeight = 1040;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;

            shellBorder.Margin = new Thickness(12);
            shellBorder.CornerRadius = new CornerRadius(12);
            shellBorder.BorderThickness = new Thickness(1);
            shellBorder.Effect = new DropShadowEffect {
                Color = Colors.Black,
                BlurRadius = 26,
                ShadowDepth = 5,
                Opacity = 0.18
            };

            shellBorder.Child = shellGrid;
            rootHost.Children.Add(shellBorder);
            overlayHost.Visibility = Visibility.Collapsed;
            rootHost.Children.Add(overlayHost);
            hintCanvas.Children.Add(hintBox);
            rootHost.Children.Add(hintCanvas);
            Content = rootHost;

            listScroller.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            listScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            listScroller.MaxHeight = 840;
            listScroller.PanningMode = PanningMode.VerticalOnly;
            listScroller.Content = cardsPanel;
            listScroller.ScrollChanged += (s, e) => HideHoverHint();
            MouseLeave += (s, e) => HideHoverHint();

            SizeChanged += (s, e) => {
                if (IsVisible && lastAnchorPhysical.HasValue) ClampPositionToAnchor(lastAnchorPhysical.Value);
            };
            Deactivated += (s, e) => {
                recordingHotkey = false;
                if (!pinned && !modalOpen && activeOAuth == null) Hide();
            };
            PreviewKeyDown += (s, e) => {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                var mods = Keyboard.Modifiers;
                if (recordingHotkey) {
                    if (key == Key.Escape) {
                        recordingHotkey = false;
                        Rebuild();
                    } else if (key == Key.Back || key == Key.Delete) {
                        recordingHotkey = false;
                        currentSettings.ToggleHotkey = "none";
                        if (SettingsChanged != null) SettingsChanged(currentSettings);
                        Rebuild();
                    } else {
                        var spec = TryFormatHotkeySpec(mods, key);
                        if (!String.IsNullOrEmpty(spec)) {
                            recordingHotkey = false;
                            currentSettings.ToggleHotkey = spec;
                            if (SettingsChanged != null) SettingsChanged(currentSettings);
                            Rebuild();
                        }
                    }
                    e.Handled = true;
                    return;
                }
                if (key == Key.Escape) {
                    if (modalOpen) {
                        CloseOverlay();
                        e.Handled = true;
                    } else if (activeTab != 0) {
                        SwitchTab(0);
                        e.Handled = true;
                    } else if (activeOAuth == null) {
                        Hide();
                        e.Handled = true;
                    }
                } else if (key == Key.F5 || (mods == ModifierKeys.Control && key == Key.R)) {
                    if (!modalOpen && !busy && RefreshAllRequested != null) RefreshAllRequested();
                    e.Handled = true;
                } else if (mods == ModifierKeys.Control && key == Key.Tab) {
                    if (!modalOpen) SwitchTab((activeTab + 1) % 3);
                    e.Handled = true;
                } else if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.Tab) {
                    if (!modalOpen) SwitchTab((activeTab + 2) % 3);
                    e.Handled = true;
                } else if ((mods == ModifierKeys.Control || mods == ModifierKeys.Alt) && (key == Key.D1 || key == Key.NumPad1)) {
                    if (!modalOpen) SwitchTab(0);
                    e.Handled = true;
                } else if ((mods == ModifierKeys.Control || mods == ModifierKeys.Alt) && (key == Key.D2 || key == Key.NumPad2)) {
                    if (!modalOpen) SwitchTab(1);
                    e.Handled = true;
                } else if ((mods == ModifierKeys.Control || mods == ModifierKeys.Alt) && (key == Key.D3 || key == Key.NumPad3)) {
                    if (!modalOpen) SwitchTab(2);
                    e.Handled = true;
                }
            };
        }

        internal void Present(System.Drawing.Point anchorPhysical) {
            lastAnchorPhysical = anchorPhysical;
            UpdateLayout();
            ClampPositionToAnchor(anchorPhysical);

            if (!VisibleOrShowing()) {
                shellBorder.Opacity = 0;
                var tt = new TranslateTransform(0, 6);
                shellBorder.RenderTransform = tt;
                Show();
                Activate();
                var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)) {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                var slide = new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(150)) {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                shellBorder.BeginAnimation(OpacityProperty, fade);
                tt.BeginAnimation(TranslateTransform.YProperty, slide);
            } else {
                Activate();
            }
        }

        private void ClampPositionToAnchor(System.Drawing.Point anchorPhysical) {
            var screen = System.Windows.Forms.Screen.FromPoint(anchorPhysical);
            var area = screen.WorkingArea;

            double scaleX = 1.0;
            double scaleY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null) {
                scaleX = source.CompositionTarget.TransformToDevice.M11;
                scaleY = source.CompositionTarget.TransformToDevice.M22;
            } else {
                using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) {
                    scaleX = g.DpiX / 96.0;
                    scaleY = g.DpiY / 96.0;
                }
            }

            var areaLeft = area.Left / scaleX;
            var areaTop = area.Top / scaleY;
            var areaRight = area.Right / scaleX;
            var areaBottom = area.Bottom / scaleY;
            var anchorX = anchorPhysical.X / scaleX;
            var anchorY = anchorPhysical.Y / scaleY;

            var winW = ActualWidth > 0 ? ActualWidth : Width;
            var winH = ActualHeight > 0 ? ActualHeight : 480;

            var x = anchorX - winW + 40;
            if (x + winW > areaRight - 4) x = areaRight - winW - 4;
            if (x < areaLeft + 4) x = areaLeft + 4;

            var y = anchorY - winH - 4;
            if (y < areaTop + 4) y = Math.Min(anchorY + 8, areaBottom - winH - 4);
            if (y < areaTop + 4) y = areaTop + 4;

            Left = x;
            Top = y;
        }

        private bool VisibleOrShowing() {
            return IsVisible && Visibility == Visibility.Visible;
        }

        internal void UpdateData(
            IList<AccountViewItem> items,
            AppSettings settings,
            bool isDesktopRunning,
            bool isBusy,
            string codexHome,
            string cliInfo,
            string message,
            bool isError,
            int maxWorkingHeightDip,
            TelemetryStore telemetry,
            Dictionary<string, long> weeklyAnchors,
            Dictionary<string, List<ResetCreditRecord>> creditRecords,
            Dictionary<string, List<long>> earlyObservations,
            List<ManualResetEntry> manualResets,
            string latestRelease) {
            currentItems = items != null ? items.ToList() : new List<AccountViewItem>();
            currentSettings = settings ?? new AppSettings();
            desktopRunning = isDesktopRunning;
            busy = isBusy;
            currentHome = codexHome ?? "";
            currentCliInfo = cliInfo ?? "";
            currentMessage = message;
            currentMessageIsError = isError;
            telemetryStore = telemetry;
            currentWeeklyAnchors = weeklyAnchors ?? new Dictionary<string, long>();
            currentCreditRecords = creditRecords ?? new Dictionary<string, List<ResetCreditRecord>>();
            currentEarlyObservations = earlyObservations ?? new Dictionary<string, List<long>>();
            currentManualResets = manualResets ?? new List<ManualResetEntry>();
            latestReleaseVersion = latestRelease ?? "";

            maxWorkingDip = maxWorkingHeightDip > 300 ? maxWorkingHeightDip : 900;
            MaxHeight = Math.Max(640, maxWorkingDip - 12);
            listScroller.MaxHeight = Math.Max(360, maxWorkingDip - 180);

            Rebuild();
        }

        internal void ShowOAuthWaiting(OAuthLoginSession session, string statusMsg) {
            activeOAuth = session;
            lastOAuthStatusMessage = statusMsg;
            modalOpen = true;
            BuildOAuthOverlay();
            if (!IsVisible) Show();
            Activate();
        }

        internal void UpdateOAuthStatus(string statusMsg) {
            lastOAuthStatusMessage = statusMsg;
            if (oauthHintLabel != null) oauthHintLabel.Text = statusMsg ?? "";
        }

        internal void CloseOAuthWaiting() {
            activeOAuth = null;
            CloseOverlay();
        }

        internal void ShowConfirm(string title, string message, string confirmText, bool danger, Action onConfirm) {
            modalOpen = true;
            palette = ThemePalette.Create(currentSettings.Theme);
            var card = CreateOverlayCard(title);

            card.Children.Add(new TextBlock {
                Text = message,
                FontFamily = SansFont,
                FontSize = 12.5,
                Foreground = palette.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 19,
                Margin = new Thickness(0, 8, 0, 16)
            });

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = CreateFlatButton("取消", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(14, 6, 14, 6));
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => CloseOverlay();

            var okBg = danger ? palette.Red : palette.Accent;
            var okHover = danger ? ThemePalette.BrushOf("#B71C1C") : palette.AccentHover;
            var okFg = danger ? Brushes.White : (palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White);
            var okBtn = CreateFlatButton(confirmText, okBg, okHover, okBg, okFg, 12, new Thickness(15, 6, 15, 6));
            okBtn.FontWeight = FontWeights.SemiBold;
            okBtn.Click += (s, e) => {
                CloseOverlay();
                if (onConfirm != null) onConfirm();
            };

            actions.Children.Add(cancelBtn);
            actions.Children.Add(okBtn);
            card.Children.Add(actions);

            ShowOverlayCard(card);
        }

        internal void SetUpdateStatus(bool checking, string msg, bool hasNew, bool isError, string releaseUrl) {
            checkingUpdate = checking;
            updateStatusMsg = msg;
            updateHasNew = hasNew;
            updateIsError = isError;
            updateReleaseUrl = releaseUrl;
            Rebuild();
        }

        internal void ShowRepoUrlDialog(string currentUrl, Action<string> onAfterSave) {
            modalOpen = true;
            palette = ThemePalette.Create(currentSettings.Theme);
            var card = CreateOverlayCard(L10n.T("btn_set_repo"));

            card.Children.Add(new TextBlock {
                Text = L10n.T("repo_unset"),
                FontFamily = SansFont,
                FontSize = 11.5,
                Foreground = palette.TextMuted,
                Margin = new Thickness(0, 4, 0, 10)
            });

            var box = CreateStyledTextBox(currentUrl ?? "", "https://github.com/username/CodexDock");
            box.Margin = new Thickness(0, 0, 0, 16);
            card.Children.Add(box);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = CreateFlatButton(L10n.T("hotkey_off") == "未设置" ? "取消" : "Cancel", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(13, 6, 13, 6));
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => CloseOverlay();

            var saveFg = palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White;
            var saveBtn = CreateFlatButton("OK", palette.Accent, palette.AccentHover, palette.Accent, saveFg, 12, new Thickness(16, 6, 16, 6));
            saveBtn.FontWeight = FontWeights.SemiBold;
            saveBtn.Click += (s, e) => {
                var val = GithubUpdater.NormalizeRepoUrl(box.Text ?? "");
                CloseOverlay();
                currentSettings.RepoUrl = val;
                if (RepoUrlChanged != null) RepoUrlChanged(val);
                if (onAfterSave != null && !String.IsNullOrEmpty(val)) onAfterSave(val);
            };

            actions.Children.Add(cancelBtn);
            actions.Children.Add(saveBtn);
            card.Children.Add(actions);

            ShowOverlayCard(card);
            box.Focus();
            box.SelectAll();
        }

        internal void ShowRenameDialog(Account account, string currentAlias) {
            modalOpen = true;
            palette = ThemePalette.Create(currentSettings.Theme);
            var card = CreateOverlayCard("账号备注名");

            card.Children.Add(new TextBlock {
                Text = account.Email,
                FontFamily = SansFont,
                FontSize = 12,
                Foreground = palette.TextMuted,
                Margin = new Thickness(0, 4, 0, 12)
            });

            var box = CreateStyledTextBox(currentAlias ?? "", "例如：主力号 / 工作号 / 备用");
            box.Margin = new Thickness(0, 0, 0, 16);
            card.Children.Add(box);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var clearBtn = CreateFlatButton("清除", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextSecondary, 12, new Thickness(12, 6, 12, 6));
            clearBtn.Margin = new Thickness(0, 0, 8, 0);
            clearBtn.Click += (s, e) => {
                CloseOverlay();
                if (RenameAccountRequested != null) RenameAccountRequested(account, "");
            };

            var cancelBtn = CreateFlatButton("取消", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(13, 6, 13, 6));
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => CloseOverlay();

            var saveFg = palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White;
            var saveBtn = CreateFlatButton("保存", palette.Accent, palette.AccentHover, palette.Accent, saveFg, 12, new Thickness(15, 6, 15, 6));
            saveBtn.FontWeight = FontWeights.SemiBold;
            saveBtn.Click += (s, e) => {
                var val = box.Text != null ? box.Text.Trim() : "";
                CloseOverlay();
                if (RenameAccountRequested != null) RenameAccountRequested(account, val);
            };

            actions.Children.Add(clearBtn);
            actions.Children.Add(cancelBtn);
            actions.Children.Add(saveBtn);
            card.Children.Add(actions);

            ShowOverlayCard(card);
            box.Focus();
            box.SelectAll();
        }

        private void BuildOAuthOverlay() {
            palette = ThemePalette.Create(currentSettings.Theme);
            var card = CreateOverlayCard("连接 OpenAI 账号");

            oauthHintLabel = new TextBlock {
                Text = lastOAuthStatusMessage ?? "已在浏览器中打开 OpenAI 登录页面，授权完成后将自动保存并拉取用量。",
                FontFamily = SansFont,
                FontSize = 12.5,
                Foreground = palette.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18,
                Margin = new Thickness(0, 8, 0, 10)
            };
            card.Children.Add(oauthHintLabel);

            card.Children.Add(new TextBlock {
                Text = "若当前浏览器已登录其他账号，可复制链接到无痕窗口打开。",
                FontFamily = SansFont,
                FontSize = 11.5,
                Foreground = palette.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var quickRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            var copyBtn = CreateFlatButton("复制登录链接", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(11, 5.5, 11, 5.5));
            copyBtn.FontWeight = FontWeights.SemiBold;
            copyBtn.Margin = new Thickness(0, 0, 8, 0);
            copyBtn.Click += (s, e) => {
                if (activeOAuth != null) {
                    try {
                        Clipboard.SetText(activeOAuth.AuthorizeUrl);
                        copyBtn.Content = "已复制";
                    } catch {}
                }
            };

            var reopenBtn = CreateFlatButton("重新打开浏览器", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextSecondary, 12, new Thickness(11, 5.5, 11, 5.5));
            reopenBtn.Click += (s, e) => {
                if (activeOAuth != null) {
                    try { Process.Start(new ProcessStartInfo(activeOAuth.AuthorizeUrl) { UseShellExecute = true }); } catch {}
                }
            };
            quickRow.Children.Add(copyBtn);
            quickRow.Children.Add(reopenBtn);
            card.Children.Add(quickRow);

            card.Children.Add(new TextBlock {
                Text = "备用方式：如未自动回调，可粘贴跳转后的 localhost:1455/... 完整地址：",
                FontFamily = SansFont,
                FontSize = 11.5,
                Foreground = palette.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            oauthUrlInput = CreateStyledTextBox("", "粘贴 http://localhost:1455/auth/callback?code=...");
            oauthUrlInput.Margin = new Thickness(0, 0, 0, 14);
            card.Children.Add(oauthUrlInput);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = CreateFlatButton("取消", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(13, 6, 13, 6));
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => {
                if (CancelOAuthRequested != null) CancelOAuthRequested();
            };

            var okFg = palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White;
            var submitBtn = CreateFlatButton("确认回调", palette.Accent, palette.AccentHover, palette.Accent, okFg, 12, new Thickness(14, 6, 14, 6));
            submitBtn.FontWeight = FontWeights.SemiBold;
            submitBtn.Click += (s, e) => {
                if (SubmitOAuthCallbackRequested != null) {
                    var err = SubmitOAuthCallbackRequested(oauthUrlInput.Text);
                    if (!String.IsNullOrEmpty(err)) oauthHintLabel.Text = err;
                }
            };

            actions.Children.Add(cancelBtn);
            actions.Children.Add(submitBtn);
            card.Children.Add(actions);

            ShowOverlayCard(card);
        }

        private StackPanel CreateOverlayCard(string title) {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock {
                Text = title,
                FontFamily = SansFont,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary
            });
            return stack;
        }

        private void ShowOverlayCard(StackPanel inner) {
            overlayHost.Children.Clear();
            var backdrop = new Border {
                Margin = new Thickness(12),
                CornerRadius = new CornerRadius(12),
                Background = palette.OverlayBackdrop
            };
            var box = new Border {
                Background = palette.ShellBg,
                BorderBrush = palette.ShellBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(24),
                VerticalAlignment = VerticalAlignment.Center,
                Child = inner,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 4, Opacity = 0.22 }
            };
            backdrop.Child = box;
            overlayHost.Children.Add(backdrop);
            overlayHost.Visibility = Visibility.Visible;
        }

        private void CloseOverlay() {
            modalOpen = false;
            overlayHost.Visibility = Visibility.Collapsed;
            overlayHost.Children.Clear();
            oauthUrlInput = null;
            oauthHintLabel = null;
        }

        private void HideHoverHint() {
            if (hintBox.Visibility != Visibility.Collapsed) {
                hintBox.Visibility = Visibility.Collapsed;
                hintBox.Child = null;
            }
        }

        private void ShowHoverHint(string text, Point posInRoot, bool isHelpCard) {
            if (!isHelpCard && String.IsNullOrEmpty(text)) {
                HideHoverHint();
                return;
            }

            if (isHelpCard) {
                var helpStack = new StackPanel();
                helpStack.Children.Add(new TextBlock {
                    Text = L10n.T("btn_save_cur"), FontFamily = SansFont, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = palette.TextPrimary
                });
                helpStack.Children.Add(new TextBlock {
                    Text = L10n.T("help_save_desc"), FontFamily = SansFont, FontSize = 11.5, Foreground = palette.TextPrimary,
                    TextWrapping = TextWrapping.Wrap, LineHeight = 17, Margin = new Thickness(0, 2, 0, 8)
                });
                helpStack.Children.Add(new TextBlock {
                    Text = L10n.T("btn_import"), FontFamily = SansFont, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = palette.TextPrimary
                });
                helpStack.Children.Add(new TextBlock {
                    Text = L10n.T("help_import_desc"), FontFamily = SansFont, FontSize = 11.5, Foreground = palette.TextPrimary,
                    TextWrapping = TextWrapping.Wrap, LineHeight = 17, Margin = new Thickness(0, 2, 0, 0)
                });

                hintBox.Width = 258;
                hintBox.ClearValue(FrameworkElement.MaxWidthProperty);
                hintBox.Background = palette.ShellBg;
                hintBox.BorderBrush = palette.ShellBorder;
                hintBox.BorderThickness = new Thickness(1);
                hintBox.CornerRadius = new CornerRadius(12);
                hintBox.Padding = new Thickness(13, 11, 13, 11);
                hintBox.Child = helpStack;
                hintBox.Measure(new Size(258, Double.PositiveInfinity));
            } else {
                var tb = new TextBlock {
                    Text = text,
                    FontFamily = SansFont,
                    FontSize = 11,
                    Foreground = palette.ShellBg,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 16.5
                };
                hintBox.ClearValue(FrameworkElement.WidthProperty);
                hintBox.MaxWidth = 340;
                hintBox.Background = palette.TextPrimary;
                hintBox.BorderBrush = Brushes.Transparent;
                hintBox.BorderThickness = new Thickness(0);
                hintBox.CornerRadius = new CornerRadius(7);
                hintBox.Padding = new Thickness(9, 6, 9, 6);
                hintBox.Child = tb;
                hintBox.Measure(new Size(340, Double.PositiveInfinity));
            }

            var w = hintBox.DesiredSize.Width;
            var h = hintBox.DesiredSize.Height;
            var maxW = rootHost.ActualWidth > 0 ? rootHost.ActualWidth : Width;
            var maxH = rootHost.ActualHeight > 0 ? rootHost.ActualHeight : Height;
            var left = Math.Max(6.0, Math.Min(posInRoot.X + 10.0, maxW - w - 6.0));
            var top = posInRoot.Y > h + 16.0 ? posInRoot.Y - h - 10.0 : posInRoot.Y + 12.0;
            top = Math.Max(6.0, Math.Min(top, maxH - h - 6.0));

            Canvas.SetLeft(hintBox, left);
            Canvas.SetTop(hintBox, top);
            hintBox.Visibility = Visibility.Visible;
        }

        private void AttachHoverHint(FrameworkElement el, Func<string> textProvider, bool isHelpCard) {
            el.MouseEnter += (s, e) => {
                var txt = textProvider != null ? textProvider() : null;
                ShowHoverHint(txt, e.GetPosition(rootHost), isHelpCard);
            };
            el.MouseMove += (s, e) => {
                var txt = textProvider != null ? textProvider() : null;
                ShowHoverHint(txt, e.GetPosition(rootHost), isHelpCard);
            };
            el.MouseLeave += (s, e) => HideHoverHint();
        }

        private void Rebuild() {
            HideHoverHint();
            L10n.SetLanguage(currentSettings.Language);
            palette = ThemePalette.Create(currentSettings.Theme);
            shellBorder.Background = palette.ShellBg;
            shellBorder.BorderBrush = palette.ShellBorder;

            var scrollOffset = listScroller.VerticalOffset;
            var oldScrollParent = listScroller.Parent as Panel;
            if (oldScrollParent != null) oldScrollParent.Children.Remove(listScroller);
            var oldStatusParent = statusBanner.Parent as Panel;
            if (oldStatusParent != null) oldStatusParent.Children.Remove(statusBanner);
            shellGrid.Children.Clear();
            shellGrid.RowDefinitions.Clear();

            shellGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shellGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shellGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            shellGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shellGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = BuildHeader();
            Grid.SetRow(header, 0);
            shellGrid.Children.Add(header);

            var tabs = BuildUnderlineTabBar();
            Grid.SetRow(tabs, 1);
            shellGrid.Children.Add(tabs);

            var contentContainer = new Grid { ClipToBounds = true };
            if (activeTab == 2) {
                var settingsBody = BuildSettingsView();
                contentContainer.Children.Add(settingsBody);
            } else if (activeTab == 1) {
                var vizBody = BuildVisualizationView();
                contentContainer.Children.Add(vizBody);
            } else {
                var accGrid = new Grid();
                accGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                accGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                accGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                BuildAccountRows();
                Grid.SetRow(listScroller, 0);
                accGrid.Children.Add(listScroller);
                var status = BuildStatusStrip();
                Grid.SetRow(status, 1);
                accGrid.Children.Add(status);
                var footer = BuildFooter();
                Grid.SetRow(footer, 2);
                accGrid.Children.Add(footer);
                contentContainer.Children.Add(accGrid);
            }

            Grid.SetRow(contentContainer, 2);
            Grid.SetRowSpan(contentContainer, 3);
            shellGrid.Children.Add(contentContainer);

            if (pendingAnimDir != 0) {
                var dir = pendingAnimDir;
                pendingAnimDir = 0;
                pendingSubFade = false;
                AnimateRegion(contentContainer, dir * 18.0, 210);
            } else if (pendingSubFade) {
                pendingSubFade = false;
                AnimateRegion(contentContainer, 0, 150);
            }

            if (activeTab == 0 && scrollOffset > 0)
                listScroller.ScrollToVerticalOffset(scrollOffset);
        }

        private void SwitchTab(int nextTab) {
            if (activeTab == nextTab) return;
            recordingHotkey = false;
            pendingAnimDir = nextTab > activeTab ? 1 : -1;
            activeTab = nextTab;
            Rebuild();
        }

        private static void AnimateRegion(UIElement el, double fromX, int durationMs) {
            el.Opacity = 0;
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(durationMs)) {
                EasingFunction = new ExponentialEase { Exponent = 4, EasingMode = EasingMode.EaseOut }
            };
            el.BeginAnimation(OpacityProperty, fade);
            if (Math.Abs(fromX) > 0.1) {
                var tt = new TranslateTransform(fromX, 0);
                el.RenderTransform = tt;
                var slide = new DoubleAnimation(fromX, 0, TimeSpan.FromMilliseconds(durationMs + 20)) {
                    EasingFunction = new ExponentialEase { Exponent = 4.5, EasingMode = EasingMode.EaseOut }
                };
                tt.BeginAnimation(TranslateTransform.XProperty, slide);
            }
        }

        private StackPanel BuildHeader() {
            var wrap = new StackPanel();
            var header = new Border {
                Padding = new Thickness(16, 13, 12, 10)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var logoEl = BuildBrandLogoMark();
            logoEl.Margin = new Thickness(0, 0, 10, 0);
            logoEl.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(logoEl, 0);
            grid.Children.Add(logoEl);

            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            titleStack.Children.Add(new TextBlock {
                Text = "CodexDock",
                FontFamily = SansFont,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary
            });

            var activeItem = currentItems.FirstOrDefault(x => x.Active);
            if (activeItem != null) {
                var shortName = ShortAccountLabel(activeItem);
                var sumPanel = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
                sumPanel.Children.Add(new TextBlock {
                    Text = L10n.FormatHeaderActive(shortName),
                    FontFamily = SansFont,
                    FontSize = 10.5,
                    LineHeight = 14.5,
                    Foreground = palette.TextMuted
                });
                if (activeItem.Quota != null && activeItem.Quota.Windows.Count > 0) {
                    var sumNums = FormatSummaryNumbers(activeItem.Quota);
                    if (!String.IsNullOrEmpty(sumNums)) {
                        sumPanel.Children.Add(new TextBlock {
                            Text = " · " + sumNums,
                            FontFamily = SansFont,
                            FontSize = 10.5,
                            LineHeight = 14.5,
                            Foreground = palette.TextMuted
                        });
                    }
                }
                titleStack.Children.Add(sumPanel);
            } else {
                titleStack.Children.Add(new TextBlock {
                    Text = L10n.F("hdr_sub_empty", currentItems.Count),
                    FontFamily = SansFont,
                    FontSize = 10.5,
                    LineHeight = 14.5,
                    Foreground = palette.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }
            Grid.SetColumn(titleStack, 1);
            grid.Children.Add(titleStack);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            if (activeTab != 2) {
                var refreshBtn = CreateGhostToolbarButton(
                    "M17.65 6.35A7.95 7.95 0 0 0 12 4a8 8 0 1 0 7.75 10h-2.08A6 6 0 1 1 12 6c1.66 0 3.14.69 4.22 1.78L13 11h7V4l-2.35 2.35z",
                    L10n.T("tip_refresh_all"), !busy, false, () => {
                        if (RefreshAllRequested != null) RefreshAllRequested();
                    });
                btnRow.Children.Add(refreshBtn);
            }

            var pinBtn = CreateGhostToolbarButton(
                "M16 3v2h-1v5l2 2v2h-4v6l-1 1-1-1v-6H7v-2l2-2V5H8V3h8z",
                pinned ? L10n.T("tip_unpin") : L10n.T("tip_pin"), true, pinned, () => {
                    pinned = !pinned;
                    Rebuild();
                });
            btnRow.Children.Add(pinBtn);

            var themePath = palette.IsDark
                ? "M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10zm0-5v2m0 16v2M4.93 4.93l1.41 1.41m11.32 11.32l1.41 1.41M2 12h2m16 0h2M4.93 19.07l1.41-1.41m11.32-11.32l1.41-1.41"
                : "M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z";
            var themeBtn = CreateGhostToolbarButton(
                themePath,
                palette.IsDark ? L10n.T("tip_theme_light") : L10n.T("tip_theme_dark"), true, false, () => {
                    currentSettings.Theme = palette.IsDark ? "light" : "dark";
                    if (SettingsChanged != null) SettingsChanged(currentSettings);
                    Rebuild();
                }, palette.IsDark);
            btnRow.Children.Add(themeBtn);

            var hkDisp = GlobalHotkeyWindow.FormatDisplay(currentSettings.ToggleHotkey);
            var hideTip = String.IsNullOrEmpty(hkDisp) ? L10n.T("tip_hide") + " (Esc)" : L10n.T("tip_hide") + " (Esc / " + hkDisp + ")";
            var hideBtn = CreateGhostToolbarButton(
                "M18.3 5.71a1 1 0 0 0-1.41 0L12 10.59 7.11 5.7A1 1 0 0 0 5.7 7.11L10.59 12 5.7 16.89a1 1 0 1 0 1.41 1.41L12 13.41l4.89 4.89a1 1 0 0 0 1.41-1.41L13.41 12l4.89-4.89a1 1 0 0 0 0-1.4z",
                hideTip, true, false, () => Hide());
            btnRow.Children.Add(hideBtn);

            Grid.SetColumn(btnRow, 2);
            grid.Children.Add(btnRow);

            header.Child = grid;
            wrap.Children.Add(header);
            return wrap;
        }

        // 06 | ROTATING TWIN ARCS vector mark (no card backdrop, transparent background)
        private FrameworkElement BuildBrandLogoMark() {
            var coral = ThemePalette.BrushOf("#DA4F35");
            var sageOuter = palette.IsDark ? ThemePalette.BrushOf("#6E8B62") : ThemePalette.BrushOf("#4F6347");
            var sageInner = palette.IsDark ? ThemePalette.BrushOf("#88A77C") : ThemePalette.BrushOf("#728668");

            var canvas = new Canvas { Width = 30, Height = 30, Background = Brushes.Transparent };

            // Outer coral thick arc (180 -> 270 deg) + thin tail (114 -> 180 deg) + dots at 270 & 180
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 3.80,15.00 A 11.20,11.20 0 0 1 15.00,3.80"),
                Stroke = coral,
                StrokeThickness = 2.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 10.44,25.23 A 11.20,11.20 0 0 1 3.80,15.00"),
                Stroke = coral,
                StrokeThickness = 1.15,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            var dotTop = new Ellipse { Width = 4.4, Height = 4.4, Fill = coral };
            Canvas.SetLeft(dotTop, 12.80); Canvas.SetTop(dotTop, 1.60);
            canvas.Children.Add(dotTop);
            var dotLeft = new Ellipse { Width = 4.4, Height = 4.4, Fill = coral };
            Canvas.SetLeft(dotLeft, 1.60); Canvas.SetTop(dotLeft, 12.80);
            canvas.Children.Add(dotLeft);

            // Outer sage thick arc (0 -> 90 deg) + thin tail (294 -> 360 deg) + dots at 90 & 0
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 26.20,15.00 A 11.20,11.20 0 0 1 15.00,26.20"),
                Stroke = sageOuter,
                StrokeThickness = 2.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 19.56,4.77 A 11.20,11.20 0 0 1 26.20,15.00"),
                Stroke = sageOuter,
                StrokeThickness = 1.15,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            var dotBot = new Ellipse { Width = 4.4, Height = 4.4, Fill = sageOuter };
            Canvas.SetLeft(dotBot, 12.80); Canvas.SetTop(dotBot, 24.00);
            canvas.Children.Add(dotBot);
            var dotRight = new Ellipse { Width = 4.4, Height = 4.4, Fill = sageOuter };
            Canvas.SetLeft(dotRight, 24.00); Canvas.SetTop(dotRight, 12.80);
            canvas.Children.Add(dotRight);

            // Inner concentric C-D crescents with clean flat caps
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 15.00,8.32 L 15.65,8.36 L 16.30,8.45 L 16.94,8.61 L 17.55,8.83 L 18.15,9.11 L 18.71,9.45 L 19.23,9.84 L 19.72,10.28 L 20.16,10.77 L 20.55,11.29 L 20.89,11.85 L 21.17,12.45 L 21.39,13.06 L 21.55,13.70 L 21.64,14.35 L 21.68,15.00 L 21.64,15.65 L 21.55,16.30 L 21.39,16.94 L 21.17,17.55 L 20.89,18.15 L 20.55,18.71 L 20.16,19.23 L 19.72,19.72 L 19.23,20.16 L 18.71,20.55 L 18.15,20.89 L 17.55,21.17 L 16.94,21.39 L 16.30,21.55 L 15.65,21.64 L 15.00,21.68 L 15.00,19.12 L 15.40,19.11 L 15.80,19.05 L 16.20,18.95 L 16.58,18.81 L 16.94,18.64 L 17.29,18.43 L 17.62,18.19 L 17.92,17.92 L 18.19,17.62 L 18.43,17.29 L 18.64,16.94 L 18.81,16.58 L 18.95,16.20 L 19.05,15.80 L 19.11,15.40 L 19.12,15.00 L 19.11,14.60 L 19.05,14.20 L 18.95,13.80 L 18.81,13.42 L 18.64,13.06 L 18.43,12.71 L 18.19,12.38 L 17.92,12.08 L 17.62,11.81 L 17.29,11.57 L 16.94,11.36 L 16.58,11.19 L 16.20,11.05 L 15.80,10.95 L 15.40,10.89 L 15.00,10.88 Z"),
                Fill = sageInner
            });
            canvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 11.87,20.89 L 11.49,20.68 L 11.13,20.44 L 10.79,20.18 L 10.46,19.90 L 10.16,19.59 L 9.87,19.27 L 9.61,18.93 L 9.36,18.58 L 9.15,18.21 L 8.95,17.82 L 8.78,17.42 L 8.64,17.02 L 8.52,16.60 L 8.43,16.18 L 8.37,15.76 L 8.33,15.33 L 8.33,14.90 L 8.35,14.46 L 8.39,14.04 L 8.47,13.61 L 10.97,14.14 L 10.92,14.40 L 10.89,14.67 L 10.88,14.94 L 10.88,15.20 L 10.90,15.47 L 10.94,15.73 L 11.00,15.99 L 11.07,16.25 L 11.16,16.50 L 11.26,16.74 L 11.38,16.98 L 11.52,17.21 L 11.67,17.43 L 11.83,17.64 L 12.01,17.84 L 12.20,18.03 L 12.40,18.20 L 12.61,18.36 L 12.83,18.51 L 13.06,18.64 Z"),
                Fill = coral
            });

            return canvas;
        }

        private StackPanel BuildUnderlineTabBar() {
            var wrap = new StackPanel();
            var bar = new Grid { Margin = new Thickness(16, 0, 16, 0) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hasUpdate = updateHasNew || GithubUpdater.IsNewerVersion(latestReleaseVersion, AppMeta.Version);
            var tabs = new StackPanel { Orientation = Orientation.Horizontal };
            tabs.Children.Add(CreateUnderlineTab(L10n.T("tab_accounts"), activeTab == 0, false, () => SwitchTab(0)));
            tabs.Children.Add(CreateUnderlineTab(L10n.T("tab_viz"), activeTab == 1, false, () => SwitchTab(1)));
            tabs.Children.Add(CreateUnderlineTab(L10n.T("tab_settings"), activeTab == 2, hasUpdate, () => SwitchTab(2)));
            Grid.SetColumn(tabs, 0);
            bar.Children.Add(tabs);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 5) };
            right.Children.Add(new Ellipse {
                Width = 6,
                Height = 6,
                Fill = desktopRunning ? palette.Green : palette.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            var openBtn = CreateTextLinkButton(desktopRunning ? L10n.T("codex_running") : L10n.T("codex_open"), palette.TextSecondary, palette.TextPrimary, 11, () => {
                if (OpenCodexRequested != null) OpenCodexRequested();
            });
            right.Children.Add(openBtn);
            Grid.SetColumn(right, 2);
            bar.Children.Add(right);

            wrap.Children.Add(bar);
            wrap.Children.Add(new Border { Height = 1, Background = palette.Divider });

            if (activeTab == 0) {
                var active = currentItems.FirstOrDefault(x => x.Active);
                if (active != null && active.Quota != null && String.IsNullOrEmpty(active.Quota.ErrorMessage)) {
                    var activeScore = MinRemaining(active.Quota);
                    if (activeScore >= 0 && activeScore <= currentSettings.LowQuotaThreshold) {
                        var best = currentItems
                            .Where(x => !x.Active && x.Quota != null && !x.Quota.AuthExpired && String.IsNullOrEmpty(x.Quota.ErrorMessage))
                            .OrderByDescending(x => x.Quota.ScoreForSwitch())
                            .FirstOrDefault();
                        if (best != null && MinRemaining(best.Quota) >= 40) {
                            var rec = new Border {
                                Background = palette.SubtleSurface,
                                BorderBrush = palette.Divider,
                                BorderThickness = new Thickness(0, 0, 0, 1),
                                Padding = new Thickness(14, 6, 14, 6)
                            };
                            var rg = new Grid();
                            rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                            rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                            var bestScore = Math.Round(best.Quota.ScoreForSwitch()).ToString("0", CultureInfo.InvariantCulture) + "%";
                            var msg = new TextBlock {
                                Text = L10n.F("rec_low", ShortAccountLabel(best), bestScore),
                                FontFamily = SansFont,
                                FontSize = 11.5,
                                Foreground = ThemePalette.BrushOf("#ED9200"),
                                TextWrapping = TextWrapping.Wrap,
                                VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(0, 0, 8, 0)
                            };
                            Grid.SetColumn(msg, 0);
                            rg.Children.Add(msg);

                            var quickSwitch = CreateTextLinkButton(L10n.T("rec_switch"), palette.TextPrimary, ThemePalette.BrushOf("#ED9200"), 11.5, () => {
                                if (!busy && SwitchAccountRequested != null) SwitchAccountRequested(best.Account);
                            });
                            quickSwitch.FontWeight = FontWeights.SemiBold;
                            Grid.SetColumn(quickSwitch, 1);
                            rg.Children.Add(quickSwitch);

                            rec.Child = rg;
                            wrap.Children.Add(rec);
                        }
                    }
                }
            }

            return wrap;
        }

        private Button CreateUnderlineTab(string title, bool selected, bool showBadge, Action onClick) {
            var sp = new StackPanel();
            var labelRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 7) };
            labelRow.Children.Add(new TextBlock {
                Text = title,
                FontFamily = SansFont,
                FontSize = 12,
                FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = selected ? palette.TextPrimary : palette.TextMuted
            });
            if (showBadge) {
                labelRow.Children.Add(new Ellipse {
                    Width = 6.5,
                    Height = 6.5,
                    Fill = ThemePalette.BrushOf("#FF453A"),
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(4, 1, 0, 0)
                });
            }
            sp.Children.Add(labelRow);
            sp.Children.Add(new Border {
                Height = 2,
                CornerRadius = new CornerRadius(1),
                Background = selected ? palette.TextPrimary : Brushes.Transparent
            });

            var btn = new Button {
                Content = sp,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 18, 0),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            var tpl = new ControlTemplate(typeof(Button));
            tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
            btn.Template = tpl;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        // Frameless Account List: zero card boxes, zero oval capsules, crisp hairline dividers
        private void BuildAccountRows() {
            cardsPanel.Children.Clear();
            cardsPanel.Margin = new Thickness(0);

            if (currentItems.Count == 0) {
                var empty = new StackPanel { Margin = new Thickness(18, 26, 18, 26) };
                empty.Children.Add(new TextBlock {
                    Text = L10n.T("empty_title"),
                    FontFamily = SansFont,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = palette.TextPrimary
                });
                empty.Children.Add(new TextBlock {
                    Text = L10n.T("empty_desc"),
                    FontFamily = SansFont,
                    FontSize = 12,
                    Foreground = palette.TextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                });
                cardsPanel.Children.Add(empty);
                return;
            }

            for (var i = 0; i < currentItems.Count; i++) {
                cardsPanel.Children.Add(BuildFramelessAccountRow(currentItems[i]));
                if (i < currentItems.Count - 1) {
                    cardsPanel.Children.Add(new Border {
                        Height = 1,
                        Background = palette.Divider,
                        Margin = new Thickness(0)
                    });
                }
            }
        }

        private Border BuildFramelessAccountRow(AccountViewItem item) {
            var account = item.Account;
            var rowWrap = new Border {
                Background = item.Active ? palette.ActiveRowTint : Brushes.Transparent,
                Padding = new Thickness(20, 10, 14, 10)
            };

            var stack = new StackPanel();

            // Top line: Account color dot (aligned in left gutter) + Wrapped Name/Plan/Workspace/Limited + Inline action controls
            var topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleContainer = new Grid { Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            var dotEl = new Ellipse {
                Width = 7,
                Height = 7,
                Fill = new SolidColorBrush(item.AccentColor),
                Margin = new Thickness(-12, 6, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            titleContainer.Children.Add(dotEl);

            var titleTb = new TextBlock {
                FontFamily = SansFont,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18.5,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = account.Email
            };
            titleTb.Inlines.Add(new System.Windows.Documents.Run(ShortAccountLabel(item)));

            var plan = (item.Quota != null && !String.IsNullOrEmpty(item.Quota.PlanType))
                ? item.Quota.PlanType
                : account.PlanType;
            var hasDupEmail = currentItems.Count(x => String.Equals(x.Account.Email, account.Email, StringComparison.OrdinalIgnoreCase)) > 1;
            var subMeta = new List<string>();
            if (!String.IsNullOrEmpty(plan)) subMeta.Add(plan.ToUpperInvariant());
            if (hasDupEmail && !String.IsNullOrWhiteSpace(account.ShortWorkspace)) subMeta.Add(account.ShortWorkspace);
            if (subMeta.Count > 0) {
                titleTb.Inlines.Add(new System.Windows.Documents.Run(" " + String.Join(" ", subMeta.ToArray())) {
                    FontSize = 11,
                    FontWeight = FontWeights.Normal,
                    Foreground = palette.TextMuted
                });
            }

            if (item.Quota != null && (item.Quota.LimitReached || !item.Quota.Allowed)) {
                titleTb.Inlines.Add(new System.Windows.Documents.Run(" " + L10n.T("rate_limited")) {
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemePalette.BrushOf("#E44949")
                });
            }
            titleContainer.Children.Add(titleTb);
            Grid.SetColumn(titleContainer, 0);
            topGrid.Children.Add(titleContainer);

            // Right side controls
            var actRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (!item.Active) {
                var switchBtn = CreateFlatButton(L10n.T("btn_switch"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11.5, new Thickness(10, 3, 10, 3));
                switchBtn.FontWeight = FontWeights.Normal;
                switchBtn.Margin = new Thickness(0, 0, 4, 0);
                switchBtn.IsEnabled = !busy;
                switchBtn.Click += (s, e) => {
                    if (SwitchAccountRequested != null) SwitchAccountRequested(account);
                };
                actRow.Children.Add(switchBtn);
            } else {
                actRow.Children.Add(new TextBlock {
                    Text = L10n.T("badge_active"),
                    FontFamily = SansFont,
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = ThemePalette.BrushOf("#16AD48"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                });
            }

            var refBtn = CreateGhostMiniVectorButton(
                "M17.65 6.35A7.95 7.95 0 0 0 12 4a8 8 0 1 0 7.75 10h-2.08A6 6 0 1 1 12 6c1.66 0 3.14.69 4.22 1.78L13 11h7V4l-2.35 2.35z",
                L10n.T("tip_refresh_one"), !item.Refreshing, item.Refreshing ? 0.45 : 1.0, () => {
                    if (RefreshOneRequested != null) RefreshOneRequested(account);
                });
            actRow.Children.Add(refBtn);

            var moreBtn = CreateGhostMiniVectorButton(
                "M6 10c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm12 0c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm-6 0c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2z",
                L10n.T("tip_more"), true, 1.0, null);
            moreBtn.Click += (s, e) => OpenCardMenu(moreBtn, item);
            actRow.Children.Add(moreBtn);

            Grid.SetColumn(actRow, 1);
            topGrid.Children.Add(actRow);
            stack.Children.Add(topGrid);

            var subWrap = new WrapPanel { Margin = new Thickness(0, 4, 0, 8) };
            subWrap.Children.Add(new TextBlock {
                Text = account.Email,
                FontFamily = SansFont,
                FontSize = 11,
                Foreground = palette.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 14.5
            });
            if (item.Quota != null) {
                var age = item.Quota.FormatAge();
                if (!String.IsNullOrEmpty(age)) {
                    var ageDisplay = item.Quota.Source == "cache" ? L10n.F("cached", age) : age;
                    string ageTip = item.Quota.FetchedAtUtc != DateTime.MinValue
                        ? (L10n.T("last_quota_refresh") + " · " + item.Quota.FetchedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                        : null;
                    subWrap.Children.Add(new TextBlock {
                        Text = " · ",
                        FontFamily = SansFont,
                        FontSize = 11,
                        Foreground = palette.TextMuted,
                        LineHeight = 14.5
                    });
                    var ageTb = new TextBlock {
                        Text = ageDisplay,
                        FontFamily = SansFont,
                        FontSize = 11,
                        Foreground = palette.TextMuted,
                        LineHeight = 14.5,
                        Cursor = ageTip != null ? Cursors.Help : Cursors.Arrow
                    };
                    if (ageTip != null) AttachHoverHint(ageTb, () => ageTip, false);
                    subWrap.Children.Add(ageTb);
                }
            } else {
                subWrap.Children.Add(new TextBlock {
                    Text = " · " + L10n.T("fetching_quota"),
                    FontFamily = SansFont,
                    FontSize = 11,
                    Foreground = palette.TextMuted,
                    LineHeight = 14.5
                });
            }
            stack.Children.Add(subWrap);

            if (item.Refreshing && item.Quota == null) {
                // Initial state already indicated on line above
            } else if (item.Quota != null && item.Quota.AuthExpired) {
                var expBox = BuildExpiredBox(account, item.Quota.ErrorMessage);
                expBox.Margin = new Thickness(0, 2, 0, 0);
                stack.Children.Add(expBox);
            } else if (item.Quota != null && !String.IsNullOrEmpty(item.Quota.ErrorMessage) && item.Quota.Windows.Count == 0) {
                var errBox = BuildErrorBox(account, item.Quota.ErrorMessage);
                errBox.Margin = new Thickness(0, 2, 0, 0);
                stack.Children.Add(errBox);
            } else if (item.Quota != null && item.Quota.Windows.Count > 0) {
                var qGrid = BuildBareQuotaGrid(item.Quota, item.Burn);
                stack.Children.Add(qGrid);
                var extras = BuildExtraTextLine(item.Quota);
                if (extras != null) {
                    extras.Margin = new Thickness(0, 5, 0, 0);
                    stack.Children.Add(extras);
                }
            }

            rowWrap.Child = stack;
            return rowWrap;
        }

        private Grid BuildBareQuotaGrid(AccountQuota quota, QuotaBurnAnalysis burn) {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Row 0: Headers (aligned top, expands uniformly)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Row 1: Aligned 5px progress tracks
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Row 2: Burn speed & runway summary

            var count = Math.Min(2, quota.Windows.Count);
            for (var i = 0; i < count; i++) {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < count - 1) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            }

            for (var i = 0; i < count; i++) {
                var w = quota.Windows[i];
                string rateText = null;
                if (burn != null) {
                    rateText = (w.Kind == "primary" || w.WindowMinutes <= 360) ? burn.PrimarySummary : burn.SecondarySummary;
                }
                AddQuotaColumnCells(grid, i * 2, w, rateText);
            }
            return grid;
        }

        private double MeasureTextWidth(string text, double fontSize, FontWeight weight) {
            if (String.IsNullOrEmpty(text)) return 0;
            var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var tf = new Typeface(SansFont, FontStyles.Normal, weight, FontStretches.Normal);
            var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, fontSize, Brushes.Black, dpi);
            return ft.WidthIncludingTrailingWhitespace;
        }

        private void AddQuotaColumnCells(Grid grid, int colIdx, QuotaWindow win, string burnText) {
            var remaining = win.RemainingPercent;
            var displayed = currentSettings.ShowRemaining ? remaining : win.UsedPercent;
            var usageColorHex = remaining <= 15 ? "#EF2929" : (remaining <= 45 ? "#ED9200" : "#16B84C");
            var barFill = ThemePalette.BrushOf(usageColorHex);
            var textFill = barFill;

            var labelSuffix = currentSettings.ShowRemaining ? L10n.T("lbl_remaining") : L10n.T("lbl_used");
            var winTitle = win.WindowMinutes > 0 ? L10n.WindowDuration(win.WindowMinutes) : win.Duration.Replace("窗口", "").Trim();
            var titleText = winTitle + " " + labelSuffix;
            var pctText = displayed.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            var resetLineText = win.ResetAtUnix > 0 ? win.FormatResetText() : L10n.T("gantt_nodata");

            var totalW = MeasureTextWidth(titleText, 11.5, FontWeights.Normal)
                + MeasureTextWidth(resetLineText, 9.5, FontWeights.Normal)
                + MeasureTextWidth(pctText, 13, FontWeights.Bold)
                + 10.0;
            var isWide = totalW > 192.0;

            var headStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            var headGrid = new Grid();
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var labelTb = new TextBlock {
                Text = titleText,
                FontFamily = SansFont,
                FontSize = 11.5,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            var resetTb = new TextBlock {
                Text = resetLineText,
                FontFamily = SansFont,
                FontSize = 9.5,
                Foreground = palette.TextMuted,
                VerticalAlignment = VerticalAlignment.Bottom,
                TextWrapping = isWide ? TextWrapping.Wrap : TextWrapping.NoWrap,
                LineHeight = 12.5
            };

            var pctTb = new TextBlock {
                Text = pctText,
                FontFamily = SansFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = textFill,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(4, 0, 0, 0)
            };

            if (!isWide) {
                var leftInline = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
                leftInline.Children.Add(labelTb);
                resetTb.Margin = new Thickness(4, 0, 0, 0.5);
                leftInline.Children.Add(resetTb);
                Grid.SetColumn(leftInline, 0);
                headGrid.Children.Add(leftInline);
                Grid.SetColumn(pctTb, 1);
                headGrid.Children.Add(pctTb);
                headStack.Children.Add(headGrid);
            } else {
                Grid.SetColumn(labelTb, 0);
                headGrid.Children.Add(labelTb);
                Grid.SetColumn(pctTb, 1);
                headGrid.Children.Add(pctTb);
                headStack.Children.Add(headGrid);
                resetTb.Margin = new Thickness(0, 2, 0, 0);
                headStack.Children.Add(resetTb);
            }
            Grid.SetRow(headStack, 0);
            Grid.SetColumn(headStack, colIdx);
            grid.Children.Add(headStack);

            var trackGrid = new Grid { Height = 5, Margin = new Thickness(0, 6, 0, 6), VerticalAlignment = VerticalAlignment.Center };
            trackGrid.Children.Add(new Border {
                Background = palette.TrackBg,
                CornerRadius = new CornerRadius(3.5)
            });

            var pctRatio = Math.Min(1.0, Math.Max(0.0, displayed / 100.0));
            if (pctRatio > 0) {
                var fillGrid = new Grid();
                fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pctRatio, GridUnitType.Star) });
                fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0, 1.0 - pctRatio), GridUnitType.Star) });
                var bar = new Border {
                    Background = barFill,
                    CornerRadius = new CornerRadius(3.5)
                };
                Grid.SetColumn(bar, 0);
                fillGrid.Children.Add(bar);
                trackGrid.Children.Add(fillGrid);
            }
            Grid.SetRow(trackGrid, 1);
            Grid.SetColumn(trackGrid, colIdx);
            grid.Children.Add(trackGrid);

            if (!String.IsNullOrEmpty(burnText)) {
                var infoTb = new TextBlock {
                    Text = burnText,
                    FontFamily = SansFont,
                    FontSize = 10.5,
                    Foreground = palette.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 14
                };
                Grid.SetRow(infoTb, 2);
                Grid.SetColumn(infoTb, colIdx);
                grid.Children.Add(infoTb);
            }
        }

        private TextBlock BuildExtraTextLine(AccountQuota quota) {
            var parts = new List<string>();
            foreach (var ew in quota.ExtraWindows) {
                var dur = ew.WindowMinutes > 0 ? L10n.WindowDuration(ew.WindowMinutes) : ew.Duration;
                var pct = currentSettings.ShowRemaining ? ew.RemainingPercent : ew.UsedPercent;
                var mode = L10n.T(currentSettings.ShowRemaining ? "lbl_remaining" : "lbl_used");
                parts.Add(dur + " " + mode + " " + pct.ToString("0.#", CultureInfo.InvariantCulture) + "%");
            }
            if (quota.Credits != null) {
                var cText = quota.Credits.DisplayText();
                if (!String.IsNullOrEmpty(cText)) parts.Add(cText);
            }
            if (parts.Count == 0) return null;
            return new TextBlock {
                Text = String.Join("   ·   ", parts.ToArray()),
                FontFamily = SansFont,
                FontSize = 10,
                Foreground = palette.TextMuted
            };
        }

        // Visualization Tab: Clean filter strip + Token Heatmap + Unified Reset Calendar + Gantt Runway Speed Chart
        private sealed class ResetEventItem {
            internal AccountViewItem Item;
            internal QuotaWindow Window;
            internal string KindLabel;
            internal bool IsWeekly;
            internal bool IsPrimaryWindow;
            internal bool IsManual;
            internal long ManualEntryId;
            internal DateTime LocalTime;
        }

        private static string EventKindName(int kind, bool manual) {
            if (kind == 4) return L10n.T("kind_early");
            string baseName;
            if (kind == 0) baseName = L10n.T("kind_auto");
            else if (kind == 1) baseName = L10n.T("kind_granted");
            else if (kind == 2) baseName = L10n.T("kind_used");
            else baseName = L10n.T("kind_expires");
            return manual ? (baseName + " ✎") : baseName;
        }

        private string FormatEventTip(ResetEventItem ev) {
            return ShortAccountLabel(ev.Item) + " · " + ev.KindLabel + " · " + ev.LocalTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        private ScrollViewer BuildVisualizationView() {
            var sv = new ScrollViewer {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = Math.Max(360, maxWorkingDip - 110),
                Padding = new Thickness(16, 10, 16, 14)
            };
            sv.ScrollChanged += (s, e) => HideHoverHint();
            var stack = new StackPanel();

            // Account filter as clean flat underline/text tabs (NO ovals!)
            var filterRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            filterRow.Children.Add(CreateFilterTab(L10n.T("all_accounts"), null, null));
            foreach (var item in currentItems) {
                filterRow.Children.Add(CreateFilterTab(ShortAccountLabel(item), item.Account.Key, item.AccentColor));
            }
            stack.Children.Add(filterRow);

            // 1. Gantt Burn-Rate & Runway Chart (highlighted for Speed!)
            stack.Children.Add(BuildBurnGanttSection());
            stack.Children.Add(new Border { Height = 1, Background = palette.Divider, Margin = new Thickness(0, 12, 0, 12) });

            // 2. Token Heatmap
            stack.Children.Add(BuildHeatmapSection());
            stack.Children.Add(new Border { Height = 1, Background = palette.Divider, Margin = new Thickness(0, 12, 0, 12) });

            // 3. Unified Reset Calendar
            stack.Children.Add(BuildResetCalendarSection());

            sv.Content = stack;
            return sv;
        }

        private Button CreateFilterTab(string label, string key, Color? dotColor) {
            var selected = selectedVizAccountKey == key;
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            if (dotColor.HasValue) {
                content.Children.Add(new Ellipse {
                    Width = 6.5,
                    Height = 6.5,
                    Fill = new SolidColorBrush(dotColor.Value),
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            content.Children.Add(new TextBlock {
                Text = label,
                FontFamily = SansFont,
                FontSize = 11.5,
                FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = selected ? palette.TextPrimary : palette.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            });

            var wrap = new StackPanel();
            wrap.Children.Add(content);
            wrap.Children.Add(new Border {
                Height = 1.5,
                Margin = new Thickness(0, 4, 0, 0),
                Background = selected ? palette.TextPrimary : Brushes.Transparent
            });

            var btn = new Button {
                Content = wrap,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(2, 2, 2, 0),
                Margin = new Thickness(0, 0, 14, 4),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            var tpl = new ControlTemplate(typeof(Button));
            tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
            btn.Template = tpl;
            btn.Click += (s, e) => {
                selectedVizAccountKey = key;
                pendingSubFade = true;
                Rebuild();
            };
            return btn;
        }

        private StackPanel BuildBurnGanttSection() {
            var stack = new StackPanel();

            // Header + 5h / 7d horizon switch
            var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock {
                Text = L10n.T("gantt_title"),
                FontFamily = SansFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(title, 0);
            head.Children.Add(title);

            var modePanel = new StackPanel { Orientation = Orientation.Horizontal };
            modePanel.Children.Add(CreateFlatButton(L10n.T("gantt_5h"), !ganttWeeklyMode ? palette.Accent : palette.BtnBg, !ganttWeeklyMode ? palette.AccentHover : palette.BtnHover, !ganttWeeklyMode ? palette.Accent : palette.BtnBorder, !ganttWeeklyMode ? (palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White) : palette.TextSecondary, 10.5, new Thickness(8, 2.5, 8, 2.5)));
            ((Button)modePanel.Children[0]).Margin = new Thickness(0, 0, 4, 0);
            ((Button)modePanel.Children[0]).Click += (s, e) => { if (ganttWeeklyMode) { ganttWeeklyMode = false; pendingSubFade = true; Rebuild(); } };

            modePanel.Children.Add(CreateFlatButton(L10n.T("gantt_7d"), ganttWeeklyMode ? palette.Accent : palette.BtnBg, ganttWeeklyMode ? palette.AccentHover : palette.BtnHover, ganttWeeklyMode ? palette.Accent : palette.BtnBorder, ganttWeeklyMode ? (palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White) : palette.TextSecondary, 10.5, new Thickness(8, 2.5, 8, 2.5)));
            ((Button)modePanel.Children[1]).Click += (s, e) => { if (!ganttWeeklyMode) { ganttWeeklyMode = true; pendingSubFade = true; Rebuild(); } };

            Grid.SetColumn(modePanel, 1);
            head.Children.Add(modePanel);
            stack.Children.Add(head);

            var items = String.IsNullOrEmpty(selectedVizAccountKey)
                ? currentItems
                : currentItems.Where(x => x.Account.Key == selectedVizAccountKey).ToList();

            if (items.Count == 0) {
                stack.Children.Add(new TextBlock { Text = L10n.T("gantt_nodata"), FontFamily = SansFont, FontSize = 11.5, Foreground = palette.TextMuted });
                return stack;
            }

            var horizonHours = ganttWeeklyMode ? 168.0 : 5.0;
            var nowUnix = QuotaBurnAnalyzer.ToUnix(DateTime.UtcNow);
            var trackWidth = 184.0;

            var axisGrid = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            axisGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            axisGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(trackWidth) });
            axisGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var axisCanvas = new Canvas { Width = trackWidth, Height = 15 };
            var tickMarks = ganttWeeklyMode
                ? new[] { L10n.T("gantt_now"), "2d", "4d", "6d", "7d" }
                : new[] { L10n.T("gantt_now"), "1h", "2h", "3h", "4h", "5h" };
            var tickPositions = ganttWeeklyMode
                ? new[] { 0.0, 2.0 / 7.0, 4.0 / 7.0, 6.0 / 7.0, 1.0 }
                : new[] { 0.0, 0.2, 0.4, 0.6, 0.8, 1.0 };

            for (var t = 0; t < tickMarks.Length; t++) {
                var tx = tickPositions[t] * trackWidth;
                var lbl = new TextBlock {
                    Text = tickMarks[t],
                    FontFamily = SansFont,
                    FontSize = 9.5,
                    Foreground = palette.TextMuted
                };
                if (t == tickMarks.Length - 1) tx -= 18;
                else if (t > 0) tx -= 7;
                Canvas.SetLeft(lbl, tx);
                Canvas.SetTop(lbl, 0);
                axisCanvas.Children.Add(lbl);
            }
            Grid.SetColumn(axisCanvas, 1);
            axisGrid.Children.Add(axisCanvas);

            var statusHdr = new TextBlock {
                Text = L10n.T("gantt_col_hdr"),
                FontFamily = SansFont,
                FontSize = 9.5,
                Foreground = palette.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(statusHdr, 2);
            axisGrid.Children.Add(statusHdr);
            stack.Children.Add(axisGrid);

            // Gantt rows
            foreach (var item in items) {
                var win = ganttWeeklyMode
                    ? (item.Quota != null ? item.Quota.SecondaryWindow : null)
                    : (item.Quota != null ? item.Quota.PrimaryWindow : null);

                var rowGrid = new Grid { Margin = new Thickness(0, 3.5, 0, 3.5) };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(trackWidth) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                // Left label: dot + short name
                var namePanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
                namePanel.Children.Add(new Ellipse {
                    Width = 6.5, Height = 6.5, Fill = new SolidColorBrush(item.AccentColor),
                    Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center
                });
                namePanel.Children.Add(new TextBlock {
                    Text = ShortAccountLabel(item),
                    FontFamily = SansFont,
                    FontSize = 11.5,
                    FontWeight = item.Active ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = palette.TextPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                Grid.SetColumn(namePanel, 0);
                rowGrid.Children.Add(namePanel);

                // Middle Gantt canvas
                var canvas = new Canvas { Width = trackWidth, Height = 20, ClipToBounds = true };
                // Vertical gridlines
                for (var t = 1; t < tickPositions.Length; t++) {
                    var gx = tickPositions[t] * trackWidth;
                    var gl = new Line {
                        X1 = gx, Y1 = 0, X2 = gx, Y2 = 20,
                        Stroke = palette.Divider,
                        StrokeThickness = 1
                    };
                    canvas.Children.Add(gl);
                }

                string rightSummary;
                Brush rightColor = palette.TextSecondary;
                string tipText;

                if (win == null) {
                    rightSummary = L10n.T("gantt_nodata");
                    tipText = L10n.T("gantt_nodata");
                } else {
                    var hoursToReset = win.ResetAtUnix > nowUnix
                        ? Math.Min(horizonHours, Math.Max(0.02, (win.ResetAtUnix - nowUnix) / 3600.0))
                        : horizonHours;
                    var resetX = Math.Max(4.0, (hoursToReset / horizonHours) * trackWidth);

                    double burnRatePerHour = 0;
                    if (item.Burn != null) {
                        if (ganttWeeklyMode && item.Burn.SecondaryHasRate) burnRatePerHour = item.Burn.SecondaryPerDay / 24.0;
                        else if (!ganttWeeklyMode && item.Burn.PrimaryHasRate) burnRatePerHour = item.Burn.PrimaryPerHour;
                    }

                    double runwayHours;
                    bool willExhaustBeforeReset = false;
                    if (win.RemainingPercent <= 0) {
                        runwayHours = 0;
                        willExhaustBeforeReset = true;
                    } else if (burnRatePerHour > 0.001) {
                        runwayHours = win.RemainingPercent / burnRatePerHour;
                        if (runwayHours < hoursToReset) willExhaustBeforeReset = true;
                    } else {
                        runwayHours = hoursToReset;
                    }

                    var runwayX = Math.Min(resetX, Math.Max(0, (runwayHours / horizonHours) * trackWidth));

                    // Track from 0 -> ResetTime (Waiting-for-reset span)
                    var resetSpan = new Border {
                        Width = resetX,
                        Height = 10,
                        CornerRadius = new CornerRadius(2.5),
                        Background = palette.TrackBg
                    };
                    Canvas.SetLeft(resetSpan, 0);
                    Canvas.SetTop(resetSpan, 5);
                    canvas.Children.Add(resetSpan);

                    // Solid Runway Bar from 0 -> Exhaust or Reset
                    if (runwayX >= 2) {
                        var runBrush = willExhaustBeforeReset
                            ? (win.RemainingPercent <= 15 ? palette.Red : palette.Orange)
                            : new SolidColorBrush(item.AccentColor);
                        var runBar = new Border {
                            Width = runwayX,
                            Height = 10,
                            CornerRadius = new CornerRadius(2.5),
                            Background = runBrush
                        };
                        Canvas.SetLeft(runBar, 0);
                        Canvas.SetTop(runBar, 5);
                        canvas.Children.Add(runBar);
                    }

                    // Crisp Reset Milestone marker tick
                    var milestone = new Border {
                        Width = 2,
                        Height = 14,
                        Background = palette.TextPrimary
                    };
                    Canvas.SetLeft(milestone, Math.Min(trackWidth - 2, resetX));
                    Canvas.SetTop(milestone, 3);
                    canvas.Children.Add(milestone);

                    var speedStr = ganttWeeklyMode
                        ? (burnRatePerHour > 0.001 ? (burnRatePerHour * 24.0).ToString("0.#", CultureInfo.InvariantCulture) + "%/d" : "0%/d")
                        : (burnRatePerHour > 0.05 ? burnRatePerHour.ToString("0.#", CultureInfo.InvariantCulture) + "%/h" : "0%/h");

                    if (win.RemainingPercent <= 0) {
                        rightSummary = L10n.F("gantt_wait", win.FormatShortCountdown());
                        rightColor = palette.RedText;
                    } else if (willExhaustBeforeReset) {
                        rightSummary = L10n.F("gantt_exhaust", speedStr, FormatCompactHours(runwayHours));
                        rightColor = win.RemainingPercent <= 15 ? palette.RedText : palette.OrangeText;
                    } else {
                        rightSummary = L10n.F("gantt_ok", speedStr);
                        rightColor = palette.GreenText;
                    }

                    var resetClock = win.ResetAtUnix > 0
                        ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(win.ResetAtUnix).ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.InvariantCulture)
                        : "-";
                    tipText = ShortAccountLabel(item) + " · " + win.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "% · " + speedStr + " · " + resetClock;
                }

                canvas.ToolTip = tipText;
                Grid.SetColumn(canvas, 1);
                rowGrid.Children.Add(canvas);

                var sumTb = new TextBlock {
                    Text = rightSummary,
                    FontFamily = SansFont,
                    FontSize = 10,
                    Foreground = rightColor,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(6, 0, 0, 0)
                };
                Grid.SetColumn(sumTb, 2);
                rowGrid.Children.Add(sumTb);

                stack.Children.Add(rowGrid);
            }

            // Legend note
            stack.Children.Add(new TextBlock {
                Text = L10n.T("gantt_legend"),
                FontFamily = SansFont,
                FontSize = 9.5,
                Foreground = palette.TextMuted,
                Margin = new Thickness(0, 6, 0, 0)
            });

            return stack;
        }

        private static string FormatCompactHours(double hours) {
            if (hours < 1.0) return Math.Max(1, (int)Math.Round(hours * 60)) + "m";
            if (hours >= 24.0) return (hours / 24.0).ToString("0.#", CultureInfo.InvariantCulture) + "d";
            return hours.ToString("0.#", CultureInfo.InvariantCulture) + "h";
        }

        private StackPanel BuildHeatmapSection() {
            var stack = new StackPanel();

            var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            head.Children.Add(new TextBlock {
                Text = L10n.T("heat_title"),
                FontFamily = SansFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary
            });

            var selectedItem = String.IsNullOrEmpty(selectedVizAccountKey)
                ? null
                : currentItems.FirstOrDefault(x => x.Account.Key == selectedVizAccountKey);
            var scopeBadge = new TextBlock {
                Text = selectedItem != null ? ShortAccountLabel(selectedItem) : L10n.T("all_accounts"),
                FontFamily = SansFont,
                FontSize = 10.5,
                Foreground = palette.TextMuted
            };
            Grid.SetColumn(scopeBadge, 1);
            head.Children.Add(scopeBadge);
            stack.Children.Add(head);

            var heatmap = telemetryStore != null
                ? telemetryStore.BuildHeatmap(selectedVizAccountKey, currentWeeklyAnchors, 84)
                : new HeatmapSummary();

            // Bare 3-column metrics separated by vertical hairlines (no stacked boxes!)
            var kpiGrid = new Grid { Margin = new Thickness(0, 2, 0, 10) };
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var t1 = CreateBareMetric(L10n.T("kpi_today"), TelemetryStore.FormatTokens(heatmap.TodayTokens));
            Grid.SetColumn(t1, 0); kpiGrid.Children.Add(t1);
            var d1 = new Border { Width = 1, Background = palette.Divider, Margin = new Thickness(0, 2, 12, 2) };
            Grid.SetColumn(d1, 1); kpiGrid.Children.Add(d1);

            var t2 = CreateBareMetric(L10n.T("kpi_7d"), TelemetryStore.FormatTokens(heatmap.WeekTokens));
            Grid.SetColumn(t2, 2); kpiGrid.Children.Add(t2);
            var d2 = new Border { Width = 1, Background = palette.Divider, Margin = new Thickness(0, 2, 12, 2) };
            Grid.SetColumn(d2, 3); kpiGrid.Children.Add(d2);

            var t3 = CreateBareMetric(L10n.T("kpi_active"), L10n.F("kpi_days_val", heatmap.ActiveDays));
            Grid.SetColumn(t3, 4); kpiGrid.Children.Add(t3);
            stack.Children.Add(kpiGrid);

            // Square 13-col x 7-row heatmap
            var baseAccent = selectedItem != null ? selectedItem.AccentColor : ((SolidColorBrush)palette.Green).Color;
            var gridWrap = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
            gridWrap.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            gridWrap.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var dayLabels = new StackPanel { Margin = new Thickness(0, 1, 4, 0) };
            var weekdayNames = L10n.T("cal_weekdays").Split(',');
            for (var r = 0; r < 7; r++) {
                var widx = (r + 1) % 7;
                var wtxt = (r == 0 || r == 2 || r == 4 || r == 6) && widx < weekdayNames.Length ? weekdayNames[widx] : "";
                dayLabels.Children.Add(new TextBlock {
                    Text = wtxt,
                    FontFamily = SansFont,
                    FontSize = 9.5,
                    Foreground = palette.TextMuted,
                    Height = 18,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            Grid.SetColumn(dayLabels, 0);
            gridWrap.Children.Add(dayLabels);

            var today = DateTime.Now.Date;
            var firstDay = heatmap.Days.Count > 0 ? DateTime.ParseExact(heatmap.Days[0].Date, "yyyy-MM-dd", CultureInfo.InvariantCulture) : today.AddDays(-83);
            var startOffset = ((int)firstDay.DayOfWeek + 6) % 7;
            var col = 0;
            var row = startOffset;
            var dayIndex = 0;

            var weekColumns = new Grid();
            for (var c = 0; c < 13; c++) weekColumns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            for (var r = 0; r < 7; r++) weekColumns.RowDefinitions.Add(new RowDefinition { Height = new GridLength(18) });

            while (dayIndex < heatmap.Days.Count && col < 13) {
                var ds = heatmap.Days[dayIndex];
                var cell = new Border {
                    Background = HeatColor(baseAccent, ds.Level),
                    CornerRadius = new CornerRadius(3),
                    Width = 14,
                    Height = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = ds.Date + "\n总计: " + TelemetryStore.FormatTokens(ds.TotalTokens) + " tokens\n实耗(非缓存): " + TelemetryStore.FormatTokens(ds.NonCachedTokens) + " · 输出: " + TelemetryStore.FormatTokens(ds.OutputTokens) + " · 轮次: " + ds.Turns
                };
                if (ds.Date == today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) {
                    cell.BorderBrush = palette.TextPrimary;
                    cell.BorderThickness = new Thickness(1);
                }
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                weekColumns.Children.Add(cell);

                dayIndex++;
                row++;
                if (row >= 7) { row = 0; col++; }
            }
            Grid.SetColumn(weekColumns, 1);
            gridWrap.Children.Add(weekColumns);
            stack.Children.Add(gridWrap);

            // Legend
            var legend = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            legend.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            legend.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var srcTb = new TextBlock {
                Text = L10n.T("heat_src"),
                FontFamily = SansFont,
                FontSize = 10,
                Foreground = palette.TextMuted
            };
            Grid.SetColumn(srcTb, 0);
            legend.Children.Add(srcTb);

            var scalePanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            scalePanel.Children.Add(new TextBlock { Text = L10n.T("heat_less"), FontFamily = SansFont, FontSize = 10, Foreground = palette.TextMuted });
            for (var lvl = 0; lvl <= 4; lvl++) {
                scalePanel.Children.Add(new Border {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(2),
                    Background = HeatColor(baseAccent, lvl),
                    Margin = new Thickness(1.5, 0, 1.5, 0)
                });
            }
            scalePanel.Children.Add(new TextBlock { Text = L10n.T("heat_more"), FontFamily = SansFont, FontSize = 10, Foreground = palette.TextMuted });
            Grid.SetColumn(scalePanel, 1);
            legend.Children.Add(scalePanel);
            stack.Children.Add(legend);

            return stack;
        }

        private StackPanel CreateBareMetric(string label, string val) {
            return new StackPanel {
                Children = {
                    new TextBlock { Text = label, FontFamily = SansFont, FontSize = 10, Foreground = palette.TextMuted },
                    new TextBlock { Text = val, FontFamily = SansFont, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = palette.TextPrimary, Margin = new Thickness(0, 1, 0, 0) }
                }
            };
        }

        private Brush HeatColor(Color accent, int level) {
            if (level <= 0) return palette.SubtleSurface;
            byte alpha;
            if (level == 1) alpha = palette.IsDark ? (byte)75 : (byte)55;
            else if (level == 2) alpha = palette.IsDark ? (byte)135 : (byte)115;
            else if (level == 3) alpha = palette.IsDark ? (byte)195 : (byte)180;
            else alpha = 255;
            return new SolidColorBrush(Color.FromArgb(alpha, accent.R, accent.G, accent.B));
        }

        private StackPanel BuildResetCalendarSection() {
            var stack = new StackPanel();

            var events = new List<ResetEventItem>();
            var itemMap = new Dictionary<string, AccountViewItem>(StringComparer.Ordinal);
            foreach (var item in currentItems) itemMap[item.Account.Key] = item;

            foreach (var item in currentItems) {
                if (!String.IsNullOrEmpty(selectedVizAccountKey) && item.Account.Key != selectedVizAccountKey) continue;
                var key = item.Account.Key;

                // 1. Live window resets (5h / 7d)
                if (item.Quota != null) {
                    foreach (var w in item.Quota.Windows) {
                        if (w.ResetAtUnix <= 0) continue;
                        var dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(w.ResetAtUnix).ToLocalTime();
                        var isWeekly = w.Kind == "secondary" || w.WindowMinutes > 360;
                        events.Add(new ResetEventItem {
                            Item = item,
                            Window = w,
                            KindLabel = isWeekly ? L10n.T("cal_weekly") : L10n.T("cal_5h"),
                            IsWeekly = isWeekly,
                            IsPrimaryWindow = !isWeekly,
                            LocalTime = dt
                        });
                    }
                }

                // 2. Confirmed reset credit card history (granted / used / expires)
                List<ResetCreditRecord> recs;
                if (currentCreditRecords.TryGetValue(key, out recs) && recs != null) {
                    var availCards = item.Quota != null && item.Quota.ResetCards.HasValue ? item.Quota.ResetCards.Value : 0;
                    foreach (var rec in recs) {
                        if (rec.GrantedAtUnix > 0) {
                            events.Add(new ResetEventItem {
                                Item = item,
                                KindLabel = EventKindName(1, false),
                                IsWeekly = true,
                                LocalTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(rec.GrantedAtUnix).ToLocalTime()
                            });
                        }
                        if (rec.UsedAtUnix > 0) {
                            events.Add(new ResetEventItem {
                                Item = item,
                                KindLabel = EventKindName(2, false),
                                IsWeekly = true,
                                LocalTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(rec.UsedAtUnix).ToLocalTime()
                            });
                        } else if (!String.Equals(rec.Status, "redeemed", StringComparison.OrdinalIgnoreCase) && availCards > 0 && rec.ExpiresAtUnix > 0) {
                            events.Add(new ResetEventItem {
                                Item = item,
                                KindLabel = EventKindName(3, false),
                                IsWeekly = true,
                                LocalTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(rec.ExpiresAtUnix).ToLocalTime()
                            });
                        }
                    }
                }

                // 3. Observed early recoveries (separate from confirmed cards)
                List<long> obsList;
                if (currentEarlyObservations.TryGetValue(key, out obsList) && obsList != null) {
                    foreach (var obsTs in obsList) {
                        if (obsTs <= 0) continue;
                        events.Add(new ResetEventItem {
                            Item = item,
                            KindLabel = EventKindName(4, false),
                            IsWeekly = true,
                            LocalTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(obsTs).ToLocalTime()
                        });
                    }
                }
            }

            // 4. Manual logged reset entries
            foreach (var me in currentManualResets) {
                if (!String.IsNullOrEmpty(selectedVizAccountKey) && me.AccountKey != selectedVizAccountKey) continue;
                AccountViewItem ownerItem;
                if (!itemMap.TryGetValue(me.AccountKey, out ownerItem)) continue;
                events.Add(new ResetEventItem {
                    Item = ownerItem,
                    KindLabel = EventKindName(me.Kind, true),
                    IsWeekly = true,
                    IsManual = true,
                    ManualEntryId = me.Id,
                    LocalTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(me.TimestampUnix).ToLocalTime()
                });
            }
            events = events.OrderBy(ev => ev.LocalTime).ToList();

            var filteredItems = currentItems.Where(it => String.IsNullOrEmpty(selectedVizAccountKey) || it.Account.Key == selectedVizAccountKey).ToList();
            string cardCountText = "—";
            if (filteredItems.Count > 0 && filteredItems.All(it => it.Quota != null && it.Quota.ResetCards.HasValue)) {
                cardCountText = filteredItems.Sum(it => it.Quota.ResetCards.Value).ToString(CultureInfo.InvariantCulture);
            }

            var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var headLeft = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var title = new TextBlock {
                FontFamily = SansFont,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            };
            headLeft.Children.Add(title);

            if (currentItems.Count > 0) {
                var logBtn = CreateFlatButton(L10n.T("btn_log_reset"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 10.5, new Thickness(7, 2, 7, 2));
                logBtn.Margin = new Thickness(0, 0, 7, 0);
                logBtn.VerticalAlignment = VerticalAlignment.Center;
                logBtn.Click += (s, e) => ShowLogResetDialog();
                headLeft.Children.Add(logBtn);

                headLeft.Children.Add(new TextBlock {
                    Text = L10n.T("cal_cards") + " · " + cardCountText,
                    FontFamily = SansFont,
                    FontSize = 10.5,
                    Foreground = palette.TextMuted,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            Grid.SetColumn(headLeft, 0);
            head.Children.Add(headLeft);

            var bodyHost = new Border { ClipToBounds = true };
            Action<int> updateCalendarView = null;

            var nav = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var prevBtn = CreateFlatButton("‹", Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextSecondary, 14, new Thickness(5, 0, 5, 2));
            prevBtn.Click += (s, e) => { calendarMonth = calendarMonth.AddMonths(-1); selectedCalendarDate = null; updateCalendarView(-1); };

            var todayBtn = CreateTodayIconButton(() => {
                var targetMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var dir = targetMonth > calendarMonth ? 1 : (targetMonth < calendarMonth ? -1 : 0);
                calendarMonth = targetMonth;
                selectedCalendarDate = null;
                updateCalendarView(dir);
            });

            var nextBtn = CreateFlatButton("›", Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextSecondary, 14, new Thickness(5, 0, 5, 2));
            nextBtn.Click += (s, e) => { calendarMonth = calendarMonth.AddMonths(1); selectedCalendarDate = null; updateCalendarView(1); };

            nav.Children.Add(prevBtn);
            nav.Children.Add(todayBtn);
            nav.Children.Add(nextBtn);
            Grid.SetColumn(nav, 1);
            head.Children.Add(nav);
            stack.Children.Add(head);

            if (currentItems.Count > 0) {
                var leg = new WrapPanel { Margin = new Thickness(0, 0, 0, 7) };
                foreach (var item in currentItems) {
                    var chip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 2) };
                    chip.Children.Add(new Ellipse {
                        Width = 6.5, Height = 6.5, Fill = new SolidColorBrush(item.AccentColor),
                        Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center
                    });
                    chip.Children.Add(new TextBlock {
                        Text = ShortAccountLabel(item),
                        FontFamily = SansFont, FontSize = 10, Foreground = palette.TextSecondary
                    });
                    leg.Children.Add(chip);
                }
                stack.Children.Add(leg);
            }

            stack.Children.Add(bodyHost);

            updateCalendarView = dir => {
                var monthStr = (L10n.LangCode == "en")
                    ? calendarMonth.ToString("MMM yyyy", CultureInfo.InvariantCulture)
                    : calendarMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                title.Text = L10n.F("cal_title", monthStr);

                var inner = new StackPanel();
                var splitGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
                splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var clockEl = BuildResetClockCanvas(events, DateTime.Now, selectedCalendarDate);
                clockEl.VerticalAlignment = VerticalAlignment.Center;
                clockEl.HorizontalAlignment = HorizontalAlignment.Center;
                Grid.SetColumn(clockEl, 0);
                splitGrid.Children.Add(clockEl);

                var calGrid = new Grid { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                for (var c = 0; c < 7; c++) calGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var wdHeaders = L10n.T("cal_weekdays").Split(',');
                calGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (var c = 0; c < 7; c++) {
                    var h = new TextBlock {
                        Text = wdHeaders[c],
                        FontFamily = SansFont,
                        FontSize = 9.5,
                        Foreground = palette.TextMuted,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 3)
                    };
                    Grid.SetRow(h, 0);
                    Grid.SetColumn(h, c);
                    calGrid.Children.Add(h);
                }

                var firstOfMonth = calendarMonth;
                var daysInMonth = DateTime.DaysInMonth(firstOfMonth.Year, firstOfMonth.Month);
                var firstDow = (int)firstOfMonth.DayOfWeek;
                var totalRows = (int)Math.Ceiling((firstDow + daysInMonth) / 7.0);
                for (var r = 0; r < totalRows; r++) calGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });

                var todayDate = DateTime.Now.Date;
                var activeSelDate = selectedCalendarDate ?? todayDate;
                for (var day = 1; day <= daysInMonth; day++) {
                    var d = new DateTime(firstOfMonth.Year, firstOfMonth.Month, day);
                    var idx = firstDow + day - 1;
                    var r = 1 + (idx / 7);
                    var c = idx % 7;

                    var dayEvents = events.Where(ev => ev.LocalTime.Date == d).ToList();
                    var isSel = d == activeSelDate;

                    var cellHost = new Grid { Width = 26, Height = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                    if (dayEvents.Count > 0) {
                        var ring = BuildCalendarDayRing(dayEvents);
                        cellHost.Children.Add(ring);
                    }

                    var numCircle = new Border {
                        Width = 18,
                        Height = 18,
                        CornerRadius = new CornerRadius(9),
                        Background = isSel ? palette.TextPrimary : Brushes.Transparent,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock {
                            Text = day.ToString(CultureInfo.InvariantCulture),
                            FontFamily = SansFont,
                            FontSize = 10.5,
                            FontWeight = (isSel || dayEvents.Count > 0) ? FontWeights.SemiBold : FontWeights.Normal,
                            Foreground = isSel ? (palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White) : palette.TextPrimary,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    cellHost.Children.Add(numCircle);

                    var tipLines = dayEvents.Select(FormatEventTip).ToArray();
                    var dayBtn = new Button {
                        Content = cellHost,
                        Width = 28,
                        Height = 28,
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(0),
                        Cursor = Cursors.Hand,
                        FocusVisualStyle = null
                    };
                    if (tipLines.Length > 0) {
                        var capturedDayTip = String.Join("\n", tipLines);
                        AttachHoverHint(dayBtn, () => capturedDayTip, false);
                    }
                    var tpl = new ControlTemplate(typeof(Button));
                    var bd = new FrameworkElementFactory(typeof(Border), "bd");
                    bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
                    bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                    var cp = new FrameworkElementFactory(typeof(ContentPresenter));
                    cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                    cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                    bd.AppendChild(cp);
                    tpl.VisualTree = bd;
                    var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
                    hover.Setters.Add(new Setter(Border.BackgroundProperty, palette.HoverGhostBg, "bd"));
                    tpl.Triggers.Add(hover);
                    dayBtn.Template = tpl;
                    var captured = d;
                    dayBtn.Click += (s, e) => {
                        selectedCalendarDate = (selectedCalendarDate.HasValue && selectedCalendarDate.Value == captured) ? (DateTime?)null : captured;
                        updateCalendarView(0);
                    };

                    Grid.SetRow(dayBtn, r);
                    Grid.SetColumn(dayBtn, c);
                    calGrid.Children.Add(dayBtn);
                }
                Grid.SetColumn(calGrid, 1);
                splitGrid.Children.Add(calGrid);
                inner.Children.Add(splitGrid);

                // Reset timeline list
                var shownEvents = selectedCalendarDate.HasValue
                    ? events.Where(ev => ev.LocalTime.Date == selectedCalendarDate.Value).ToList()
                    : events.Where(ev => ev.LocalTime.Date >= todayDate).ToList();

                var listHeader = selectedCalendarDate.HasValue
                    ? L10n.F("cal_day_list", L10n.LangCode == "en"
                        ? selectedCalendarDate.Value.ToString("MMM d", CultureInfo.InvariantCulture)
                        : selectedCalendarDate.Value.ToString("MM-dd", CultureInfo.InvariantCulture))
                    : L10n.T("cal_all_list");
                inner.Children.Add(new TextBlock {
                    Text = listHeader,
                    FontFamily = SansFont,
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = palette.TextMuted,
                    Margin = new Thickness(0, 8, 0, 5)
                });

                if (shownEvents.Count == 0) {
                    inner.Children.Add(new TextBlock {
                        Text = L10n.T("cal_empty"),
                        FontFamily = SansFont,
                        FontSize = 11,
                        Foreground = palette.TextMuted
                    });
                } else {
                    foreach (var ev in shownEvents) {
                        var er = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                        er.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        er.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        er.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        er.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        var dot = new Ellipse {
                            Width = 6.5, Height = 6.5,
                            Fill = ev.IsPrimaryWindow ? Brushes.Transparent : (Brush)new SolidColorBrush(ev.Item.AccentColor),
                            Stroke = new SolidColorBrush(ev.Item.AccentColor),
                            StrokeThickness = ev.IsPrimaryWindow ? 1.5 : 0,
                            Margin = new Thickness(0, 0, 7, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Grid.SetColumn(dot, 0); er.Children.Add(dot);

                        var nameTxt = new TextBlock {
                            Text = ShortAccountLabel(ev.Item) + " · " + ev.KindLabel,
                            FontFamily = SansFont,
                            FontSize = 11,
                            Foreground = palette.TextPrimary,
                            TextWrapping = TextWrapping.Wrap
                        };
                        Grid.SetColumn(nameTxt, 1); er.Children.Add(nameTxt);

                        var dayPrefix = ev.LocalTime.Date == todayDate ? L10n.T("day_today") : (ev.LocalTime.Date == todayDate.AddDays(1) ? L10n.T("day_tomorrow") : ev.LocalTime.ToString("MM-dd ", CultureInfo.InvariantCulture));
                        var cdSuffix = ev.Window != null ? (" (" + ev.Window.FormatShortCountdown() + ")") : "";
                        var timeTxt = new TextBlock {
                            Text = dayPrefix + ev.LocalTime.ToString("HH:mm", CultureInfo.InvariantCulture) + cdSuffix,
                            FontFamily = SansFont,
                            FontSize = 10.5,
                            Foreground = palette.TextSecondary,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Grid.SetColumn(timeTxt, 2); er.Children.Add(timeTxt);

                        if (ev.IsManual) {
                            var entryId = ev.ManualEntryId;
                            var delBtn = CreateFlatButton("×", Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextMuted, 12, new Thickness(4, 0, 4, 1));
                            delBtn.Margin = new Thickness(4, 0, 0, 0);
                            delBtn.Click += (s, e) => {
                                if (DeleteManualResetRequested != null) DeleteManualResetRequested(entryId);
                            };
                            Grid.SetColumn(delBtn, 3); er.Children.Add(delBtn);
                        }

                        inner.Children.Add(er);
                    }
                }

                bodyHost.Child = inner;
                if (dir != 0) {
                    AnimateRegion(inner, dir * 14.0, 140);
                }
            };

            updateCalendarView(0);
            return stack;
        }

        private Button CreateTodayIconButton(Action onClick) {
            var iconCanvas = new Canvas { Width = 15, Height = 15 };
            iconCanvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 2,3.5 H 13 A 1.5,1.5 0 0 1 14.5,5 V 12.5 A 1.5,1.5 0 0 1 13,14 H 2 A 1.5,1.5 0 0 1 0.5,12.5 V 5 A 1.5,1.5 0 0 1 2,3.5 Z"),
                Stroke = palette.TextPrimary,
                StrokeThickness = 1.25
            });
            iconCanvas.Children.Add(new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 4.5,1.5 V 4 M 10.5,1.5 V 4 M 0.5,6.5 H 14.5"),
                Stroke = palette.TextPrimary,
                StrokeThickness = 1.25,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            var dot = new Ellipse { Width = 3.2, Height = 3.2, Fill = palette.TextPrimary };
            Canvas.SetLeft(dot, 5.9);
            Canvas.SetTop(dot, 8.7);
            iconCanvas.Children.Add(dot);

            var btn = new Button {
                Content = iconCanvas,
                Width = 24,
                Height = 22,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Margin = new Thickness(1, 0, 1, 0),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            AttachHoverHint(btn, () => L10n.T("cal_go_today"), false);
            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, palette.HoverGhostBg, "bd"));
            tpl.Triggers.Add(hover);
            btn.Template = tpl;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void ShowLogResetDialog() {
            if (currentItems.Count == 0) return;
            modalOpen = true;
            palette = ThemePalette.Create(currentSettings.Theme);
            var card = CreateOverlayCard(L10n.T("dlg_log_title"));

            var selectedIdx = 0;
            var defaultKey = !String.IsNullOrEmpty(selectedVizAccountKey)
                ? selectedVizAccountKey
                : (currentItems.FirstOrDefault(x => x.Active) ?? currentItems[0]).Account.Key;
            var foundIdx = currentItems.FindIndex(x => x.Account.Key == defaultKey);
            if (foundIdx >= 0) selectedIdx = foundIdx;

            var selectedKind = 0;
            var kindNames = new[] { L10n.T("kind_auto"), L10n.T("kind_granted"), L10n.T("kind_used"), L10n.T("kind_expires") };

            var nowLocal = DateTime.Now;
            var chosenDate = (selectedCalendarDate ?? nowLocal.Date).Date;
            var pickerMonth = new DateTime(chosenDate.Year, chosenDate.Month, 1);

            // Account Selector
            card.Children.Add(new TextBlock {
                Text = L10n.T("lbl_account"),
                FontFamily = SansFont, FontSize = 11, FontWeight = FontWeights.Medium,
                Foreground = palette.TextMuted, Margin = new Thickness(0, 12, 0, 4)
            });
            var accListPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0) };
            var accLabel = new TextBlock { FontFamily = SansFont, FontSize = 12, Foreground = palette.TextPrimary, TextTrimming = TextTrimming.CharacterEllipsis };
            Action updateAccBtn = () => {
                var it = currentItems[selectedIdx];
                accLabel.Text = ShortAccountLabel(it) + " · " + it.Account.Email;
            };
            updateAccBtn();
            var accBtn = BuildDialogPickerButton(accLabel, () => {
                accListPanel.Visibility = accListPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            });
            card.Children.Add(accBtn);
            for (var i = 0; i < currentItems.Count; i++) {
                var capI = i;
                var it = currentItems[i];
                var optBtn = CreateFlatButton(ShortAccountLabel(it) + " · " + it.Account.Email, palette.SubtleSurface, palette.HoverGhostBg, Brushes.Transparent, palette.TextPrimary, 11.5, new Thickness(10, 5, 10, 5));
                optBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
                optBtn.Margin = new Thickness(0, 2, 0, 0);
                optBtn.Click += (s, e) => { selectedIdx = capI; updateAccBtn(); accListPanel.Visibility = Visibility.Collapsed; };
                accListPanel.Children.Add(optBtn);
            }
            card.Children.Add(accListPanel);

            // Kind Selector
            card.Children.Add(new TextBlock {
                Text = L10n.T("lbl_event_type"),
                FontFamily = SansFont, FontSize = 11, FontWeight = FontWeights.Medium,
                Foreground = palette.TextMuted, Margin = new Thickness(0, 10, 0, 4)
            });
            var kindListPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0) };
            var kindLabel = new TextBlock { Text = kindNames[selectedKind], FontFamily = SansFont, FontSize = 12, Foreground = palette.TextPrimary };
            var kindBtn = BuildDialogPickerButton(kindLabel, () => {
                kindListPanel.Visibility = kindListPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            });
            card.Children.Add(kindBtn);
            for (var k = 0; k < kindNames.Length; k++) {
                var capK = k;
                var optBtn = CreateFlatButton(kindNames[k], palette.SubtleSurface, palette.HoverGhostBg, Brushes.Transparent, palette.TextPrimary, 11.5, new Thickness(10, 5, 10, 5));
                optBtn.HorizontalContentAlignment = HorizontalAlignment.Left;
                optBtn.Margin = new Thickness(0, 2, 0, 0);
                optBtn.Click += (s, e) => { selectedKind = capK; kindLabel.Text = kindNames[capK]; kindListPanel.Visibility = Visibility.Collapsed; };
                kindListPanel.Children.Add(optBtn);
            }
            card.Children.Add(kindListPanel);

            // Centered Date & Time Stamp Bar + Inline Mini Day Picker
            card.Children.Add(new TextBlock {
                Text = L10n.T("lbl_event_time"),
                FontFamily = SansFont, FontSize = 11, FontWeight = FontWeights.Medium,
                Foreground = palette.TextMuted, Margin = new Thickness(0, 10, 0, 5)
            });

            var dayToggleBtn = CreateFlatButton(chosenDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextPrimary, 13, new Thickness(8, 5, 8, 5));
            dayToggleBtn.FontWeight = FontWeights.Medium;

            var timeBox = new TextBox {
                Text = nowLocal.ToString("HH:mm", CultureInfo.InvariantCulture),
                MaxLength = 5,
                Width = 54,
                FontFamily = SansFont,
                FontSize = 13,
                FontWeight = FontWeights.Medium,
                Foreground = palette.TextPrimary,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            var stampContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            stampContent.Children.Add(dayToggleBtn);
            stampContent.Children.Add(new TextBlock { Text = "·", Foreground = palette.TextMuted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 2, 0) });
            stampContent.Children.Add(timeBox);

            var stampBar = new Border {
                Background = palette.BtnBg,
                BorderBrush = palette.BtnBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Height = 34,
                Padding = new Thickness(8, 0, 8, 0),
                Child = stampContent
            };
            card.Children.Add(stampBar);

            var dayPickerHost = new Border {
                MaxWidth = 264,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(8),
                Background = palette.BtnBg,
                BorderBrush = palette.BtnBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Visibility = Visibility.Collapsed
            };

            Action renderInlineDays = null;
            renderInlineDays = () => {
                var dpStack = new StackPanel();
                var dpHead = new Grid { Margin = new Thickness(0, 0, 0, 5) };
                dpHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                dpHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                dpHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dpPrev = CreateFlatButton("‹", Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextSecondary, 13, new Thickness(6, 0, 6, 2));
                dpPrev.Click += (s, e) => { pickerMonth = pickerMonth.AddMonths(-1); renderInlineDays(); };
                Grid.SetColumn(dpPrev, 0); dpHead.Children.Add(dpPrev);

                var mTitle = L10n.LangCode == "en"
                    ? pickerMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
                    : pickerMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                var dpTitle = new TextBlock {
                    Text = mTitle, FontFamily = SansFont, FontSize = 12, FontWeight = FontWeights.SemiBold,
                    Foreground = palette.TextPrimary, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(dpTitle, 1); dpHead.Children.Add(dpTitle);

                var dpNext = CreateFlatButton("›", Brushes.Transparent, palette.HoverGhostBg, Brushes.Transparent, palette.TextSecondary, 13, new Thickness(6, 0, 6, 2));
                dpNext.Click += (s, e) => { pickerMonth = pickerMonth.AddMonths(1); renderInlineDays(); };
                Grid.SetColumn(dpNext, 2); dpHead.Children.Add(dpNext);
                dpStack.Children.Add(dpHead);

                var dpGrid = new Grid();
                for (var c = 0; c < 7; c++) dpGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                dpGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var wds = L10n.T("cal_weekdays").Split(',');
                for (var c = 0; c < 7; c++) {
                    var wdTb = new TextBlock {
                        Text = wds[c], FontFamily = SansFont, FontSize = 10, Foreground = palette.TextMuted,
                        HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4)
                    };
                    Grid.SetRow(wdTb, 0); Grid.SetColumn(wdTb, c); dpGrid.Children.Add(wdTb);
                }

                var dim = DateTime.DaysInMonth(pickerMonth.Year, pickerMonth.Month);
                var dow = (int)pickerMonth.DayOfWeek;
                var rowsCount = (int)Math.Ceiling((dow + dim) / 7.0);
                for (var r = 0; r < rowsCount; r++) dpGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });

                for (var day = 1; day <= dim; day++) {
                    var dtVal = new DateTime(pickerMonth.Year, pickerMonth.Month, day);
                    var idx = dow + day - 1;
                    var isSel = dtVal == chosenDate;
                    var btn = CreateFlatButton(day.ToString(CultureInfo.InvariantCulture),
                        isSel ? ThemePalette.BrushOf("#087CF5") : Brushes.Transparent,
                        isSel ? ThemePalette.BrushOf("#087CF5") : palette.HoverGhostBg,
                        Brushes.Transparent,
                        isSel ? Brushes.White : palette.TextPrimary,
                        11.5, new Thickness(0));
                    btn.Width = 28; btn.Height = 24;
                    btn.Click += (s, e) => {
                        chosenDate = dtVal;
                        dayToggleBtn.Content = dtVal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        dayPickerHost.Visibility = Visibility.Collapsed;
                    };
                    Grid.SetRow(btn, 1 + idx / 7);
                    Grid.SetColumn(btn, idx % 7);
                    dpGrid.Children.Add(btn);
                }
                dpStack.Children.Add(dpGrid);
                dayPickerHost.Child = dpStack;
            };

            dayToggleBtn.Click += (s, e) => {
                if (dayPickerHost.Visibility == Visibility.Visible) {
                    dayPickerHost.Visibility = Visibility.Collapsed;
                } else {
                    pickerMonth = new DateTime(chosenDate.Year, chosenDate.Month, 1);
                    renderInlineDays();
                    dayPickerHost.Visibility = Visibility.Visible;
                }
            };
            card.Children.Add(dayPickerHost);

            var errTb = new TextBlock {
                Text = "", FontFamily = SansFont, FontSize = 11, Foreground = palette.RedText,
                Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed
            };
            card.Children.Add(errTb);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var cancelBtn = CreateFlatButton(L10n.T("btn_cancel"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 12, new Thickness(13, 6, 13, 6));
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => CloseOverlay();

            var saveBtn = CreateFlatButton(L10n.T("btn_save"), ThemePalette.BrushOf("#087CF5"), ThemePalette.BrushOf("#006AE0"), Brushes.Transparent, Brushes.White, 12, new Thickness(15, 6, 15, 6));
            saveBtn.FontWeight = FontWeights.SemiBold;
            saveBtn.Click += (s, e) => {
                var txt = (timeBox.Text ?? "").Trim();
                int hh = 0, mm = 0;
                var parts = txt.Split(':');
                var valid = parts.Length == 2 && parts[0].Length == 2 && parts[1].Length == 2
                    && Int32.TryParse(parts[0], out hh) && Int32.TryParse(parts[1], out mm)
                    && hh >= 0 && hh <= 23 && mm >= 0 && mm <= 59;
                if (!valid) {
                    errTb.Text = L10n.T("time_invalid");
                    errTb.Visibility = Visibility.Visible;
                    return;
                }
                var localDt = new DateTime(chosenDate.Year, chosenDate.Month, chosenDate.Day, hh, mm, 0, DateTimeKind.Local);
                var unix = (long)(localDt.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                var accountKey = currentItems[selectedIdx].Account.Key;
                calendarMonth = new DateTime(chosenDate.Year, chosenDate.Month, 1);
                selectedCalendarDate = chosenDate;
                CloseOverlay();
                if (AddManualResetRequested != null) AddManualResetRequested(accountKey, selectedKind, unix);
            };

            actions.Children.Add(cancelBtn);
            actions.Children.Add(saveBtn);
            card.Children.Add(actions);

            ShowOverlayCard(card);
        }

        private Button BuildDialogPickerButton(TextBlock label, Action onClick) {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            label.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(label, 0);
            g.Children.Add(label);
            var chev = new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 1,2 L 4.5,5.5 L 8,2"),
                Stroke = palette.TextMuted,
                StrokeThickness = 1.4,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(chev, 1);
            g.Children.Add(chev);

            var btn = new Button {
                Content = g,
                Background = palette.BtnBg,
                BorderBrush = palette.BtnBorder,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, palette.BtnHover, "bd"));
            tpl.Triggers.Add(hover);
            btn.Template = tpl;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        // 24-hour reset clock canvas synchronized with macOS clock-calendar view
        private Canvas BuildResetClockCanvas(List<ResetEventItem> events, DateTime nowLocal, DateTime? selectedDate) {
            var canvas = new Canvas { Width = 140, Height = 140 };
            const double cx = 70.0;
            const double cy = 70.0;
            const double outerR = 54.0;

            var target = (selectedDate ?? nowLocal.Date).Date;
            var isToday = target == nowLocal.Date;
            var nowHr = nowLocal.Hour + nowLocal.Minute / 60.0;

            var shown = isToday
                ? events.Where(ev => ev.LocalTime >= nowLocal && ev.LocalTime <= nowLocal.AddHours(24)).OrderBy(ev => ev.LocalTime).ToList()
                : events.Where(ev => ev.LocalTime.Date == target).OrderBy(ev => ev.LocalTime).ToList();

            // Outer clock dial circle
            var dial = new Ellipse {
                Width = outerR * 2,
                Height = outerR * 2,
                Stroke = palette.Divider,
                StrokeThickness = 1.0
            };
            Canvas.SetLeft(dial, cx - outerR);
            Canvas.SetTop(dial, cy - outerR);
            canvas.Children.Add(dial);

            // 24 hourly tick lines
            for (var h = 0; h < 24; h++) {
                var major = (h % 6) == 0;
                var r0 = major ? 49.5 : 51.5;
                var p0 = ClockPoint(cx, cy, r0, h);
                var p1 = ClockPoint(cx, cy, outerR, h);
                canvas.Children.Add(new Line {
                    X1 = p0.X, Y1 = p0.Y, X2 = p1.X, Y2 = p1.Y,
                    Stroke = palette.TextMuted,
                    Opacity = major ? 0.70 : 0.28,
                    StrokeThickness = major ? 1.3 : 0.85
                });
            }

            // Cardinal hour labels: 00 (top), 06 (right), 12 (bottom), 18 (left)
            AddClockNumeral(canvas, "00", cx - 7, 1.5);
            AddClockNumeral(canvas, "06", 126.5, cy - 6.5);
            AddClockNumeral(canvas, "12", cx - 7, 126.5);
            AddClockNumeral(canvas, "18", 1.5, cy - 6.5);

            // Orbit arcs / spokes & event dots across 4 concentric tracks
            for (var i = 0; i < shown.Count; i++) {
                var ev = shown[i];
                var eh = ev.LocalTime.Hour + ev.LocalTime.Minute / 60.0;
                var r = 45.0 - (i % 4) * 6.0;
                var col = ev.Item.AccentColor;
                var mp = ClockPoint(cx, cy, r, eh);
                var tip = FormatEventTip(ev);

                if (isToday) {
                    var diff = (eh - nowHr + 24.0) % 24.0;
                    if (diff >= 0.05) {
                        var arcBrush = new SolidColorBrush(Color.FromArgb(72, col.R, col.G, col.B));
                        if (diff >= 23.95) {
                            var fullArc = new Ellipse { Width = r * 2, Height = r * 2, Stroke = arcBrush, StrokeThickness = 3.6 };
                            Canvas.SetLeft(fullArc, cx - r);
                            Canvas.SetTop(fullArc, cy - r);
                            canvas.Children.Add(fullArc);

                            var hitArc = new Ellipse { Width = r * 2, Height = r * 2, Stroke = Brushes.Transparent, StrokeThickness = 8.0, Cursor = Cursors.Help };
                            Canvas.SetLeft(hitArc, cx - r);
                            Canvas.SetTop(hitArc, cy - r);
                            AttachHoverHint(hitArc, () => tip, false);
                            canvas.Children.Add(hitArc);
                        } else {
                            var geom = CreateClockwiseArcGeometry(cx, cy, r, HourToDeg(nowHr), HourToDeg(eh));
                            canvas.Children.Add(new System.Windows.Shapes.Path {
                                Data = geom,
                                Stroke = arcBrush,
                                StrokeThickness = 3.6,
                                StrokeStartLineCap = PenLineCap.Round,
                                StrokeEndLineCap = PenLineCap.Round
                            });
                            var hitArcPath = new System.Windows.Shapes.Path {
                                Data = geom,
                                Stroke = Brushes.Transparent,
                                StrokeThickness = 8.0,
                                Cursor = Cursors.Help
                            };
                            AttachHoverHint(hitArcPath, () => tip, false);
                            canvas.Children.Add(hitArcPath);
                        }
                    }
                } else {
                    canvas.Children.Add(new Line {
                        X1 = cx, Y1 = cy, X2 = mp.X, Y2 = mp.Y,
                        Stroke = new SolidColorBrush(Color.FromArgb(72, col.R, col.G, col.B)),
                        StrokeThickness = 1.4
                    });
                    var hitSpoke = new Line {
                        X1 = cx, Y1 = cy, X2 = mp.X, Y2 = mp.Y,
                        Stroke = Brushes.Transparent,
                        StrokeThickness = 7.0,
                        Cursor = Cursors.Help
                    };
                    AttachHoverHint(hitSpoke, () => tip, false);
                    canvas.Children.Add(hitSpoke);
                }

                var evHit = new Ellipse { Width = 12, Height = 12, Fill = Brushes.Transparent, Cursor = Cursors.Help };
                Canvas.SetLeft(evHit, mp.X - 6.0);
                Canvas.SetTop(evHit, mp.Y - 6.0);

                var dotSz = ev.IsPrimaryWindow ? 6.8 : 7.2;
                var evDot = new Ellipse {
                    Width = dotSz,
                    Height = dotSz,
                    Fill = ev.IsPrimaryWindow ? palette.ShellBg : (Brush)new SolidColorBrush(col),
                    Stroke = ev.IsPrimaryWindow ? new SolidColorBrush(col) : null,
                    StrokeThickness = ev.IsPrimaryWindow ? 1.8 : 0,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(evDot, mp.X - dotSz / 2.0);
                Canvas.SetTop(evDot, mp.Y - dotSz / 2.0);

                evHit.MouseEnter += (s, e) => {
                    evDot.RenderTransform = new ScaleTransform(1.28, 1.28, dotSz / 2.0, dotSz / 2.0);
                    ShowHoverHint(tip, e.GetPosition(rootHost), false);
                };
                evHit.MouseMove += (s, e) => ShowHoverHint(tip, e.GetPosition(rootHost), false);
                evHit.MouseLeave += (s, e) => {
                    evDot.RenderTransform = Transform.Identity;
                    HideHoverHint();
                };

                canvas.Children.Add(evDot);
                canvas.Children.Add(evHit);
            }

            // Current-time radial hand when viewing today
            if (isToday) {
                var hp = ClockPoint(cx, cy, 46.0, nowHr);
                canvas.Children.Add(new Line {
                    X1 = cx, Y1 = cy, X2 = hp.X, Y2 = hp.Y,
                    Stroke = palette.TextPrimary,
                    StrokeThickness = 1.6,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }

            // Inner hub badge showing selected day & next countdown/time
            const double hubR = 21.5;
            var hubBg = new Ellipse {
                Width = hubR * 2,
                Height = hubR * 2,
                Fill = palette.ShellBg,
                Opacity = 0.94,
                Stroke = palette.Divider,
                StrokeThickness = 0.9
            };
            Canvas.SetLeft(hubBg, cx - hubR);
            Canvas.SetTop(hubBg, cy - hubR);
            canvas.Children.Add(hubBg);

            var lblTop = isToday ? L10n.T("cal_today") : target.ToString("MM-dd", CultureInfo.InvariantCulture);
            var lblMain = shown.Count > 0
                ? (isToday
                    ? FormatCompactHours(Math.Max(0.02, (shown[0].LocalTime - nowLocal).TotalHours))
                    : shown[0].LocalTime.ToString("HH:mm", CultureInfo.InvariantCulture))
                : nowLocal.ToString("HH:mm", CultureInfo.InvariantCulture);

            var hubStack = new StackPanel {
                Width = hubR * 2,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            hubStack.Children.Add(new TextBlock {
                Text = lblTop,
                FontFamily = SansFont,
                FontSize = 8.5,
                Foreground = palette.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            hubStack.Children.Add(new TextBlock {
                Text = lblMain,
                FontFamily = SansFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            Canvas.SetLeft(hubStack, cx - hubR);
            Canvas.SetTop(hubStack, cy - 12.5);
            canvas.Children.Add(hubStack);

            return canvas;
        }

        private void AddClockNumeral(Canvas canvas, string text, double left, double top) {
            var tb = new TextBlock {
                Text = text,
                FontFamily = SansFont,
                FontSize = 8.5,
                Foreground = palette.TextMuted
            };
            Canvas.SetLeft(tb, left);
            Canvas.SetTop(tb, top);
            canvas.Children.Add(tb);
        }

        private Canvas BuildCalendarDayRing(List<ResetEventItem> dayEvents) {
            var colors = new List<Color>();
            var seen = new HashSet<string>();
            foreach (var ev in dayEvents) {
                if (seen.Add(ev.Item.Account.Key)) colors.Add(ev.Item.AccentColor);
            }
            var canvas = new Canvas { Width = 26, Height = 26, IsHitTestVisible = false };
            const double c = 13.0;
            const double r = 11.2;
            if (colors.Count == 1) {
                var ring = new Ellipse {
                    Width = r * 2,
                    Height = r * 2,
                    Stroke = new SolidColorBrush(colors[0]),
                    StrokeThickness = 1.9
                };
                Canvas.SetLeft(ring, c - r);
                Canvas.SetTop(ring, c - r);
                canvas.Children.Add(ring);
                return canvas;
            }
            var span = 360.0 / colors.Count;
            var gap = Math.Min(16.0, span * 0.22);
            for (var i = 0; i < colors.Count; i++) {
                var startDeg = -90.0 + i * span + gap * 0.5;
                var endDeg = startDeg + (span - gap);
                canvas.Children.Add(new System.Windows.Shapes.Path {
                    Data = CreateClockwiseArcGeometry(c, c, r, startDeg, endDeg),
                    Stroke = new SolidColorBrush(colors[i]),
                    StrokeThickness = 1.9,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
            return canvas;
        }

        private static double HourToDeg(double hour24) {
            return (hour24 / 24.0) * 360.0 - 90.0;
        }

        private static Point ClockPoint(double cx, double cy, double r, double hour24) {
            var rad = HourToDeg(hour24) * Math.PI / 180.0;
            return new Point(cx + r * Math.Cos(rad), cy + r * Math.Sin(rad));
        }

        private static Geometry CreateClockwiseArcGeometry(double cx, double cy, double r, double startDeg, double endDeg) {
            var sweep = (endDeg - startDeg) % 360.0;
            if (sweep < 0) sweep += 360.0;
            var rad0 = startDeg * Math.PI / 180.0;
            var rad1 = (startDeg + sweep) * Math.PI / 180.0;
            var p0 = new Point(cx + r * Math.Cos(rad0), cy + r * Math.Sin(rad0));
            var p1 = new Point(cx + r * Math.Cos(rad1), cy + r * Math.Sin(rad1));
            var seg = new ArcSegment(p1, new Size(r, r), 0, sweep > 180.0, SweepDirection.Clockwise, true);
            var fig = new PathFigure(p0, new PathSegment[] { seg }, false);
            return new PathGeometry(new[] { fig });
        }

        private static string ShortAccountLabel(AccountViewItem item) {
            if (item == null || item.Account == null) return "";
            if (!String.IsNullOrWhiteSpace(item.Alias)) return item.Alias;
            var email = item.Account.Email ?? "";
            var at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }

        private Border BuildExpiredBox(Account account, string msg) {
            var box = new Border {
                Background = palette.RedSoft,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(14, 2, 0, 0)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBlock {
                Text = String.IsNullOrEmpty(msg) ? L10n.T("expired_default") : msg,
                FontFamily = SansFont,
                FontSize = 11,
                Foreground = palette.RedText,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            var relogin = CreateFlatButton(L10n.T("btn_relogin"), palette.Red, ThemePalette.BrushOf("#B71C1C"), palette.Red, Brushes.White, 11, new Thickness(9, 3.5, 9, 3.5));
            relogin.FontWeight = FontWeights.SemiBold;
            relogin.IsEnabled = !busy;
            relogin.Click += (s, e) => {
                if (ReloginAccountRequested != null) ReloginAccountRequested(account);
            };
            Grid.SetColumn(relogin, 1);
            g.Children.Add(relogin);

            box.Child = g;
            return box;
        }

        private Border BuildErrorBox(Account account, string msg) {
            var box = new Border {
                Background = palette.SubtleSurface,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(14, 2, 0, 0)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBlock {
                Text = msg,
                FontFamily = SansFont,
                FontSize = 11,
                Foreground = palette.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            var retry = CreateFlatButton(L10n.T("btn_retry"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11, new Thickness(9, 3.5, 9, 3.5));
            retry.Click += (s, e) => {
                if (RefreshOneRequested != null) RefreshOneRequested(account);
            };
            Grid.SetColumn(retry, 1);
            g.Children.Add(retry);

            box.Child = g;
            return box;
        }

        private Border BuildStatusStrip() {
            if (String.IsNullOrWhiteSpace(currentMessage)) {
                statusBanner.Visibility = Visibility.Collapsed;
                return statusBanner;
            }
            statusBanner.Visibility = Visibility.Visible;
            statusBanner.Margin = new Thickness(16, 4, 16, 6);
            statusBanner.CornerRadius = new CornerRadius(6);
            statusBanner.Padding = new Thickness(10, 6, 10, 6);
            statusBanner.Background = currentMessageIsError ? palette.RedSoft : palette.SubtleSurface;
            statusText.Text = currentMessage;
            statusText.FontFamily = SansFont;
            statusText.FontSize = 11.5;
            statusText.Foreground = currentMessageIsError ? palette.RedText : palette.TextSecondary;
            statusText.TextWrapping = TextWrapping.Wrap;
            statusBanner.Child = statusText;
            return statusBanner;
        }

        private StackPanel BuildFooter() {
            var wrap = new StackPanel();
            wrap.Children.Add(new Border { Height = 1, Background = palette.Divider });

            var footer = new Border {
                Padding = new Thickness(12, 10, 12, 12)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftBtns = new StackPanel { Orientation = Orientation.Horizontal };
            var hasActive = currentItems.Any(x => x.Active);
            var saveBtn = CreateFlatButton(L10n.T("btn_save_cur"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11.5, new Thickness(8, 5.5, 8, 5.5));
            saveBtn.Margin = new Thickness(0, 0, 5, 0);
            saveBtn.IsEnabled = hasActive && !busy;
            saveBtn.Click += (s, e) => {
                if (SaveCurrentRequested != null) SaveCurrentRequested();
            };

            var importBtn = CreateFlatButton(L10n.T("btn_import"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11.5, new Thickness(8, 5.5, 8, 5.5));
            importBtn.Margin = new Thickness(0, 0, 5, 0);
            importBtn.IsEnabled = !busy;
            importBtn.Click += (s, e) => {
                if (ImportFileRequested != null) ImportFileRequested();
            };
            leftBtns.Children.Add(saveBtn);
            leftBtns.Children.Add(importBtn);
            leftBtns.Children.Add(BuildFooterHelpIcon());
            Grid.SetColumn(leftBtns, 0);
            g.Children.Add(leftBtns);

            var addFg = palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White;
            var addBtn = CreateFlatButton(L10n.T("btn_add"), palette.Accent, palette.AccentHover, palette.Accent, addFg, 11.5, new Thickness(10, 5.5, 10, 5.5));
            addBtn.FontWeight = FontWeights.SemiBold;
            addBtn.IsEnabled = !busy;
            addBtn.Click += (s, e) => {
                if (AddAccountRequested != null) AddAccountRequested();
            };
            Grid.SetColumn(addBtn, 2);
            g.Children.Add(addBtn);

            footer.Child = g;
            wrap.Children.Add(footer);
            return wrap;
        }

        private UIElement BuildFooterHelpIcon() {
            var infoBadge = new Border {
                Width = 13,
                Height = 13,
                CornerRadius = new CornerRadius(6.5),
                BorderBrush = palette.TextMuted,
                BorderThickness = new Thickness(1),
                Background = Brushes.Transparent,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Help,
                Opacity = 0.7,
                Margin = new Thickness(0, 0, 2, 0),
                Child = new TextBlock {
                    Text = "i",
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 9,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = palette.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, -0.5, 0, 0)
                }
            };
            AttachHoverHint(infoBadge, () => "HELP", true);
            infoBadge.MouseEnter += (s, e) => { infoBadge.Opacity = 1.0; infoBadge.BorderBrush = ThemePalette.BrushOf("#1684FA"); };
            infoBadge.MouseLeave += (s, e) => { infoBadge.Opacity = 0.7; infoBadge.BorderBrush = palette.TextMuted; };
            return infoBadge;
        }

        private ScrollViewer BuildSettingsView() {
            var sv = new ScrollViewer {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = Math.Max(360, maxWorkingDip - 110),
                Padding = new Thickness(16, 10, 16, 14)
            };
            var stack = new StackPanel();

            stack.Children.Add(CreateSectionHeader(L10n.T("sec_appearance")));
            var sec1 = new List<UIElement>();
            sec1.Add(CreateChoiceRow(L10n.T("lbl_language"),
                new[] { "auto", "zh-CN", "zh-TW", "en", "ja", "ko" },
                new[] { L10n.T("theme_auto"), "简中", "繁中", "EN", "日本語", "한국어" },
                String.IsNullOrEmpty(currentSettings.Language) ? "auto" : currentSettings.Language,
                val => {
                    currentSettings.Language = val;
                    L10n.SetLanguage(val);
                    pendingSubFade = true;
                    if (SettingsChanged != null) SettingsChanged(currentSettings);
                    Rebuild();
                }));
            sec1.Add(CreateChoiceRow(L10n.T("lbl_theme"),
                new[] { "auto", "light", "dark" },
                new[] { L10n.T("theme_auto"), L10n.T("theme_light"), L10n.T("theme_dark") },
                currentSettings.Theme, val => {
                    currentSettings.Theme = val;
                    pendingSubFade = true;
                    if (SettingsChanged != null) SettingsChanged(currentSettings);
                    Rebuild();
                }));
            sec1.Add(CreateChoiceRow(L10n.T("lbl_quota_disp"),
                new[] { "rem", "used" },
                new[] { L10n.T("disp_rem"), L10n.T("disp_used") },
                currentSettings.ShowRemaining ? "rem" : "used", val => {
                    currentSettings.ShowRemaining = (val == "rem");
                    if (SettingsChanged != null) SettingsChanged(currentSettings);
                    Rebuild();
                }));
            stack.Children.Add(BuildCleanGroup(sec1));

            stack.Children.Add(CreateSectionHeader(L10n.T("sec_sync")));
            var sec2 = new List<UIElement>();
            sec2.Add(CreateChoiceRow(L10n.T("lbl_autorefresh"),
                new[] { "0", "1", "3", "5", "10" },
                new[] { L10n.T("ref_off"), L10n.F("ref_min", 1), L10n.F("ref_min", 3), L10n.F("ref_min", 5), L10n.F("ref_min", 10) },
                currentSettings.AutoRefreshMinutes.ToString(CultureInfo.InvariantCulture), val => {
                    int mins;
                    if (Int32.TryParse(val, out mins)) {
                        currentSettings.AutoRefreshMinutes = mins;
                        if (SettingsChanged != null) SettingsChanged(currentSettings);
                        Rebuild();
                    }
                }));
            sec2.Add(CreateHotkeyRecorderRow());
            sec2.Add(CreateSwitchRow(L10n.T("lbl_restart_desktop"), currentSettings.AutoRestartDesktop, on => {
                currentSettings.AutoRestartDesktop = on;
                if (SettingsChanged != null) SettingsChanged(currentSettings);
                Rebuild();
            }));
            sec2.Add(CreateSwitchRow(L10n.T("lbl_autosave"), currentSettings.AutoSaveCurrent, on => {
                currentSettings.AutoSaveCurrent = on;
                if (SettingsChanged != null) SettingsChanged(currentSettings);
                Rebuild();
            }));
            var startupOn = GetStartupEnabled != null && GetStartupEnabled();
            sec2.Add(CreateSwitchRow(L10n.T("lbl_startup"), startupOn, on => {
                if (SetStartupEnabled != null) SetStartupEnabled(on);
                Rebuild();
            }));
            stack.Children.Add(BuildCleanGroup(sec2));

            stack.Children.Add(CreateSectionHeader(L10n.T("sec_notify")));
            var secNotify = new List<UIElement>();
            secNotify.Add(CreateSwitchRow(L10n.T("lbl_notify_on"), currentSettings.NotificationsEnabled, on => {
                currentSettings.NotificationsEnabled = on;
                if (SettingsChanged != null) SettingsChanged(currentSettings);
                Rebuild();
            }));
            secNotify.Add(CreateChoiceRow(L10n.T("lbl_low_thresh"),
                new[] { "10", "15", "20", "30" },
                new[] { "10%", "15%", "20%", "30%" },
                currentSettings.LowQuotaThreshold.ToString(CultureInfo.InvariantCulture), val => {
                    int pct;
                    if (Int32.TryParse(val, out pct)) {
                        currentSettings.LowQuotaThreshold = pct;
                        if (SettingsChanged != null) SettingsChanged(currentSettings);
                        Rebuild();
                    }
                }));
            secNotify.Add(CreateSwitchRow(L10n.T("lbl_notify_rec"), currentSettings.NotifyRecovery, on => {
                currentSettings.NotifyRecovery = on;
                if (SettingsChanged != null) SettingsChanged(currentSettings);
                Rebuild();
            }));
            var testRow = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            testRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            testRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var testLbl = new TextBlock {
                Text = L10n.T("lbl_test_notify"),
                FontFamily = SansFont,
                FontSize = 12,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(testLbl, 0); testRow.Children.Add(testLbl);
            var testBtn = CreateFlatButton(L10n.T("btn_send_test"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11, new Thickness(10, 3.5, 10, 3.5));
            testBtn.Click += (s, e) => {
                if (TestNotificationRequested != null) TestNotificationRequested();
            };
            Grid.SetColumn(testBtn, 1); testRow.Children.Add(testBtn);
            secNotify.Add(testRow);
            stack.Children.Add(BuildCleanGroup(secNotify));

            stack.Children.Add(CreateSectionHeader(L10n.T("sec_about")));
            var aboutCard = new StackPanel { Margin = new Thickness(0, 8, 0, 6) };
            var aboutTop = new Grid();
            aboutTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            aboutTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hasAutoNew = GithubUpdater.IsNewerVersion(latestReleaseVersion, AppMeta.Version);
            var effHasNew = updateHasNew || hasAutoNew;

            var verLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            verLeft.Children.Add(new TextBlock {
                Text = L10n.F("lbl_win_ver", AppMeta.Version),
                FontFamily = SansFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary
            });
            var effRepo = !String.IsNullOrWhiteSpace(currentSettings.RepoUrl) ? currentSettings.RepoUrl : AppMeta.DefaultRepoUrl;
            var repoDisplay = !String.IsNullOrEmpty(updateStatusMsg)
                ? updateStatusMsg
                : (hasAutoNew
                    ? L10n.F("upd_short_new", latestReleaseVersion)
                    : (!String.IsNullOrWhiteSpace(latestReleaseVersion)
                        ? L10n.F("upd_latest", AppMeta.Version)
                        : (!String.IsNullOrWhiteSpace(effRepo)
                            ? effRepo.Replace("https://", "").Replace("http://", "")
                            : L10n.T("repo_unset"))));
            var repoLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1.5, 0, 0) };
            repoLine.Children.Add(new TextBlock {
                Text = repoDisplay,
                FontFamily = SansFont,
                FontSize = 10,
                Foreground = effHasNew ? palette.Accent : (updateIsError ? palette.RedText : palette.TextMuted),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 175,
                VerticalAlignment = VerticalAlignment.Center
            });
            var editRepoBtn = CreateGhostMiniVectorButton(
                "M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zM20.71 7.04a1.0 1.0 0 0 0 0-1.41l-2.34-2.34a1.0 1.0 0 0 0-1.41 0l-1.83 1.83 3.75 3.75 1.83-1.83z",
                L10n.T("btn_set_repo"), true, 0.75, () => ShowRepoUrlDialog(effRepo, null));
            editRepoBtn.Width = 18;
            editRepoBtn.Height = 18;
            editRepoBtn.Margin = new Thickness(4, 0, 0, 0);
            repoLine.Children.Add(editRepoBtn);
            verLeft.Children.Add(repoLine);
            Grid.SetColumn(verLeft, 0);
            aboutTop.Children.Add(verLeft);

            var aboutBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button checkUpdBtn;
            if (effHasNew && !String.IsNullOrEmpty(latestReleaseVersion)) {
                var targetRelUrl = !String.IsNullOrEmpty(updateReleaseUrl)
                    ? updateReleaseUrl
                    : (GithubUpdater.NormalizeRepoUrl(effRepo) + "/releases");
                var primFg = palette.IsDark ? ThemePalette.BrushOf("#18181B") : Brushes.White;
                checkUpdBtn = CreateFlatButton(L10n.F("upd_ver_btn", latestReleaseVersion),
                    palette.Accent, palette.AccentHover, palette.Accent, primFg, 11, new Thickness(9, 4, 9, 4));
                checkUpdBtn.FontWeight = FontWeights.SemiBold;
                checkUpdBtn.Click += (s, e) => {
                    try { Process.Start(new ProcessStartInfo(targetRelUrl) { UseShellExecute = true }); } catch {}
                };
            } else {
                checkUpdBtn = CreateFlatButton(checkingUpdate ? L10n.T("btn_checking") : L10n.T("btn_check_update"),
                    palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11, new Thickness(9, 4, 9, 4));
                checkUpdBtn.IsEnabled = !checkingUpdate;
                checkUpdBtn.Click += (s, e) => {
                    if (CheckUpdateRequested != null) CheckUpdateRequested();
                };
            }
            checkUpdBtn.Margin = new Thickness(0, 0, 5, 0);
            var ghIcon = new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M12 0.297C5.37 0.297 0 5.67 0 12.297C0 17.6 3.438 22.097 8.205 23.682C8.805 23.795 9.025 23.424 9.025 23.105C9.025 22.82 9.015 22.065 9.01 21.065C5.672 21.789 4.968 19.455 4.968 19.455C4.422 18.07 3.633 17.7 3.633 17.7C2.546 16.956 3.717 16.971 3.717 16.971C4.922 17.055 5.555 18.207 5.555 18.207C6.625 20.042 8.364 19.512 9.05 19.205C9.158 18.429 9.467 17.9 9.81 17.6C7.145 17.3 4.344 16.268 4.344 11.67C4.344 10.36 4.809 9.29 5.579 8.45C5.444 8.147 5.039 6.927 5.684 5.274C5.684 5.274 6.689 4.952 8.984 6.504C9.944 6.237 10.964 6.105 11.984 6.098C13.004 6.105 14.024 6.237 14.984 6.504C17.264 4.952 18.269 5.274 18.269 5.274C18.914 6.927 18.509 8.147 18.389 8.45C19.154 9.29 19.619 10.36 19.619 11.67C19.619 16.28 16.814 17.295 14.144 17.59C14.564 17.95 14.954 18.686 14.954 19.81C14.954 21.416 14.939 22.706 14.939 23.096C14.939 23.411 15.149 23.786 15.764 23.666C20.565 22.092 24 17.592 24 12.297C24 5.67 18.627 0.297 12 0.297Z"),
                Fill = palette.TextPrimary,
                Width = 14.5,
                Height = 14.5,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var repoBtn = CreateFlatButton("", palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11, new Thickness(7, 4.5, 7, 4.5));
            repoBtn.Content = ghIcon;
            repoBtn.ToolTip = L10n.T("btn_open_repo");
            repoBtn.Click += (s, e) => {
                if (OpenRepoRequested != null) OpenRepoRequested();
            };
            aboutBtns.Children.Add(checkUpdBtn);
            aboutBtns.Children.Add(repoBtn);
            Grid.SetColumn(aboutBtns, 1);
            aboutTop.Children.Add(aboutBtns);
            aboutCard.Children.Add(aboutTop);

            if (!String.IsNullOrEmpty(updateStatusMsg)) {
                if (updateHasNew && !String.IsNullOrEmpty(updateReleaseUrl)) {
                    var link = CreateTextLinkButton(updateStatusMsg, palette.Accent, palette.AccentHover, 11, () => {
                        try { Process.Start(new ProcessStartInfo(updateReleaseUrl) { UseShellExecute = true }); } catch {}
                    });
                    link.FontWeight = FontWeights.SemiBold;
                    link.HorizontalAlignment = HorizontalAlignment.Left;
                    link.Margin = new Thickness(0, 6, 0, 0);
                    aboutCard.Children.Add(link);
                } else {
                    aboutCard.Children.Add(new TextBlock {
                        Text = updateStatusMsg,
                        FontFamily = SansFont,
                        FontSize = 11,
                        Foreground = updateIsError ? palette.RedText : palette.GreenText,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 6, 0, 0)
                    });
                }
            }
            stack.Children.Add(BuildCleanGroup(new List<UIElement> { aboutCard }));

            stack.Children.Add(CreateSectionHeader(L10n.T("sec_storage")));
            var infoCard = new StackPanel { Margin = new Thickness(0, 8, 0, 6) };
            infoCard.Children.Add(new TextBlock {
                Text = L10n.T("env_native"),
                FontFamily = SansFont,
                FontSize = 11.5,
                Foreground = palette.GreenText,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            });
            if (!String.IsNullOrEmpty(currentCliInfo)) {
                infoCard.Children.Add(new TextBlock {
                    Text = currentCliInfo,
                    FontFamily = SansFont,
                    FontSize = 11,
                    Foreground = palette.TextSecondary,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 4)
                });
            }
            infoCard.Children.Add(new TextBlock {
                Text = "CODEX_HOME: " + currentHome,
                FontFamily = SansFont,
                FontSize = 10.5,
                Foreground = palette.TextMuted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 9)
            });

            var tools = new WrapPanel();
            var openDirBtn = CreateFlatButton(L10n.T("btn_open_dir"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11.5, new Thickness(10, 5, 10, 5));
            openDirBtn.Margin = new Thickness(0, 0, 7, 6);
            openDirBtn.Click += (s, e) => {
                if (OpenCodexHomeRequested != null) OpenCodexHomeRequested();
            };
            var scanBtn = CreateFlatButton(L10n.T("btn_scan_dir"), palette.BtnBg, palette.BtnHover, palette.BtnBorder, palette.TextPrimary, 11.5, new Thickness(10, 5, 10, 5));
            scanBtn.Margin = new Thickness(0, 0, 7, 6);
            scanBtn.Click += (s, e) => {
                SwitchTab(0);
                if (ScanCodexAccountsRequested != null) ScanCodexAccountsRequested();
            };
            var quitBtn = CreateFlatButton(L10n.T("btn_quit"), palette.RedSoft, palette.Red, Brushes.Transparent, palette.RedText, 11.5, new Thickness(10, 5, 10, 5));
            quitBtn.Margin = new Thickness(0, 0, 0, 6);
            quitBtn.Click += (s, e) => {
                if (QuitRequested != null) QuitRequested();
            };
            tools.Children.Add(openDirBtn);
            tools.Children.Add(scanBtn);
            tools.Children.Add(quitBtn);
            infoCard.Children.Add(tools);
            stack.Children.Add(BuildCleanGroup(new List<UIElement> { infoCard }));

            sv.Content = stack;
            return sv;
        }

        private TextBlock CreateSectionHeader(string title) {
            return new TextBlock {
                Text = title,
                FontFamily = SansFont,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextMuted,
                Margin = new Thickness(0, 8, 0, 3)
            };
        }

        private StackPanel BuildCleanGroup(IList<UIElement> rows) {
            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            for (var i = 0; i < rows.Count; i++) {
                stack.Children.Add(rows[i]);
                if (i < rows.Count - 1) {
                    stack.Children.Add(new Border { Height = 1, Background = palette.Divider });
                }
            }
            return stack;
        }

        private Grid CreateChoiceRow(string label, string[] values, string[] labels, string selected, Action<string> onSelect) {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBlock {
                Text = label,
                FontFamily = SansFont,
                FontSize = 12,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            var pills = new StackPanel { Orientation = Orientation.Horizontal };
            for (var i = 0; i < values.Length; i++) {
                var v = values[i];
                var active = v == selected;
                var btn = CreateFlatButton(labels[i],
                    active ? palette.SubtleSurface : Brushes.Transparent,
                    palette.HoverGhostBg,
                    active ? palette.BtnBorder : Brushes.Transparent,
                    active ? palette.TextPrimary : palette.TextMuted,
                    11, new Thickness(8, 3, 8, 3));
                btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                if (i < values.Length - 1) btn.Margin = new Thickness(0, 0, 3, 0);
                btn.Click += (s, e) => onSelect(v);
                pills.Children.Add(btn);
            }
            Grid.SetColumn(pills, 1);
            g.Children.Add(pills);
            return g;
        }

        private Grid CreateHotkeyRecorderRow() {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            left.Children.Add(new TextBlock {
                Text = L10n.T("lbl_hotkey"),
                FontFamily = SansFont,
                FontSize = 12,
                Foreground = palette.TextPrimary
            });
            left.Children.Add(new TextBlock {
                Text = L10n.T("hotkey_hint"),
                FontFamily = SansFont,
                FontSize = 10,
                Foreground = palette.TextMuted,
                Margin = new Thickness(0, 1.5, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            var disp = GlobalHotkeyWindow.FormatDisplay(currentSettings.ToggleHotkey);
            var text = recordingHotkey
                ? L10n.T("hotkey_press")
                : (String.IsNullOrEmpty(disp) ? L10n.T("hotkey_off") : disp);

            var btn = CreateFlatButton(text,
                recordingHotkey ? palette.AccentSoft : palette.SubtleSurface,
                palette.HoverGhostBg,
                recordingHotkey ? palette.Accent : palette.BtnBorder,
                recordingHotkey ? palette.Accent : (String.IsNullOrEmpty(disp) ? palette.TextMuted : palette.TextPrimary),
                11.5, new Thickness(10, 4, 10, 4));
            btn.FontWeight = FontWeights.SemiBold;
            btn.VerticalAlignment = VerticalAlignment.Center;
            btn.Click += (s, e) => {
                recordingHotkey = !recordingHotkey;
                Rebuild();
                Focus();
            };
            Grid.SetColumn(btn, 1);
            g.Children.Add(btn);
            return g;
        }

        private static string TryFormatHotkeySpec(ModifierKeys mods, Key key) {
            if ((mods & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift)) == 0) return null;
            if (key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt
                || key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin
                || key == Key.None || key == Key.DeadCharProcessed) return null;

            string keyName = null;
            if (key >= Key.A && key <= Key.Z) keyName = key.ToString().ToLowerInvariant();
            else if (key >= Key.D0 && key <= Key.D9) keyName = ((int)(key - Key.D0)).ToString(CultureInfo.InvariantCulture);
            else if (key >= Key.F1 && key <= Key.F12) keyName = "f" + ((int)(key - Key.F1 + 1)).ToString(CultureInfo.InvariantCulture);
            else if (key == Key.Space) keyName = "space";
            else if (key == Key.Oem3) keyName = "oem3";
            if (keyName == null) return null;

            var parts = new List<string>();
            if ((mods & ModifierKeys.Control) != 0) parts.Add("ctrl");
            if ((mods & ModifierKeys.Alt) != 0) parts.Add("alt");
            if ((mods & ModifierKeys.Shift) != 0) parts.Add("shift");
            parts.Add(keyName);
            return String.Join("+", parts.ToArray());
        }

        private Grid CreateSwitchRow(string label, bool isOn, Action<bool> onToggle) {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBlock {
                Text = label,
                FontFamily = SansFont,
                FontSize = 12,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, 0);
            g.Children.Add(tb);

            var sw = CreateToggleSwitch(isOn, () => onToggle(!isOn));
            Grid.SetColumn(sw, 1);
            g.Children.Add(sw);
            return g;
        }

        private Button CreateToggleSwitch(bool isOn, Action onToggle) {
            var track = new Border {
                Width = 36,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Background = isOn ? palette.Green : palette.SwitchOffBg,
                Padding = new Thickness(2)
            };
            var knob = new Border {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.White,
                HorizontalAlignment = isOn ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };
            track.Child = knob;

            var btn = new Button {
                Content = track,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            var tpl = new ControlTemplate(typeof(Button));
            tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
            btn.Template = tpl;
            btn.Click += (s, e) => onToggle();
            return btn;
        }

        private void OpenCardMenu(Button anchor, AccountViewItem item) {
            var cm = new ContextMenu();
            pinned = true;
            cm.Closed += (s, e) => { pinned = false; };

            AddMenuItem(cm, L10n.T("menu_refresh"), () => { if (RefreshOneRequested != null) RefreshOneRequested(item.Account); });
            AddMenuItem(cm, L10n.T("menu_rename"), () => ShowRenameDialog(item.Account, item.Alias));
            AddMenuItem(cm, L10n.T("menu_relogin"), () => {
                if (ReloginAccountRequested != null) ReloginAccountRequested(item.Account);
            });
            if (!item.Active && item.Saved) {
                cm.Items.Add(new Separator());
                AddMenuItem(cm, L10n.T("menu_delete"), () => {
                    if (DeleteAccountRequested != null) DeleteAccountRequested(item.Account);
                });
            }

            cm.PlacementTarget = anchor;
            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            cm.IsOpen = true;
        }

        private static void AddMenuItem(ContextMenu cm, string text, Action onClick) {
            var mi = new MenuItem { Header = text, FontFamily = SansFont, FontSize = 12 };
            mi.Click += (s, e) => onClick();
            cm.Items.Add(mi);
        }

        private Button CreateGhostToolbarButton(string pathData, string tooltip, bool enabled, bool active, Action onClick, bool strokeOnly = false) {
            var bg = active ? palette.ActiveGhostBg : Brushes.Transparent;
            var iconBrush = active ? palette.TextPrimary : palette.TextSecondary;

            var iconPath = new System.Windows.Shapes.Path {
                Data = Geometry.Parse(pathData),
                Width = 13.5,
                Height = 13.5,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (strokeOnly) {
                iconPath.Stroke = iconBrush;
                iconPath.StrokeThickness = 1.9;
                iconPath.StrokeStartLineCap = PenLineCap.Round;
                iconPath.StrokeEndLineCap = PenLineCap.Round;
            } else {
                iconPath.Fill = iconBrush;
            }

            var btn = new Button {
                Content = iconPath,
                Background = bg,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 26,
                Height = 26,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                IsEnabled = enabled,
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            template.VisualTree = bd;
            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, palette.HoverGhostBg, "bd"));
            template.Triggers.Add(hoverTrigger);
            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4));
            template.Triggers.Add(disabledTrigger);
            btn.Template = template;

            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Button CreateGhostMiniVectorButton(string pathData, string tooltip, bool enabled, double iconOpacity, Action onClick) {
            var iconPath = new System.Windows.Shapes.Path {
                Data = Geometry.Parse(pathData),
                Fill = palette.TextMuted,
                Opacity = iconOpacity,
                Width = 12.5,
                Height = 12.5,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var btn = new Button {
                Content = iconPath,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 24,
                Height = 24,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                IsEnabled = enabled,
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            template.VisualTree = bd;
            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, palette.HoverGhostBg, "bd"));
            template.Triggers.Add(hoverTrigger);
            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            template.Triggers.Add(disabledTrigger);
            btn.Template = template;

            if (onClick != null) btn.Click += (s, e) => onClick();
            return btn;
        }

        private Button CreateTextLinkButton(string text, Brush normalFg, Brush hoverFg, double fontSize, Action onClick) {
            var btn = new Button {
                Content = text,
                FontFamily = SansFont,
                FontSize = fontSize,
                Foreground = normalFg,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(2, 1, 2, 1),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };
            var tpl = new ControlTemplate(typeof(Button));
            tpl.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Control.ForegroundProperty, hoverFg));
            tpl.Triggers.Add(hover);
            btn.Template = tpl;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private TextBox CreateStyledTextBox(string initialText, string placeholderTag) {
            return new TextBox {
                Text = initialText,
                FontFamily = SansFont,
                FontSize = 12,
                Padding = new Thickness(9, 6, 9, 6),
                Background = palette.SubtleSurface,
                Foreground = palette.TextPrimary,
                CaretBrush = palette.TextPrimary,
                BorderBrush = palette.BtnBorder,
                BorderThickness = new Thickness(1),
                ToolTip = placeholderTag
            };
        }

        private Button CreateFlatButton(string text, Brush normalBg, Brush hoverBg, Brush borderBrush, Brush foreground, double fontSize, Thickness padding) {
            var btn = new Button {
                Content = text,
                FontFamily = SansFont,
                FontSize = fontSize,
                Foreground = foreground,
                Background = normalBg,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(borderBrush == Brushes.Transparent ? 0 : 1),
                Padding = padding,
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            template.VisualTree = bd;

            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
            if (normalBg == palette.RedSoft && hoverBg == palette.Red) {
                hoverTrigger.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            }
            template.Triggers.Add(hoverTrigger);

            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            template.Triggers.Add(disabledTrigger);

            btn.Template = template;
            return btn;
        }

        private static string DisplayTitle(AccountViewItem item) {
            return !String.IsNullOrWhiteSpace(item.Alias) ? item.Alias : item.Account.Email;
        }

        private static double MinRemaining(AccountQuota q) {
            if (q == null || q.Windows.Count == 0) return -1;
            return q.Windows.Min(w => w.RemainingPercent);
        }

        private static string FormatSummaryNumbers(AccountQuota q) {
            var parts = new List<string>();
            if (q.PrimaryWindow != null) parts.Add("5h " + q.PrimaryWindow.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%");
            if (q.SecondaryWindow != null) parts.Add(L10n.T("win_7d") + " " + q.SecondaryWindow.RemainingPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%");
            return String.Join(" · ", parts.ToArray());
        }
    }
}
