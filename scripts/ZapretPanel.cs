using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Path = System.IO.Path;

namespace ZapretPanel
{
    public class App : Application
    {
        private Window _win;
        private Forms.NotifyIcon _tray;
        private string _rootDir;

        // Design tokens (Obsidian & Electric Blue 60-30-10)
        private static readonly Color C_BG = Color.FromRgb(0x0D, 0x0F, 0x14);
        private static readonly Color C_CARD = Color.FromArgb(0xCC, 0x16, 0x19, 0x22);
        private static readonly Color C_ELEV = Color.FromRgb(0x1F, 0x24, 0x30);
        private static readonly Color C_BORDER = Color.FromArgb(0x99, 0x2D, 0x34, 0x44);
        private static readonly Color C_TEXT = Color.FromRgb(0xF3, 0xF4, 0xF6);
        private static readonly Color C_MUTED = Color.FromRgb(0x9C, 0xA3, 0xAF);
        private static readonly Color C_ACCENT = Color.FromRgb(0x3B, 0x82, 0xF6);
        private static readonly Color C_ACCENT_HOVER = Color.FromRgb(0x25, 0x63, 0xEB);
        private static readonly Color C_ACCENT_TXT = Color.FromRgb(0xF3, 0xF4, 0xF6);

        private static readonly Color C_GREEN = Color.FromRgb(0x22, 0xC5, 0x5E);
        private static readonly Color C_GREEN_BG = Color.FromRgb(0x13, 0x26, 0x1B);
        private static readonly Color C_RED = Color.FromRgb(0xEF, 0x44, 0x44);
        private static readonly Color C_RED_BG = Color.FromRgb(0x2A, 0x14, 0x16);
        private static readonly Color C_AMBER = Color.FromRgb(0xF5, 0x9E, 0x0B);
        private static readonly Color C_AMBER_BG = Color.FromRgb(0x29, 0x20, 0x12);

        private Border _zapretPill, _warpPill, _v6Pill, _tgPill, _glowRect, _autoOverlay, _autoMiniBar, _aiOverlay;
        private Ellipse _zapretDot, _warpDot, _v6Dot, _tgDot;
        private TextBlock _zapretStatusTxt, _warpStatusTxt, _v6StatusTxt, _tgStatusTxt, _dnsStatusTxt, _footerTxt, _autoTitleTxt, _autoLogTxt, _autoMiniTxt;
        private Button _btnZapretToggle, _btnWarpToggle, _btnV6Disable, _btnTgToggle, _btnTgAdd, _btnApplyStrat, _btnAutoPick, _btnDnsApply, _btnDnsAuto, _btnLists, _btnFolder, _btnRefresh, _btnSnow, _btnAi, _btnAutoMin, _btnAutoShow, _btnAiSend;
        private StackPanel _mainContent, _aiChatStack;
        private ScrollViewer _aiScroll;
        private TextBox _aiInput;
        private bool _aiBusy = false;
        private readonly List<Dictionary<string, string>> _aiHistory = new List<Dictionary<string, string>>();
        private ComboBox _cbStrategy, _cbDns;
        private FontFamily _uiFont, _monoFont;
        private TranslateTransform _winSlide;
        private Canvas _snowCanvas;
        private DispatcherTimer _snowTimer;
        private bool _snowEnabled = true;
        private bool _isBusy = false;
        private bool _isAutoPicking = false;
        private bool _autoMinimized = false;

        private class Flake
        {
            public Ellipse Dot;
            public double X, Y, SpeedY, DriftAmp, Phase, Size;
        }
        private readonly List<Flake> _flakes = new List<Flake>();
        private readonly Random _rng = new Random();

        [STAThread]
        public static void Main()
        {
            var app = new App();
            app.Run();
        }

        public App()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            if (!File.Exists(Path.Combine(_rootDir, "scripts", "install.ps1")) && !File.Exists(Path.Combine(_rootDir, "install.ps1")) && Directory.Exists(@"C:\zaprett"))
                _rootDir = @"C:\zaprett";
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        private static FontFamily PickFont(params string[] names)
        {
            var installed = Fonts.SystemFontFamilies.Select(f => f.Source).ToList();
            foreach (var n in names)
                if (installed.Any(x => x.Equals(n, StringComparison.OrdinalIgnoreCase)))
                    return new FontFamily(n);
            return new FontFamily(names[names.Length - 1]);
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _uiFont = PickFont("Segoe UI Variable Text", "Segoe UI Variable Display", "Bahnschrift", "Segoe UI");
            _monoFont = PickFont("Cascadia Mono", "Cascadia Code", "JetBrains Mono", "Consolas");
            BuildWindow();
            BuildTray();
            PlayShowAnimation();
            RefreshStatusAsync();
        }

        private SolidColorBrush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        private Drawing.Icon LoadAppIcon()
        {
            try
            {
                string ico = Path.Combine(_rootDir, "scripts", "ZapretPanel.ico");
                if (!File.Exists(ico)) ico = Path.Combine(_rootDir, "ZapretPanel.ico");
                if (File.Exists(ico)) return new Drawing.Icon(ico);
                return Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            }
            catch { return Drawing.SystemIcons.Shield; }
        }

        private ImageSource LoadAppImageSource()
        {
            try
            {
                string ico = Path.Combine(_rootDir, "scripts", "ZapretPanel.ico");
                if (!File.Exists(ico)) ico = Path.Combine(_rootDir, "ZapretPanel.ico");
                if (File.Exists(ico))
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.UriSource = new Uri(ico, UriKind.Absolute);
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
            catch { }
            return null;
        }

        private void BuildTray()
        {
            _tray = new Forms.NotifyIcon
            {
                Icon = LoadAppIcon(),
                Text = "Zapret Control Panel",
                Visible = true
            };
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open Control", null, (s, e) => ShowWindow());
            menu.Items.Add("Restart Zapret", null, async (s, e) => await RunQuickCmd("sc stop zapret & timeout /t 1 /nobreak >nul & sc start zapret"));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => ExitApp());
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (s, e) => ShowWindow();
        }

        private void PlayShowAnimation()
        {
            if (_win == null) return;
            _win.Opacity = 0;
            if (_winSlide != null) _winSlide.Y = 12;
            _win.Show();
            _win.WindowState = WindowState.Normal;
            _win.Activate();

            if (_snowTimer != null && _snowEnabled) _snowTimer.Start();
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease };
            _win.BeginAnimation(UIElement.OpacityProperty, fade);
            if (_winSlide != null)
            {
                var slide = new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease };
                _winSlide.BeginAnimation(TranslateTransform.YProperty, slide);
            }
        }

        private void ShowWindow()
        {
            if (_win == null) return;
            PlayShowAnimation();
            RefreshStatusAsync();
        }

        private void ExitApp()
        {
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            Shutdown();
        }

        private void BuildWindow()
        {
            _win = new Window
            {
                Title = "Zapret Control",
                Width = 540,
                SizeToContent = SizeToContent.Height,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Foreground = B(C_TEXT),
                FontFamily = _uiFont,
                FontSize = 14,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                Icon = LoadAppImageSource()
            };
            TextOptions.SetTextFormattingMode(_win, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(_win, TextRenderingMode.ClearType);
            TextOptions.SetTextHintingMode(_win, TextHintingMode.Animated);
            RenderOptions.SetBitmapScalingMode(_win, BitmapScalingMode.HighQuality);

            // Global dark styled ToolTip for Russian function explanations
            var ttStyle = new Style(typeof(ToolTip));
            ttStyle.Setters.Add(new Setter(Control.BackgroundProperty, B(Color.FromRgb(0x16, 0x19, 0x22))));
            ttStyle.Setters.Add(new Setter(Control.ForegroundProperty, B(C_TEXT)));
            ttStyle.Setters.Add(new Setter(Control.BorderBrushProperty, B(C_ACCENT)));
            ttStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            ttStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
            ttStyle.Setters.Add(new Setter(Control.FontFamilyProperty, _uiFont));
            ttStyle.Setters.Add(new Setter(Control.FontSizeProperty, 12.0));
            ttStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            _win.Resources[typeof(ToolTip)] = ttStyle;
            ToolTipService.SetInitialShowDelay(_win, 50);
            ToolTipService.SetShowDuration(_win, 15000);
            _win.Closing += (s, e) => { e.Cancel = true; HideToTray(); };

            _win.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
                {
                    try { _win.DragMove(); } catch { }
                }
            };
            _winSlide = new TranslateTransform(0, 0);
            var outer = new Border
            {
                Background = B(C_BG),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                ClipToBounds = true,
                RenderTransform = _winSlide
            };

            var shellGrid = new Grid();

            // Subtle bottom blue glow layer
            var glowGrad = new RadialGradientBrush
            {
                Center = new Point(0.5, 1.0),
                GradientOrigin = new Point(0.5, 1.0),
                RadiusX = 0.75,
                RadiusY = 0.35
            };
            glowGrad.GradientStops.Add(new GradientStop(Color.FromArgb(48, 59, 130, 246), 0.0));
            glowGrad.GradientStops.Add(new GradientStop(Color.FromArgb(16, 59, 130, 246), 0.55));
            glowGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 13, 15, 20), 1.0));
            glowGrad.Freeze();

            _glowRect = new Border
            {
                Background = glowGrad,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Bottom,
                Height = 140
            };
            var pulse = new DoubleAnimation(0.55, 1.0, TimeSpan.FromSeconds(3.2))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            _glowRect.BeginAnimation(UIElement.OpacityProperty, pulse);
            shellGrid.Children.Add(_glowRect);

            var bottomLine = new Border
            {
                Height = 1.5,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false,
                Background = new LinearGradientBrush(
                    Color.FromArgb(0, 59, 130, 246),
                    Color.FromArgb(0, 59, 130, 246),
                    new Point(0, 0.5),
                    new Point(1, 0.5))
            };
            ((LinearGradientBrush)bottomLine.Background).GradientStops.Add(new GradientStop(Color.FromArgb(145, 59, 130, 246), 0.5));
            bottomLine.Background.Freeze();
            shellGrid.Children.Add(bottomLine);

            _snowCanvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            shellGrid.Children.Add(_snowCanvas);
            InitSnow();

            _mainContent = new StackPanel { Margin = new Thickness(24) };
            var root = _mainContent;

            // Custom draggable header
            var header = new Grid { Margin = new Thickness(0, 0, 0, 20), Background = Brushes.Transparent };
            header.MouseLeftButtonDown += (s, e) => { if (e.ChangedButton == MouseButton.Left) _win.DragMove(); };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "ZAPRET CONTROL",
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = B(C_TEXT)
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = _rootDir,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _monoFont,
                Foreground = B(C_MUTED),
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titleStack, 0);
            header.Children.Add(titleStack);

            var winBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnAi = MakeIconBtn("AI", "AI Assistant (Claude)");
            _btnAi.FontSize = 11;
            _btnAi.Foreground = B(C_ACCENT);
            _btnAi.Click += (s, e) => ToggleAiOverlay(true);
            _btnSnow = MakeIconBtn("❄", "Toggle Snow");
            _btnSnow.Margin = new Thickness(8, 0, 0, 0);
            _btnSnow.Click += (s, e) => ToggleSnow();
            var btnMin = MakeIconBtn("—", "Minimize to Tray");
            btnMin.Margin = new Thickness(8, 0, 0, 0);
            btnMin.Click += (s, e) => HideToTray();
            var btnClose = MakeIconBtn("✕", "Close to Tray");
            btnClose.Margin = new Thickness(8, 0, 0, 0);
            btnClose.Click += (s, e) => HideToTray();
            winBtns.Children.Add(_btnAi);
            winBtns.Children.Add(_btnSnow);
            winBtns.Children.Add(btnMin);
            winBtns.Children.Add(btnClose);
            Grid.SetColumn(winBtns, 1);
            header.Children.Add(winBtns);
            root.Children.Add(header);

            // Card 1: Services
            var cardSvc = MakeCard();
            var svcStack = new StackPanel();
            svcStack.Children.Add(MakeSectionTitle("SERVICES & NETWORK", "Управление службами обхода блокировок, выборочным WARP и IPv6."));

            svcStack.Children.Add(MakeServiceRow("Zapret DPI Bypass", out _zapretPill, out _zapretDot, out _zapretStatusTxt, out _btnZapretToggle, async (s, e) => await ToggleZapret(), "Start",
                "Основная служба обхода блокировок (YouTube, сайты, программы). Кнопка справа запускает или останавливает службу."));
            svcStack.Children.Add(MakeDivider());
            svcStack.Children.Add(MakeServiceRow("Cloudflare WARP (Discord & Spotify)", out _warpPill, out _warpDot, out _warpStatusTxt, out _btnWarpToggle, async (s, e) => await ToggleWarp(), "Connect",
                "Включайте, если с обычным Zapret не работает голос/стрим в Discord, Telegram или Spotify. Игры идут напрямую. (Требует включённый Zapret)"));
            svcStack.Children.Add(MakeDivider());
            svcStack.Children.Add(MakeServiceRow("System IPv6", out _v6Pill, out _v6Dot, out _v6StatusTxt, out _btnV6Disable, async (s, e) => await DisableIpv6(), "Disable",
                "Отключает нестабильный IPv6 на всех адаптерах Windows, чтобы сайты и Discord не зависали при подключении."));
            svcStack.Children.Add(MakeDivider());
            var tgRow = MakeServiceRow("Telegram WS Proxy", out _tgPill, out _tgDot, out _tgStatusTxt, out _btnTgToggle, async (s, e) => await ToggleTgProxy(), "Start",
                "Локальный WebSocket-прокси (bin\\TgWsProxy.exe) для Telegram Desktop. Кнопка '+ TG' сразу добавляет прокси в Telegram.");
            tgRow.Children.Remove(_btnTgToggle);
            _btnTgToggle.Width = double.NaN;
            _btnTgToggle.Padding = new Thickness(4, 0, 4, 0);
            _btnTgToggle.FontSize = 12;
            _btnTgAdd = MakeButton("+ TG", true, 0);
            _btnTgAdd.Padding = new Thickness(4, 0, 4, 0);
            _btnTgAdd.FontSize = 12;
            _btnTgAdd.ToolTip = "Добавить прокси в Telegram Desktop (откроет tg://proxy?...)";
            _btnTgAdd.Click += async (s, e) => await AddTgProxyToTelegram();

            var tgBtns = new Grid { Width = 112, VerticalAlignment = VerticalAlignment.Center };
            tgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            tgBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(_btnTgToggle, 0);
            Grid.SetColumn(_btnTgAdd, 2);
            tgBtns.Children.Add(_btnTgToggle);
            tgBtns.Children.Add(_btnTgAdd);
            Grid.SetColumn(tgBtns, 1);
            tgRow.Children.Add(tgBtns);
            svcStack.Children.Add(tgRow);

            cardSvc.Child = svcStack;
            root.Children.Add(cardSvc);

            // Card 2: Strategies
            var cardStrat = MakeCard();
            var stratStack = new StackPanel();
            stratStack.Children.Add(MakeSectionTitle("BYPASS STRATEGY", "Выбор стратегии обхода из strategies\\ (ALT1–ALT4) или автоподбор самой быстрой для вашего провайдера."));

            _cbStrategy = MakeDarkComboBox();
            _cbStrategy.ToolTip = "Выбор файла стратегии обхода из папки strategies\\. Если на вашем провайдере что-то не открывается — выберите ALT1–ALT4.";
            LoadStrategies();
            stratStack.Children.Add(_cbStrategy);

            var stratBtns = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            stratBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stratBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            stratBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _btnApplyStrat = MakeButton("Apply", true, 0);
            _btnApplyStrat.ToolTip = "Применить выбранную стратегию из списка и перезапустить службу zapret.";
            _btnApplyStrat.Click += async (s, e) => await ApplySelectedStrategy();
            Grid.SetColumn(_btnApplyStrat, 0);
            stratBtns.Children.Add(_btnApplyStrat);

            _btnAutoPick = MakeButton("Auto-Pick", false, 0);
            _btnAutoPick.ToolTip = "Автоматически протестирует все 5 стратегий (интерфейс + видео YouTube, Speedtest, Discord) и включит самую быструю.";
            _btnAutoPick.Click += async (s, e) => await RunAutoPickInApp();
            Grid.SetColumn(_btnAutoPick, 2);
            stratBtns.Children.Add(_btnAutoPick);

            stratStack.Children.Add(stratBtns);
            cardStrat.Child = stratStack;
            root.Children.Add(cardStrat);

            // Card 3: AI DNS
            var cardDns = MakeCard();
            var dnsStack = new StackPanel();
            dnsStack.Children.Add(MakeSectionTitle("AI DNS RELAY", "Специальный DNS для работы нейросетей и сервисов с геоблоком (ChatGPT, Gemini и др.) без VPN."));

            _dnsStatusTxt = new TextBlock
            {
                Text = "DNS: checking...",
                FontSize = 12,
                FontFamily = _monoFont,
                Foreground = B(C_MUTED),
                Margin = new Thickness(0, 0, 0, 8)
            };
            dnsStack.Children.Add(_dnsStatusTxt);

            var dnsGrid = new Grid();
            dnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            dnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _cbDns = MakeDarkComboBox();
            _cbDns.ToolTip = "Выбор DNS-сервера: Comss.one и Malw.link помогают открывать нейросети и сервисы с геоблоком (ChatGPT, Gemini и др.) без VPN.";
            _cbDns.Items.Add("Comss.one AI DNS (45.8.146.108)");
            _cbDns.Items.Add("Malw.link AI DNS (164.5.224.81)");
            _cbDns.Items.Add("Google DNS (8.8.8.8 / 8.8.4.4)");
            _cbDns.Items.Add("Automatic (DHCP)");
            _cbDns.SelectedIndex = 0;
            Grid.SetColumn(_cbDns, 0);
            dnsGrid.Children.Add(_cbDns);

            _btnDnsApply = MakeButton("Apply", true, 96);
            _btnDnsApply.ToolTip = "Применить выбранный DNS на основном сетевом адаптере и очистить кэш DNS.";
            _btnDnsApply.Click += async (s, e) => await ApplySelectedDns();
            Grid.SetColumn(_btnDnsApply, 2);
            dnsGrid.Children.Add(_btnDnsApply);

            _btnDnsAuto = MakeButton("Auto-Pick", false, 104);
            _btnDnsAuto.ToolTip = "Проверит скорость отклика AI DNS серверов (Comss, Malw, Google) и сам включит самый быстрый рабочий вариант.";
            _btnDnsAuto.Click += async (s, e) => await AutoPickDns();
            Grid.SetColumn(_btnDnsAuto, 4);
            dnsGrid.Children.Add(_btnDnsAuto);

            dnsStack.Children.Add(dnsGrid);
            cardDns.Child = dnsStack;
            root.Children.Add(cardDns);

            // Footer: Quick actions + Status
            var footerGrid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _footerTxt = new TextBlock
            {
                Text = "Ready",
                FontSize = 12,
                FontFamily = _monoFont,
                Foreground = B(C_MUTED),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_footerTxt, 0);
            footerGrid.Children.Add(_footerTxt);

            var quickRow = new StackPanel { Orientation = Orientation.Horizontal };
            _btnLists = MakeButton("Lists", false, 0);
            _btnLists.Height = 32; _btnLists.FontSize = 12;
            _btnLists.ToolTip = "Открыть пользовательский список доменов (lists\\list-general-user.txt) для добавления своих сайтов в обход.";
            _btnLists.Click += (s, e) => OpenTarget(Path.Combine(_rootDir, "lists", "list-general-user.txt"));
            _btnFolder = MakeButton("Folder", false, 0);
            _btnFolder.Height = 32; _btnFolder.FontSize = 12; _btnFolder.Margin = new Thickness(8, 0, 0, 0);
            _btnFolder.ToolTip = "Открыть папку со всеми файлами zapret в Проводнике.";
            _btnFolder.Click += (s, e) => OpenTarget(_rootDir);
            _btnRefresh = MakeButton("Refresh", false, 0);
            _btnRefresh.Height = 32; _btnRefresh.FontSize = 12; _btnRefresh.Margin = new Thickness(8, 0, 0, 0);
            _btnRefresh.ToolTip = "Обновить текущие статусы служб, IPv6 и DNS.";
            _btnRefresh.Click += (s, e) => RefreshStatusAsync();

            quickRow.Children.Add(_btnLists);
            quickRow.Children.Add(_btnFolder);
            quickRow.Children.Add(_btnRefresh);
            Grid.SetColumn(quickRow, 1);
            footerGrid.Children.Add(quickRow);
            root.Children.Add(footerGrid);

            // Compact minimized auto-pick bar (hidden by default)
            _autoMiniBar = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = B(Color.FromRgb(0x16, 0x1B, 0x28)),
                BorderBrush = B(C_ACCENT),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 12, 0, 0)
            };
            var miniGrid = new Grid();
            miniGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            miniGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _autoMiniTxt = new TextBlock
            {
                Text = "Auto-Pick running...",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _monoFont,
                Foreground = B(C_TEXT),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_autoMiniTxt, 0);
            miniGrid.Children.Add(_autoMiniTxt);
            _btnAutoShow = MakeButton("Show", true, 76);
            _btnAutoShow.Height = 28; _btnAutoShow.FontSize = 12;
            _btnAutoShow.Click += (s, e) => SetAutoOverlayMinimized(false);
            Grid.SetColumn(_btnAutoShow, 1);
            miniGrid.Children.Add(_btnAutoShow);
            _autoMiniBar.Child = miniGrid;
            root.Children.Add(_autoMiniBar);

            shellGrid.Children.Add(root);

            // Full-window blurred Auto-Pick overlay
            _autoOverlay = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = B(Color.FromArgb(0xCC, 0x09, 0x0B, 0x10)),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(28)
            };
            var ovGrid = new Grid();
            ovGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ovGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            ovGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var ovTop = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            ovTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ovTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _btnAutoMin = MakeButton("Minimize", false, 96);
            _btnAutoMin.Height = 32; _btnAutoMin.FontSize = 12;
            _btnAutoMin.ToolTip = "Свернуть проверку и продолжить пользоваться программой";
            _btnAutoMin.Click += (s, e) => SetAutoOverlayMinimized(true);
            Grid.SetColumn(_btnAutoMin, 1);
            ovTop.Children.Add(_btnAutoMin);
            Grid.SetRow(ovTop, 0);
            ovGrid.Children.Add(ovTop);

            var centerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _autoTitleTxt = new TextBlock
            {
                Text = "ПОДБОР СТРАТЕГИЙ",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = B(C_TEXT),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            };
            centerStack.Children.Add(_autoTitleTxt);
            centerStack.Children.Add(new TextBlock
            {
                Text = "Testing YouTube UI, Video, Speedtest & Discord...",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = B(C_MUTED),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            });

            var logCard = new Border
            {
                Background = B(Color.FromRgb(0x13, 0x16, 0x1E)),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                MaxHeight = 290
            };
            var logSv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _autoLogTxt = new TextBlock
            {
                Text = "Starting...",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _monoFont,
                Foreground = B(C_TEXT),
                TextWrapping = TextWrapping.Wrap
            };
            logSv.Content = _autoLogTxt;
            logCard.Child = logSv;
            centerStack.Children.Add(logCard);

            Grid.SetRow(centerStack, 1);
            ovGrid.Children.Add(centerStack);

            _autoOverlay.Child = ovGrid;
            shellGrid.Children.Add(_autoOverlay);

            // Full-window blurred AI Assistant overlay
            _aiOverlay = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = B(Color.FromArgb(0xD8, 0x09, 0x0B, 0x10)),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(20)
            };
            TextOptions.SetTextFormattingMode(_aiOverlay, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(_aiOverlay, TextRenderingMode.ClearType);
            RenderOptions.SetBitmapScalingMode(_aiOverlay, BitmapScalingMode.HighQuality);
            var aiGrid = new Grid();
            aiGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            aiGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            aiGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            aiGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var aiHead = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            aiHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            aiHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var aiLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var claudeCanvas = new Canvas { Width = 20, Height = 20 };
            var claudeColor = B(Color.FromRgb(0xD9, 0x77, 0x57));
            for (int r = 0; r < 6; r++)
            {
                double ang = r * Math.PI / 6.0;
                double dx = Math.Cos(ang) * 7.2;
                double dy = Math.Sin(ang) * 7.2;
                claudeCanvas.Children.Add(new Line
                {
                    X1 = 10 - dx, Y1 = 10 - dy,
                    X2 = 10 + dx, Y2 = 10 + dy,
                    Stroke = claudeColor,
                    StrokeThickness = 2.1,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
            var claudeBadge = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(8),
                Background = B(Color.FromRgb(0x23, 0x1A, 0x17)),
                BorderBrush = B(Color.FromRgb(0x5A, 0x34, 0x28)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new Viewbox { Width = 20, Height = 20, Child = claudeCanvas }
            };
            var aiTitleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            aiTitleStack.Children.Add(new TextBlock { Text = "AI ASSISTANT", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = B(C_TEXT) });
            aiTitleStack.Children.Add(new TextBlock { Text = "Claude AI • System Diagnostics", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = B(C_ACCENT), Margin = new Thickness(0, 1, 0, 0) });
            aiLeft.Children.Add(claudeBadge);
            aiLeft.Children.Add(aiTitleStack);
            Grid.SetColumn(aiLeft, 0);
            aiHead.Children.Add(aiLeft);

            var aiHeadBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnAiClear = MakeButton("Clear", false, 54);
            btnAiClear.Height = 28; btnAiClear.FontSize = 11; btnAiClear.Padding = new Thickness(6, 0, 6, 0);
            btnAiClear.Click += (s, e) => { _aiHistory.Clear(); _aiChatStack.Children.Clear(); AddAiBubble("Чат очищен. Спроси что угодно по Zapret, WARP, DNS, YouTube, Discord или играм!", false); };
            var btnAiClose = MakeButton("Close", false, 58);
            btnAiClose.Height = 28; btnAiClose.FontSize = 11; btnAiClose.Padding = new Thickness(6, 0, 6, 0); btnAiClose.Margin = new Thickness(6, 0, 0, 0);
            btnAiClose.Click += (s, e) => ToggleAiOverlay(false);
            aiHeadBtns.Children.Add(btnAiClear);
            aiHeadBtns.Children.Add(btnAiClose);
            Grid.SetColumn(aiHeadBtns, 1);
            aiHead.Children.Add(aiHeadBtns);
            Grid.SetRow(aiHead, 0);
            aiGrid.Children.Add(aiHead);

            var chips = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            Action<string, string> addChip = (label, prompt) =>
            {
                var ch = MakeButton(label, false, 0);
                ch.Height = 28; ch.FontSize = 11; ch.Padding = new Thickness(10, 0, 10, 0); ch.Margin = new Thickness(0, 0, 6, 4);
                ch.Click += async (s, e) => await SendAiMessage(prompt);
                chips.Children.Add(ch);
            };
            addChip("Диагностика", "Оцени мои текущие статусы Zapret, стратегии, WARP, IPv6, TG Proxy и DNS и подскажи, всё ли настроено оптимально.");
            addChip("YouTube", "Что делать, если YouTube или видео на нём грузит медленно?");
            addChip("Discord", "Что делать, если в Discord не работает голос, стрим или медленно грузят стикеры?");
            addChip("Игры / Ping", "Как снизить пинг или исправить проблемы с загрузкой в играх/лаунчерах?");
            Grid.SetRow(chips, 1);
            aiGrid.Children.Add(chips);

            var chatCard = new Border
            {
                Background = B(Color.FromRgb(0x11, 0x14, 0x1C)),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 10),
                Height = 400,
                MaxHeight = 400
            };
            _aiScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _aiChatStack = new StackPanel();
            _aiScroll.Content = _aiChatStack;
            chatCard.Child = _aiScroll;
            Grid.SetRow(chatCard, 2);
            aiGrid.Children.Add(chatCard);
            AddAiBubble("Привет! Я встроенный AI-помощник (Claude). Вижу состояние системы, сети и Zapret — задай вопрос или нажми кнопку выше.", false);

            var aiInRow = new Grid();
            aiInRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            aiInRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            aiInRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var inputBd = new Border
            {
                Background = B(C_ELEV),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6)
            };
            _aiInput = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = B(C_TEXT),
                CaretBrush = B(C_ACCENT),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _uiFont,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _aiInput.KeyDown += async (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; await SendAiFromBox(); } };
            inputBd.Child = _aiInput;
            Grid.SetColumn(inputBd, 0);
            aiInRow.Children.Add(inputBd);

            _btnAiSend = MakeButton("Send", true, 76);
            _btnAiSend.Height = 36;
            _btnAiSend.Click += async (s, e) => await SendAiFromBox();
            Grid.SetColumn(_btnAiSend, 2);
            aiInRow.Children.Add(_btnAiSend);
            Grid.SetRow(aiInRow, 3);
            aiGrid.Children.Add(aiInRow);

            _aiOverlay.Child = aiGrid;
            shellGrid.Children.Add(_aiOverlay);

            outer.Child = shellGrid;
            _win.Content = outer;
        }

        private Button MakeIconBtn(string glyph, string tip)
        {
            var b = MakeButton(glyph, false, 32);
            b.Height = 32;
            b.Padding = new Thickness(0);
            b.ToolTip = tip;
            return b;
        }

        private Border MakeCard()
        {
            return new Border
            {
                Background = B(C_CARD),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 16)
            };
        }

        private Border MakeHelpBadge(string tip)
        {
            var tb = new TextBlock
            {
                Text = "?",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = B(C_MUTED),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var bd = new Border
            {
                Width = 17,
                Height = 17,
                CornerRadius = new CornerRadius(9),
                Background = B(C_ELEV),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Help,
                Child = tb
            };

            var popText = new TextBlock
            {
                Text = tip,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _uiFont,
                Foreground = B(C_TEXT),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300
            };
            var popSlide = new TranslateTransform(0, 6);
            var popBd = new Border
            {
                Background = B(Color.FromRgb(0x16, 0x19, 0x22)),
                BorderBrush = B(C_ACCENT),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Opacity = 0,
                RenderTransform = popSlide,
                Child = popText
            };
            var pop = new Popup
            {
                PlacementTarget = bd,
                Placement = PlacementMode.Top,
                VerticalOffset = -6,
                AllowsTransparency = true,
                StaysOpen = true,
                IsHitTestVisible = false,
                Child = popBd
            };

            bd.MouseEnter += (s, e) =>
            {
                bd.BorderBrush = B(C_ACCENT);
                tb.Foreground = B(C_TEXT);
                popBd.Opacity = 0;
                popSlide.Y = 6;
                pop.IsOpen = true;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                popBd.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
                popSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
            };
            bd.MouseLeave += (s, e) =>
            {
                bd.BorderBrush = B(C_BORDER);
                tb.Foreground = B(C_MUTED);
                pop.IsOpen = false;
            };
            return bd;
        }

        private StackPanel MakeSectionTitle(string text, string tip = null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            sp.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = B(C_MUTED),
                VerticalAlignment = VerticalAlignment.Center
            });
            if (!string.IsNullOrEmpty(tip)) sp.Children.Add(MakeHelpBadge(tip));
            return sp;
        }

        private Border MakeDivider()
        {
            return new Border { Height = 1, Background = B(C_BORDER), Margin = new Thickness(0, 12, 0, 12) };
        }

        private Grid MakeServiceRow(string label, out Border pill, out Ellipse dot, out TextBlock statusTxt, out Button btn, RoutedEventHandler onClick, string defaultBtn = "Start", string tip = null)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = B(C_TEXT), VerticalAlignment = VerticalAlignment.Center });
            if (!string.IsNullOrEmpty(tip)) titleRow.Children.Add(MakeHelpBadge(tip));
            left.Children.Add(titleRow);

            var pillRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            dot = new Ellipse { Width = 8, Height = 8, Fill = B(C_MUTED), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            statusTxt = new TextBlock { Text = "checking...", FontSize = 12, FontWeight = FontWeights.SemiBold, FontFamily = _monoFont, Foreground = B(C_MUTED), VerticalAlignment = VerticalAlignment.Center };
            pillRow.Children.Add(dot);
            pillRow.Children.Add(statusTxt);

            pill = new Border
            {
                Background = B(C_ELEV),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 6, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = pillRow
            };
            left.Children.Add(pill);

            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            btn = MakeButton(defaultBtn, false, 112);
            btn.Click += onClick;
            Grid.SetColumn(btn, 1);
            g.Children.Add(btn);
            return g;
        }

        private Button MakeButton(string text, bool primary, double width)
        {
            var normalBg = primary ? C_ACCENT : C_ELEV;
            var hoverBg = primary ? C_ACCENT_HOVER : Color.FromRgb(0x2B, 0x32, 0x42);

            var btn = new Button
            {
                Content = text,
                Height = 36,
                Padding = new Thickness(12, 0, 12, 0),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = B(primary ? C_ACCENT_TXT : C_TEXT),
                Background = new SolidColorBrush(normalBg),
                BorderBrush = B(primary ? C_ACCENT : C_BORDER),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            if (width > 0) btn.Width = width;

            var sc = new ScaleTransform(1.0, 1.0);
            btn.RenderTransform = sc;
            btn.MouseEnter += (s, e) =>
            {
                var bgBrush = btn.Background as SolidColorBrush;
                if (bgBrush != null && !bgBrush.IsFrozen)
                    bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(hoverBg, TimeSpan.FromMilliseconds(150)));
            };
            btn.MouseLeave += (s, e) =>
            {
                var bgBrush = btn.Background as SolidColorBrush;
                if (bgBrush != null && !bgBrush.IsFrozen)
                    bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(normalBg, TimeSpan.FromMilliseconds(180)));
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            };
            btn.PreviewMouseLeftButtonDown += (s, e) =>
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(80)) { EasingFunction = ease });
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(80)) { EasingFunction = ease });
            };
            btn.PreviewMouseLeftButtonUp += (s, e) =>
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            };

            var tpl = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            tpl.VisualTree = border;

            var disTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            tpl.Triggers.Add(disTrigger);

            btn.Template = tpl;
            return btn;
        }

        private ComboBox MakeDarkComboBox()
        {
            var cb = new ComboBox
            {
                Height = 38,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = B(C_TEXT),
                Background = B(C_ELEV),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };

            // Dark item container style with smooth animated blue hover
            var itemStyle = new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, B(C_TEXT)));
            itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 8, 12, 8)));
            itemStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));

            var itemTpl = new ControlTemplate(typeof(ComboBoxItem));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "ibd";
            bd.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(0, C_ACCENT.R, C_ACCENT.G, C_ACCENT.B)));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            bd.AppendChild(cp);
            itemTpl.VisualTree = bd;

            var transparentBlue = Color.FromArgb(0, C_ACCENT.R, C_ACCENT.G, C_ACCENT.B);
            var enterAct = new BeginStoryboard();
            var sbIn = new Storyboard();
            var cIn = new ColorAnimation(C_ACCENT, TimeSpan.FromMilliseconds(75)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTargetName(cIn, "ibd");
            Storyboard.SetTargetProperty(cIn, new PropertyPath("(Border.Background).(SolidColorBrush.Color)"));
            sbIn.Children.Add(cIn);
            enterAct.Storyboard = sbIn;

            var exitAct = new BeginStoryboard();
            var sbOut = new Storyboard();
            var cOut = new ColorAnimation(transparentBlue, TimeSpan.FromMilliseconds(110)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Storyboard.SetTargetName(cOut, "ibd");
            Storyboard.SetTargetProperty(cOut, new PropertyPath("(Border.Background).(SolidColorBrush.Color)"));
            sbOut.Children.Add(cOut);
            exitAct.Storyboard = sbOut;

            var hl = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
            hl.EnterActions.Add(enterAct);
            hl.ExitActions.Add(exitAct);
            itemTpl.Triggers.Add(hl);
            itemStyle.Setters.Add(new Setter(Control.TemplateProperty, itemTpl));
            cb.ItemContainerStyle = itemStyle;

            // Dark ComboBox control template
            var tpl = new ControlTemplate(typeof(ComboBox));
            var rootGrid = new FrameworkElementFactory(typeof(Grid));

            var toggle = new FrameworkElementFactory(typeof(ToggleButton));
            toggle.SetValue(ToggleButton.FocusableProperty, false);
            toggle.SetValue(ToggleButton.IsCheckedProperty, new System.Windows.Data.Binding("IsDropDownOpen") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent, Mode = System.Windows.Data.BindingMode.TwoWay });

            var tTpl = new ControlTemplate(typeof(ToggleButton));
            var tBd = new FrameworkElementFactory(typeof(Border));
            tBd.Name = "tbd";
            tBd.SetValue(Border.BackgroundProperty, B(C_ELEV));
            tBd.SetValue(Border.BorderBrushProperty, B(C_BORDER));
            tBd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            tBd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            tBd.SetValue(Border.PaddingProperty, new Thickness(12, 0, 12, 0));

            var tGrid = new FrameworkElementFactory(typeof(Grid));
            var c1 = new FrameworkElementFactory(typeof(ColumnDefinition)); c1.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            var c2 = new FrameworkElementFactory(typeof(ColumnDefinition)); c2.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            tGrid.AppendChild(c1); tGrid.AppendChild(c2);

            var arrow = new FrameworkElementFactory(typeof(TextBlock));
            arrow.SetValue(TextBlock.TextProperty, "▾");
            arrow.SetValue(TextBlock.ForegroundProperty, B(C_MUTED));
            arrow.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(Grid.ColumnProperty, 1);
            tGrid.AppendChild(arrow);
            tBd.AppendChild(tGrid);
            tTpl.VisualTree = tBd;
            toggle.SetValue(Control.TemplateProperty, tTpl);
            rootGrid.AppendChild(toggle);

            var contentSite = new FrameworkElementFactory(typeof(ContentPresenter));
            contentSite.SetValue(ContentPresenter.IsHitTestVisibleProperty, false);
            contentSite.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
            contentSite.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
            contentSite.SetValue(ContentPresenter.MarginProperty, new Thickness(12, 0, 28, 0));
            contentSite.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            rootGrid.AppendChild(contentSite);

            var popup = new FrameworkElementFactory(typeof(Popup));
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
            popup.SetValue(Popup.HorizontalOffsetProperty, -1.0);
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetValue(Popup.IsOpenProperty, new TemplateBindingExtension(ComboBox.IsDropDownOpenProperty));
            popup.SetValue(Popup.FocusableProperty, false);

            var popBd = new FrameworkElementFactory(typeof(Border));
            popBd.Name = "popbd";
            popBd.SetValue(Border.BackgroundProperty, B(Color.FromRgb(0x16, 0x19, 0x22)));
            popBd.SetValue(Border.BorderBrushProperty, B(C_BORDER));
            popBd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            popBd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            popBd.SetValue(Border.PaddingProperty, new Thickness(6));
            popBd.SetValue(Border.MarginProperty, new Thickness(0, 4, 0, 0));
            popBd.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            popBd.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
            popBd.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
            popBd.SetValue(TextOptions.TextFormattingModeProperty, TextFormattingMode.Ideal);
            popBd.SetValue(TextOptions.TextRenderingModeProperty, TextRenderingMode.Grayscale);

            var sv = new FrameworkElementFactory(typeof(ScrollViewer));
            sv.SetValue(ScrollViewer.MaxHeightProperty, 220.0);
            var items = new FrameworkElementFactory(typeof(ItemsPresenter));
            sv.AppendChild(items);
            popBd.AppendChild(sv);
            popup.AppendChild(popBd);
            rootGrid.AppendChild(popup);

            tpl.VisualTree = rootGrid;
            cb.Template = tpl;

            cb.DropDownOpened += (s, e) =>
            {
                var p = cb.Template.FindName("popbd", cb) as Border;
                if (p != null)
                {
                    var sc = new ScaleTransform(1.0, 0.90);
                    p.RenderTransformOrigin = new Point(0.5, 0.0);
                    p.RenderTransform = sc;
                    p.Opacity = 0.0;
                    var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                    p.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.90, 1.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
                }
            };
            return cb;
        }

        private void SetPill(Border pill, Ellipse dot, TextBlock txt, string state, string text)
        {
            txt.Text = text;
            if (state == "ok")
            {
                pill.Background = B(C_GREEN_BG); dot.Fill = B(C_GREEN); txt.Foreground = B(C_GREEN);
            }
            else if (state == "warn")
            {
                pill.Background = B(C_AMBER_BG); dot.Fill = B(C_AMBER); txt.Foreground = B(C_AMBER);
            }
            else
            {
                pill.Background = B(C_RED_BG); dot.Fill = B(C_RED); txt.Foreground = B(C_RED);
            }
        }

        private void LoadStrategies()
        {
            _cbStrategy.Items.Clear();
            string sDir = Path.Combine(_rootDir, "strategies");
            if (!Directory.Exists(sDir)) sDir = _rootDir;
            var bats = Directory.GetFiles(sDir, "general*.bat").Select(Path.GetFileName).OrderBy(n => n).ToList();
            foreach (var b in bats) _cbStrategy.Items.Add(Path.GetFileNameWithoutExtension(b));
            var active = GetActiveStrategyName();
            int idx = bats.FindIndex(b => Path.GetFileNameWithoutExtension(b).Equals(active, StringComparison.OrdinalIgnoreCase));
            _cbStrategy.SelectedIndex = idx >= 0 ? idx : (bats.Count > 0 ? 0 : -1);
        }

        private string GetActiveStrategyName()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\zapret"))
                    return k != null ? (k.GetValue("zapret-discord-youtube") as string ?? "general") : "general";
            }
            catch { return "general"; }
        }

        private void SetBusy(bool busy, string msg)
        {
            _isBusy = busy;
            _btnZapretToggle.IsEnabled = !busy;
            _btnWarpToggle.IsEnabled = !busy;
            _btnV6Disable.IsEnabled = !busy;
            _btnTgToggle.IsEnabled = !busy;
            _btnTgAdd.IsEnabled = !busy;
            _btnApplyStrat.IsEnabled = !busy && !_isAutoPicking;
            _btnAutoPick.IsEnabled = !busy && !_isAutoPicking;
            _btnDnsApply.IsEnabled = !busy;
            _btnDnsAuto.IsEnabled = !busy;
            _footerTxt.Text = msg;
        }

        private void ToggleAiOverlay(bool show)
        {
            if (show)
            {
                _mainContent.Effect = new BlurEffect { Radius = 14 };
                _aiOverlay.Opacity = 0;
                _aiOverlay.Visibility = Visibility.Visible;
                _aiOverlay.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
                _aiInput.Focus();
            }
            else
            {
                _aiOverlay.Visibility = Visibility.Collapsed;
                _mainContent.Effect = _isAutoPicking && !_autoMinimized ? new BlurEffect { Radius = 14 } : null;
            }
        }

        private Border AddAiBubble(string text, bool isUser)
        {
            var slide = new TranslateTransform(0, 10);
            var bd = new Border
            {
                Background = B(isUser ? Color.FromRgb(0x1D, 0x4E, 0xD8) : C_ELEV),
                BorderBrush = B(isUser ? C_ACCENT : C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(isUser ? 50 : 0, 0, isUser ? 0 : 50, 8),
                HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Opacity = 0,
                RenderTransform = slide
            };
            bd.Child = new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                FontFamily = _uiFont,
                Foreground = B(C_TEXT),
                TextWrapping = TextWrapping.Wrap
            };
            _aiChatStack.Children.Add(bd);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            bd.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
            _aiScroll.ScrollToEnd();
            return bd;
        }

        private Border ShowThinkingBubble(out DispatcherTimer timer)
        {
            var slide = new TranslateTransform(0, 8);
            var dot = new Ellipse { Width = 7, Height = 7, Fill = B(C_ACCENT), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) };
            dot.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(550)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
            var txt = new TextBlock { Text = "Думает.", FontSize = 12, FontWeight = FontWeights.SemiBold, FontFamily = _uiFont, Foreground = B(C_MUTED), VerticalAlignment = VerticalAlignment.Center };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(txt);
            var bd = new Border
            {
                Background = B(C_ELEV),
                BorderBrush = B(C_BORDER),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(11, 7, 12, 7),
                Margin = new Thickness(0, 0, 50, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Opacity = 0,
                RenderTransform = slide,
                Child = sp
            };
            _aiChatStack.Children.Add(bd);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            bd.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
            _aiScroll.ScrollToEnd();

            int step = 0;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) };
            timer.Tick += (s, e) => { step = (step + 1) % 3; txt.Text = "Думает" + new string('.', step + 1); };
            timer.Start();
            return bd;
        }

        private async Task SendAiFromBox()
        {
            string q = (_aiInput.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q)) return;
            _aiInput.Text = "";
            await SendAiMessage(q);
        }

        private async Task SendAiMessage(string prompt)
        {
            if (_aiBusy || string.IsNullOrWhiteSpace(prompt)) return;
            _aiBusy = true;
            _btnAiSend.IsEnabled = false;
            _btnAiSend.Content = "...";
            AddAiBubble(prompt, true);
            DispatcherTimer thinkTimer;
            var thinkBd = ShowThinkingBubble(out thinkTimer);

            string zTxt = _zapretStatusTxt.Text;
            string stratTxt = (_cbStrategy.SelectedItem ?? "general").ToString();
            string wTxt = _warpStatusTxt.Text;
            string v6Txt = _v6StatusTxt.Text;
            string tgTxt = _tgStatusTxt.Text;
            string dnsTxt = _dnsStatusTxt.Text;

            string pcDiag = await Task.Run(() => CollectPcDiagnostics());

            string sys = string.Format(
                "Ты встроенный помощник программы Zapret Control (Windows DPI bypass). Отвечай кратко, по делу и на русском языке, без markdown-звёздочек.\n" +
                "Возможности программы: Zapret DPI Bypass (general, ALT1-ALT4, Auto-Pick), Cloudflare WARP (TunnelOnly для Discord/Spotify), System IPv6 (должен быть Disabled), Telegram WS Proxy (+ TG), AI DNS Relay, списки lists\\list-general.txt и lists\\list-exclude.txt.\n" +
                "Состояние программы:\n" +
                "- Zapret: {0}\n- Стратегия: {1}\n- WARP: {2}\n- IPv6: {3}\n- TG WS Proxy: {4}\n- {5}\n" +
                "Индивидуальная диагностика этого ПК:\n{6}",
                zTxt, stratTxt, wTxt, v6Txt, tgTxt, dnsTxt, pcDiag);

            var msgs = new List<Dictionary<string, string>>();
            msgs.Add(new Dictionary<string, string> { { "role", "system" }, { "content", sys } });
            int start = Math.Max(0, _aiHistory.Count - 8);
            for (int i = start; i < _aiHistory.Count; i++) msgs.Add(_aiHistory[i]);
            msgs.Add(new Dictionary<string, string> { { "role", "user" }, { "content", prompt } });

            string reply = await Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    var ser = new JavaScriptSerializer();
                    var payload = new Dictionary<string, object> { { "model", "openai-fast" }, { "messages", msgs } };
                    byte[] data = Encoding.UTF8.GetBytes(ser.Serialize(payload));

                    var req = (HttpWebRequest)WebRequest.Create("https://text.pollinations.ai/openai");
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.Timeout = 20000;
                    req.ReadWriteTimeout = 20000;
                    req.ContentLength = data.Length;
                    using (var st = req.GetRequestStream()) st.Write(data, 0, data.Length);

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        var root = ser.Deserialize<Dictionary<string, object>>(sr.ReadToEnd());
                        var choices = root["choices"] as System.Collections.ArrayList;
                        var first = choices[0] as Dictionary<string, object>;
                        var msg = first["message"] as Dictionary<string, object>;
                        return ((msg["content"] as string) ?? "").Replace("**", "").Trim();
                    }
                }
                catch
                {
                    return null;
                }
            });

            thinkTimer.Stop();
            _aiChatStack.Children.Remove(thinkBd);

            if (string.IsNullOrEmpty(reply))
                reply = BuildLocalAiFallback(prompt, pcDiag);

            _aiHistory.Add(new Dictionary<string, string> { { "role", "user" }, { "content", prompt } });
            _aiHistory.Add(new Dictionary<string, string> { { "role", "assistant" }, { "content", reply } });
            AddAiBubble(string.IsNullOrEmpty(reply) ? "Пустой ответ от сервера." : reply, false);

            _aiBusy = false;
            _btnAiSend.IsEnabled = true;
            _btnAiSend.Content = "Send";
        }

        private string CollectPcDiagnostics()
        {
            var sb = new StringBuilder();
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string prod = k != null ? (k.GetValue("ProductName") as string ?? "Windows") : "Windows";
                    string ver = k != null ? (k.GetValue("DisplayVersion") as string ?? "") : "";
                    sb.AppendLine("- ОС: " + prod + " " + ver);
                }
            }
            catch { }

            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                {
                    int pe = k != null && k.GetValue("ProxyEnable") != null ? Convert.ToInt32(k.GetValue("ProxyEnable")) : 0;
                    string ps = k != null ? (k.GetValue("ProxyServer") as string ?? "") : "";
                    sb.AppendLine("- Системный прокси Windows: " + (pe == 1 ? ("ВКЛ (" + ps + ")") : "выключен"));
                }
            }
            catch { }

            try
            {
                string ad = RunCapture("powershell.exe", "-NoProfile -Command \"$a = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and $_.Name -notmatch 'Radmin|Loopback|CloudflareWARP|vEthernet|VMware|VirtualBox' } | Sort-Object { $_.Name -ne 'Ethernet' } | Select-Object -First 1; if ($a) { Write-Output ($a.Name + ' (' + $a.LinkSpeed + ')') }\"").Trim();
                if (!string.IsNullOrEmpty(ad)) sb.AppendLine("- Активный адаптер: " + ad);
            }
            catch { }

            try
            {
                string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (File.Exists(hostsPath))
                {
                    var lines = File.ReadAllLines(hostsPath).Where(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#")).ToList();
                    bool slowGh = lines.Any(l => l.Contains("146.75.22.132"));
                    sb.AppendLine("- Записей в hosts: " + lines.Count + (slowGh ? " (ВНИМАНИЕ: есть медленный 146.75.22.132 для GitHub!)" : ""));
                }
            }
            catch { }

            try
            {
                var found = new List<string>();
                foreach (var pn in new[] { "winws2", "winws", "goodbyedpi", "xray", "sing-box", "v2rayN", "nekoray", "TgWsProxy" })
                    if (Process.GetProcessesByName(pn).Length > 0) found.Add(pn);
                sb.AppendLine("- Активные процессы: " + (found.Count > 0 ? string.Join(", ", found) : "нет"));
                sb.AppendLine("- Драйвер WinDivert: " + GetSvcStatus("WinDivert") + ", WinDivert14: " + GetSvcStatus("WinDivert14"));
            }
            catch { }

            return sb.ToString().Trim();
        }

        private string BuildLocalAiFallback(string prompt, string pcDiag)
        {
            string p = (prompt ?? "").ToLowerInvariant();
            string z = _zapretStatusTxt.Text;
            string s = (_cbStrategy.SelectedItem ?? "general").ToString();
            string w = _warpStatusTxt.Text;
            string v6 = _v6StatusTxt.Text;
            string tg = _tgStatusTxt.Text;
            string dns = _dnsStatusTxt.Text;
            var sb = new StringBuilder();

            if (p.Contains("не запуск") || p.Contains("ошиб") || p.Contains("драйвер") || p.Contains("старт"))
            {
                sb.AppendLine("Если Zapret не запускается:");
                sb.AppendLine("1. Запусти ZapretPanel.exe от имени администратора.");
                sb.AppendLine("2. Нажми Stop, затем Start (или выбери стратегию и нажми Apply) — панель сама очистит старые WinDivert/WinDivert14/GoodbyeDPI.");
                sb.AppendLine("3. Если в памяти застрял старый драйвер WinDivert от другой сборки — перезагрузи ПК и нажми Start снова.");
            }
            else if (p.Contains("ютуб") || p.Contains("youtube") || p.Contains("видео"))
            {
                sb.AppendLine("По YouTube:");
                sb.AppendLine("1. Нажми Auto-Pick — он проверит реальную загрузку видео в Chrome/Edge по всем 5 стратегиям.");
                sb.AppendLine("2. Проверь System IPv6: сейчас «" + v6 + "» (должно быть Disabled).");
                sb.AppendLine("3. Если включён WARP («" + w + "»), попробуй временно Disconnect — иногда маршруты WARP замедляют YouTube.");
            }
            else if (p.Contains("дискорд") || p.Contains("discord") || p.Contains("стикер") || p.Contains("голос"))
            {
                sb.AppendLine("По Discord:");
                sb.AppendLine("1. Для голоса и стримов включи Cloudflare WARP (кнопка Connect, сначала должен работать Zapret).");
                sb.AppendLine("2. После изменения настроек нажми Ctrl+R в окне Discord, чтобы сбросить старые соединения.");
                sb.AppendLine("3. Текущий статус: Zapret = " + z + ", WARP = " + w + ".");
            }
            else if (p.Contains("тг") || p.Contains("телег") || p.Contains("tg"))
            {
                sb.AppendLine("По Telegram:");
                sb.AppendLine("1. В строке Telegram WS Proxy нажми Start (сейчас: " + tg + ").");
                sb.AppendLine("2. Нажми синюю кнопку «+ TG» — она сразу добавит прокси в Telegram Desktop.");
            }
            else
            {
                sb.AppendLine("Индивидуальная диагностика ПК и программы:");
                sb.AppendLine("• Zapret: " + z + " (стратегия: " + s + ")");
                sb.AppendLine("• WARP: " + w);
                sb.AppendLine("• IPv6: " + v6);
                sb.AppendLine("• TG WS Proxy: " + tg);
                sb.AppendLine("• " + dns);
                if (!string.IsNullOrEmpty(pcDiag)) sb.AppendLine(pcDiag);
                sb.AppendLine("Совет: если что-то не грузит — нажми Auto-Pick для подбора лучшей стратегии под провайдера.");
            }
            return sb.ToString().Trim();
        }

        private void SetAutoOverlayMinimized(bool min)
        {
            _autoMinimized = min;
            if (!_isAutoPicking)
            {
                _autoOverlay.Visibility = Visibility.Collapsed;
                _autoMiniBar.Visibility = Visibility.Collapsed;
                _mainContent.Effect = null;
                return;
            }
            if (min)
            {
                _autoOverlay.Visibility = Visibility.Collapsed;
                _autoMiniBar.Visibility = Visibility.Visible;
                _mainContent.Effect = null;
            }
            else
            {
                _autoMiniBar.Visibility = Visibility.Collapsed;
                _mainContent.Effect = new BlurEffect { Radius = 14 };
                _autoOverlay.Opacity = 0;
                _autoOverlay.Visibility = Visibility.Visible;
                _autoOverlay.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
            }
        }

        private async Task RunAutoPickInApp()
        {
            if (_isAutoPicking) return;
            _isAutoPicking = true;
            _btnApplyStrat.IsEnabled = false;
            _btnAutoPick.IsEnabled = false;
            _autoTitleTxt.Text = "ПОДБОР СТРАТЕГИЙ";
            _autoLogTxt.Text = "Запуск проверки...";
            _autoMiniTxt.Text = "Auto-Pick running...";
            _btnAutoMin.Content = "Minimize";
            SetAutoOverlayMinimized(false);

            string script = Path.Combine(_rootDir, "scripts", "switch-strategy.ps1");
            if (!File.Exists(script)) script = Path.Combine(_rootDir, "switch-strategy.ps1");

            await Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -Auto")
                    {
                        WorkingDirectory = _rootDir,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8
                    };
                    using (var p = Process.Start(psi))
                    {
                        p.ErrorDataReceived += (s2, e2) => { };
                        p.BeginErrorReadLine();
                        var sb = new System.Text.StringBuilder();
                        string line;
                        while ((line = p.StandardOutput.ReadLine()) != null)
                        {
                            string t = line.Trim();
                            if (string.IsNullOrEmpty(t) || t.StartsWith("===") || t.StartsWith("Проверяю") || t.StartsWith("открытие")) continue;
                            sb.AppendLine(t);
                            string snap = sb.ToString().TrimEnd();
                            Dispatcher.Invoke(() =>
                            {
                                _autoLogTxt.Text = snap;
                                _autoMiniTxt.Text = t.Length > 42 ? t.Substring(0, 42) + "..." : t;
                            });
                        }
                        p.WaitForExit(30000);
                    }
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() => { _autoLogTxt.Text += "\nError: " + ex.Message; });
                }
            });

            _isAutoPicking = false;
            _btnApplyStrat.IsEnabled = true;
            _btnAutoPick.IsEnabled = true;
            _autoTitleTxt.Text = "ПОДБОР ЗАВЕРШЁН";
            _autoMiniTxt.Text = "Auto-Pick finished";
            _btnAutoMin.Content = "Close";
            LoadStrategies();
            RefreshStatusAsync();
        }

        private async void RefreshStatusAsync()
        {
            if (_isBusy) return;
            var info = await Task.Run(() =>
            {
                string zStat = GetSvcStatus("zapret");
                string wSvc = GetSvcStatus("CloudflareWARP");
                string wCli = wSvc == "Running" ? RunCapture(@"C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe", "--accept-tos status") : "Stopped";
                int v6Val = 0;
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters"))
                        if (k != null && k.GetValue("DisabledComponents") != null) v6Val = Convert.ToInt32(k.GetValue("DisabledComponents"));
                }
                catch { }
                string dns = RunCapture("powershell.exe", "-NoProfile -Command \"$a = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and $_.Name -notmatch 'Radmin|Loopback|CloudflareWARP|vEthernet|VMware|VirtualBox' } | Sort-Object { $_.Name -ne 'Ethernet' } | Select-Object -First 1; if ($a) { (Get-DnsClientServerAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue).ServerAddresses -join ', ' }\"");
                bool tgExists = File.Exists(Path.Combine(_rootDir, "bin", "TgWsProxy.exe"));
                bool tgOn = Process.GetProcessesByName("TgWsProxy").Length > 0 || Process.GetProcessesByName("TgWsProxy_windows").Length > 0;
                return new { zStat, wSvc, wCli, v6Disabled = (v6Val == 0xFF || v6Val == 255), dns = dns.Trim(), active = GetActiveStrategyName(), tgExists, tgOn };
            });

            bool zOn = info.zStat == "Running";
            SetPill(_zapretPill, _zapretDot, _zapretStatusTxt, zOn ? "ok" : "err", zOn ? "Active (" + info.active + ")" : "Stopped (" + info.zStat + ")");
            _btnZapretToggle.Content = zOn ? "Stop" : "Start";

            bool wConn = info.wCli.IndexOf("Connected", StringComparison.OrdinalIgnoreCase) >= 0 && info.wCli.IndexOf("Disconnected", StringComparison.OrdinalIgnoreCase) < 0;
            SetPill(_warpPill, _warpDot, _warpStatusTxt, wConn ? "ok" : (info.wSvc == "Running" ? "warn" : "err"),
                wConn ? "Connected (TunnelOnly)" : (info.wSvc == "Running" ? "Disconnected" : "Service Stopped"));
            _btnWarpToggle.Content = wConn ? "Disconnect" : (zOn ? "Connect" : "Need Zapret");
            _btnWarpToggle.IsEnabled = wConn || zOn;

            SetPill(_v6Pill, _v6Dot, _v6StatusTxt, info.v6Disabled ? "ok" : "warn", info.v6Disabled ? "Disabled (Optimal)" : "Enabled (Unstable)");
            _btnV6Disable.IsEnabled = !info.v6Disabled;
            _btnV6Disable.Content = info.v6Disabled ? "Disabled" : "Disable";

            if (!info.tgExists)
            {
                SetPill(_tgPill, _tgDot, _tgStatusTxt, "err", "Not Found");
                _btnTgToggle.Content = "Missing";
                _btnTgToggle.IsEnabled = false;
                _btnTgAdd.IsEnabled = false;
            }
            else
            {
                SetPill(_tgPill, _tgDot, _tgStatusTxt, info.tgOn ? "ok" : "warn", info.tgOn ? "Running (Active)" : "Stopped");
                _btnTgToggle.Content = info.tgOn ? "Stop" : "Start";
                _btnTgToggle.IsEnabled = true;
                _btnTgAdd.IsEnabled = true;
            }

            _dnsStatusTxt.Text = "DNS: " + (string.IsNullOrEmpty(info.dns) ? "DHCP / Auto" : info.dns);
        }

        private string GetSvcStatus(string name)
        {
            try
            {
                using (var sc = new ServiceController(name)) return sc.Status.ToString();
            }
            catch { return "NotInstalled"; }
        }

        private async Task ToggleZapret()
        {
            string curStat = GetSvcStatus("zapret");
            bool zOn = curStat == "Running";
            string strat = _cbStrategy.SelectedItem as string;
            if (string.IsNullOrEmpty(strat)) strat = "general";
            string batFile = strat.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ? strat : (strat + ".bat");
            SetBusy(true, zOn ? "Stopping zapret..." : (curStat == "NotInstalled" ? "Installing & starting zapret..." : "Starting zapret..."));
            await Task.Run(() =>
            {
                if (zOn)
                {
                    RunHidden("sc.exe", "stop zapret");
                    RunHidden("taskkill.exe", "/F /IM winws2.exe");
                    RunHidden("taskkill.exe", "/F /IM winws.exe");
                    RunHidden("sc.exe", "stop WinDivert");
                    RunHidden("sc.exe", "stop WinDivert14");
                }
                else
                {
                    bool started = false;
                    if (curStat != "NotInstalled")
                    {
                        RunHidden("sc.exe", "start zapret");
                        for (int i = 0; i < 6; i++)
                        {
                            if (GetSvcStatus("zapret") == "Running") { started = true; break; }
                            System.Threading.Thread.Sleep(400);
                        }
                    }
                    if (!started)
                    {
                        string inst = Path.Combine(_rootDir, "scripts", "install.ps1");
                        if (!File.Exists(inst)) inst = Path.Combine(_rootDir, "install.ps1");
                        if (File.Exists(inst))
                            RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + inst + "\" -Strategy \"" + batFile + "\"");
                    }
                }
            });
            SetBusy(false, "Ready");
            RefreshStatusAsync();
        }

        private async Task ToggleWarp()
        {
            string wCli = @"C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe";
            if (!File.Exists(wCli)) { SetBusy(false, "WARP not installed (2-DISCORD-VOICE-FIX.bat)"); return; }
            string st = RunCapture(wCli, "--accept-tos status");
            bool isConn = st.IndexOf("Connected", StringComparison.OrdinalIgnoreCase) >= 0 && st.IndexOf("Disconnected", StringComparison.OrdinalIgnoreCase) < 0;
            if (!isConn && GetSvcStatus("zapret") != "Running")
            {
                SetBusy(false, "Enable Zapret first!");
                RefreshStatusAsync();
                return;
            }
            SetBusy(true, isConn ? "Disconnecting WARP..." : "Connecting WARP...");
            await Task.Run(() =>
            {
                if (isConn) RunHidden(wCli, "--accept-tos disconnect");
                else
                {
                    RunHidden("sc.exe", "start CloudflareWARP");
                    System.Threading.Thread.Sleep(1500);
                    RunHidden(wCli, "--accept-tos connect");
                    System.Threading.Thread.Sleep(2500);
                    RunHidden("powershell.exe", "-NoProfile -Command \"Disable-NetAdapterBinding -Name 'CloudflareWARP' -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue\"");
                }
            });
            SetBusy(false, "Ready");
            RefreshStatusAsync();
        }

        private async Task DisableIpv6()
        {
            SetBusy(true, "Disabling IPv6...");
            await Task.Run(() =>
            {
                RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"Set-ItemProperty 'HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip6\\Parameters' -Name 'DisabledComponents' -Type DWord -Value 0xFF -Force; Get-NetAdapterBinding -ComponentID ms_tcpip6 | Disable-NetAdapterBinding -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue; Clear-DnsClientCache\"");
            });
            SetBusy(false, "IPv6 disabled");
            RefreshStatusAsync();
        }

        private async Task ToggleTgProxy()
        {
            string exe = Path.Combine(_rootDir, "bin", "TgWsProxy.exe");
            if (!File.Exists(exe)) { SetBusy(false, "bin\\TgWsProxy.exe not found"); RefreshStatusAsync(); return; }
            bool tgOn = Process.GetProcessesByName("TgWsProxy").Length > 0;
            SetBusy(true, tgOn ? "Stopping TG WS Proxy..." : "Starting TG WS Proxy...");
            await Task.Run(() =>
            {
                if (tgOn)
                {
                    foreach (var p in Process.GetProcessesByName("TgWsProxy")) { try { p.Kill(); } catch { } }
                }
                else
                {
                    try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.Combine(_rootDir, "bin"), UseShellExecute = true }); } catch { }
                    System.Threading.Thread.Sleep(1000);
                }
            });
            SetBusy(false, "Ready");
            RefreshStatusAsync();
        }

        private async Task AddTgProxyToTelegram()
        {
            string exe = Path.Combine(_rootDir, "bin", "TgWsProxy.exe");
            string cfgPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TgWsProxy", "config.json");
            SetBusy(true, "Opening proxy in Telegram...");
            string url = await Task.Run(() =>
            {
                if (!File.Exists(cfgPath) && File.Exists(exe))
                {
                    if (Process.GetProcessesByName("TgWsProxy").Length == 0)
                    {
                        try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.Combine(_rootDir, "bin"), UseShellExecute = true }); } catch { }
                    }
                    for (int i = 0; i < 15 && !File.Exists(cfgPath); i++) System.Threading.Thread.Sleep(200);
                }

                string host = "127.0.0.1";
                string port = "1443";
                string secret = "";
                if (File.Exists(cfgPath))
                {
                    try
                    {
                        string json = File.ReadAllText(cfgPath);
                        var mh = System.Text.RegularExpressions.Regex.Match(json, "\"host\"\\s*:\\s*\"([^\"]+)\"");
                        if (mh.Success) host = mh.Groups[1].Value;
                        var mp = System.Text.RegularExpressions.Regex.Match(json, "\"port\"\\s*:\\s*(\\d+)");
                        if (mp.Success) port = mp.Groups[1].Value;
                        var ms = System.Text.RegularExpressions.Regex.Match(json, "\"secret\"\\s*:\\s*\"([^\"]+)\"");
                        if (ms.Success) secret = ms.Groups[1].Value;
                    }
                    catch { }
                }

                if (!string.IsNullOrEmpty(secret))
                    return "tg://proxy?server=" + host + "&port=" + port + "&secret=" + secret;
                return "tg://socks?server=" + host + "&port=" + port;
            });

            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            SetBusy(false, "Ready");
            RefreshStatusAsync();
        }

        private async Task ApplySelectedStrategy()
        {
            var strat = _cbStrategy.SelectedItem as string;
            if (string.IsNullOrEmpty(strat)) return;
            string batFile = strat.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ? strat : (strat + ".bat");
            SetBusy(true, "Applying " + strat + "...");
            string inst = Path.Combine(_rootDir, "scripts", "install.ps1");
            if (!File.Exists(inst)) inst = Path.Combine(_rootDir, "install.ps1");
            await Task.Run(() => RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + inst + "\" -Strategy \"" + batFile + "\""));
            SetBusy(false, "Applied: " + strat);
            RefreshStatusAsync();
        }

        private async Task ApplySelectedDns()
        {
            int idx = _cbDns.SelectedIndex;
            string cmd = idx == 0 ? "Set-DnsClientServerAddress -InterfaceIndex $i -ServerAddresses @('45.8.146.108','91.107.124.176')"
                       : idx == 1 ? "Set-DnsClientServerAddress -InterfaceIndex $i -ServerAddresses @('164.5.224.81','179.254.166.171')"
                       : idx == 2 ? "Set-DnsClientServerAddress -InterfaceIndex $i -ServerAddresses @('8.8.8.8','8.8.4.4')"
                       : "Set-DnsClientServerAddress -InterfaceIndex $i -ResetServerAddresses";
            SetBusy(true, "Updating DNS...");
            await Task.Run(() =>
            {
                string ps = "$a = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and $_.Name -notmatch 'Radmin|Loopback|CloudflareWARP|vEthernet|VMware|VirtualBox' } | Sort-Object { $_.Name -ne 'Ethernet' } | Select-Object -First 1; if ($a) { $i = $a.ifIndex; " + cmd + "; Clear-DnsClientCache }";
                RunHidden("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"");
            });
            SetBusy(false, "DNS updated");
            RefreshStatusAsync();
        }

        private async Task AutoPickDns()
        {
            SetBusy(true, "Benchmarking AI DNS...");
            var best = await Task.Run(() =>
            {
                string ps = @"
$cands = @(
    @{ Idx = 0; Name = 'Comss.one AI DNS'; IPs = @('45.8.146.108','91.107.124.176') },
    @{ Idx = 1; Name = 'Malw.link AI DNS'; IPs = @('164.5.224.81','179.254.166.171') },
    @{ Idx = 2; Name = 'Google DNS';       IPs = @('8.8.8.8','8.8.4.4') }
)
$best = $null
foreach ($c in $cands) {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $r = Resolve-DnsName 'chatgpt.com' -Server $c.IPs[0] -Type A -DnsOnly -ErrorAction SilentlyContinue
    $sw.Stop()
    if ($r) {
        $ms = [int]$sw.ElapsedMilliseconds
        $isAi = ($c.Idx -lt 2)
        if (-not $best -or ($isAi -and -not $best.IsAi) -or ($isAi -eq $best.IsAi -and $ms -lt $best.Ms)) {
            $best = [PSCustomObject]@{ Idx = $c.Idx; Name = $c.Name; IPs = $c.IPs; Ms = $ms; IsAi = $isAi }
        }
    }
}
if (-not $best) { $best = [PSCustomObject]@{ Idx = 2; Name = 'Google DNS'; IPs = @('8.8.8.8','8.8.4.4'); Ms = 0; IsAi = $false } }
$a = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' -and $_.Name -notmatch 'Radmin|Loopback|CloudflareWARP|vEthernet|VMware|VirtualBox' } | Sort-Object { $_.Name -ne 'Ethernet' } | Select-Object -First 1
if ($a) { Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ServerAddresses $best.IPs; Clear-DnsClientCache }
Write-Output ""$($best.Idx)|$($best.Name)|$($best.Ms)""
";
                return RunCapture("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps.Replace("\"", "`\"") + "\"").Trim();
            });

            var parts = best.Split('|');
            if (parts.Length >= 3)
            {
                int idx;
                if (int.TryParse(parts[0], out idx) && idx >= 0 && idx < _cbDns.Items.Count)
                    _cbDns.SelectedIndex = idx;
                SetBusy(false, parts[1] + " (" + parts[2] + " ms)");
            }
            else
            {
                SetBusy(false, "DNS auto-pick done");
            }
            RefreshStatusAsync();
        }

        private void RunBatWindow(string batName)
        {
            string p = Path.Combine(_rootDir, batName);
            if (File.Exists(p)) Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + p + "\"") { WorkingDirectory = _rootDir, UseShellExecute = true });
        }

        private void OpenTarget(string target)
        {
            if (File.Exists(target) || Directory.Exists(target)) Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }

        private void HideToTray()
        {
            if (_snowTimer != null) _snowTimer.Stop();
            _win.Hide();
        }

        private void InitSnow()
        {
            for (int i = 0; i < 30; i++)
            {
                double sz = 2.0 + _rng.NextDouble() * 2.6;
                byte alpha = (byte)(45 + _rng.Next(95));
                var el = new Ellipse
                {
                    Width = sz,
                    Height = sz,
                    Fill = B(Color.FromArgb(alpha, 226, 238, 255))
                };
                var fl = new Flake
                {
                    Dot = el,
                    X = _rng.NextDouble() * 540,
                    Y = _rng.NextDouble() * 680,
                    SpeedY = 0.45 + _rng.NextDouble() * 0.95,
                    DriftAmp = 0.2 + _rng.NextDouble() * 0.45,
                    Phase = _rng.NextDouble() * Math.PI * 2,
                    Size = sz
                };
                Canvas.SetLeft(el, fl.X);
                Canvas.SetTop(el, fl.Y);
                _snowCanvas.Children.Add(el);
                _flakes.Add(fl);
            }
            _snowTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
            _snowTimer.Tick += (s, e) => TickSnow();
            _snowTimer.Start();
        }

        private void TickSnow()
        {
            double w = _win.ActualWidth > 0 ? _win.ActualWidth : 540;
            double h = _win.ActualHeight > 0 ? _win.ActualHeight : 680;
            foreach (var fl in _flakes)
            {
                fl.Y += fl.SpeedY;
                fl.Phase += 0.025;
                fl.X += Math.Sin(fl.Phase) * fl.DriftAmp;
                if (fl.Y > h + 6)
                {
                    fl.Y = -6;
                    fl.X = _rng.NextDouble() * w;
                }
                if (fl.X < -6) fl.X = w + 4;
                if (fl.X > w + 6) fl.X = -4;
                Canvas.SetLeft(fl.Dot, fl.X);
                Canvas.SetTop(fl.Dot, fl.Y);
            }
        }

        private void ToggleSnow()
        {
            _snowEnabled = !_snowEnabled;
            _snowCanvas.Visibility = _snowEnabled ? Visibility.Visible : Visibility.Collapsed;
            if (_snowEnabled) _snowTimer.Start(); else _snowTimer.Stop();
            _btnSnow.Opacity = _snowEnabled ? 1.0 : 0.45;
        }

        private async Task RunQuickCmd(string cmd) { await Task.Run(() => RunHidden("cmd.exe", "/c " + cmd)); RefreshStatusAsync(); }
        private void RunHidden(string file, string args, int timeoutMs = 45000) { try { var p = Process.Start(new ProcessStartInfo(file, args) { CreateNoWindow = true, UseShellExecute = false }); if (p != null) p.WaitForExit(timeoutMs); } catch { } }
        private string RunCapture(string file, string args) { try { var p = Process.Start(new ProcessStartInfo(file, args) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true }); if (p == null) return ""; string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(5000); return o; } catch { return ""; } }
    }
}
