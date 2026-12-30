using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

[assembly:AssemblyTitle("声熠工具箱")]
[assembly:AssemblyCompany("余音 / zhuzm")]
[assembly:AssemblyProduct("VoxGleam Kit")]
[assembly:AssemblyCopyright("© 2026 余音 / zhuzm")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Yuyin {
internal partial class App {
    [STAThread] static void Main() {
        var app = new Application();
        try {
            System.Threading.SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            var ui = new App(new Core());
            app.Run(ui.Win);
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "声熠工具箱");
        }
    }

    sealed class NavEntry {
        internal int Index;
        internal Button Button;
        internal Border Pill;
        internal TextBlock Icon;
        internal TextBlock Label;
        internal TextBlock Chevron;
    }

    internal Window Win;
    internal Core C;
    internal ListView Rows;
    internal TextBox Edit;

    internal int page = -1;
    internal int generation;
    internal bool admin;
    internal bool dirty;
    internal bool loading;
    internal List<Item> plugins;
    internal string custom;
    internal int skipped;
    internal TextBox search;
    internal ComboBox filter;
    internal string pendingSearch;
    internal Action<Item> detailBuilder;

    internal bool IsDark { get; private set; }
    internal int PageIndex { get { return page; } }
    internal string VersionText { get; private set; }

    readonly List<NavEntry> navEntries = new List<NavEntry>();
    DispatcherTimer toastTimer;
    int toastGen;
    bool sideWanted = true;

    internal static readonly string[] titles = {
        "工作台", "插件列表", "扫描重置", "播放器备份", "备份记录",
        "Hosts 编辑", "宿主网络", "系统工具", "资源中心", "系统通道", "插件清理"
    };
    internal static readonly string[] icons = {
        "\uE80F", "\uE74C", "\uE72C", "\uE8B7", "\uE81C",
        "\uE70F", "\uE968", "\uE713", "\uE896", "\uE767", "\uE74D"
    };
    internal static readonly string[] subs = {
        "查看本机的音频环境，选择要处理的项目。",
        "按文件识别 VST3、CLAP 和 DLL 候选项。不会加载插件，发现文件不代表宿主已识别。",
        "关闭宿主后，备份并移出选定版本的扫描缓存和屏蔽列表。保留 VST 路径、声卡配置及工程。",
        "选择一个播放器备份本机配置。请先退出该播放器。备份可能含个人偏好或账号信息，请妥善保管。",
        "选择一个本机快照恢复。若目标文件已存在，会先自动备份当前版本。",
        "直接编辑系统 Hosts。保存前自动备份，请仅添加可信的本地解析记录。",
        "查看 Studio One 和 Studio Pro 当前已建立的 IPv4 TCP 连接。可单独管理所选应用的出站规则。",
        "按用途打开 Windows 设置。带有确认提示的操作会影响正在使用的系统或音频设备。",
        "浏览厂商支持页和自定义资源。支持网页、网盘和 HTTPS 文件直链，下载后不会自动运行。",
        "查看默认播放和录音设备。可按设备保存及还原主音量和静音状态，默认路由由 Windows 管理。",
        "检查本机厂商目录。建议先使用厂商卸载器，再按需隔离残留。不会批量删除注册表、预设或授权。"
    };

    static readonly DataTemplate TplCheckBox = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<CheckBox HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" " +
        "IsChecked=\"{Binding IsSelected, RelativeSource={RelativeSource AncestorType=ListViewItem}, Mode=TwoWay}\"/>" +
        "</DataTemplate>");

    static readonly DataTemplate TplName = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<TextBlock Text=\"{Binding Name}\" FontWeight=\"SemiBold\" FontSize=\"13\" " +
        "Foreground=\"{DynamicResource TextPrimary}\" TextTrimming=\"CharacterEllipsis\" VerticalAlignment=\"Center\" Margin=\"4,0\"/>" +
        "</DataTemplate>");

    static readonly DataTemplate TplTypePill = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<Border Background=\"{DynamicResource BadgeNeutralBg}\" CornerRadius=\"6\" Padding=\"8,3\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\">" +
        "<TextBlock Text=\"{Binding Type}\" FontSize=\"11.5\" Foreground=\"{DynamicResource BadgeNeutralText}\" TextTrimming=\"CharacterEllipsis\"/>" +
        "</Border></DataTemplate>");

    static readonly DataTemplate TplTypePlain = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<TextBlock Text=\"{Binding Type}\" FontSize=\"12.5\" Foreground=\"{DynamicResource TextSecondary}\" TextTrimming=\"CharacterEllipsis\" VerticalAlignment=\"Center\" Margin=\"2,0\"/>" +
        "</DataTemplate>");

    static readonly DataTemplate TplStatePill = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
        "<Border x:Name=\"pill\" Background=\"{DynamicResource BadgeNeutralBg}\" CornerRadius=\"6\" Padding=\"8,3\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\">" +
        "<StackPanel Orientation=\"Horizontal\" VerticalAlignment=\"Center\">" +
        "<Ellipse x:Name=\"dot\" Width=\"6\" Height=\"6\" Margin=\"0,1,5,0\" Visibility=\"Collapsed\" Fill=\"{DynamicResource Brand}\" VerticalAlignment=\"Center\"/>" +
        "<TextBlock x:Name=\"lbl\" Text=\"{Binding State}\" FontSize=\"11.5\" Foreground=\"{DynamicResource BadgeNeutralText}\" TextTrimming=\"CharacterEllipsis\"/>" +
        "</StackPanel></Border>" +
        "<DataTemplate.Triggers>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已发现\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"目录包\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已检测\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"可隔离\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"含直链\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"ESTABLISHED\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已建立\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已停用\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource WarningSurface}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Fill\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已隔离\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource WarningSurface}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Fill\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"静音\"><Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource WarningSurface}\"/><Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Fill\" Value=\"{DynamicResource Warning}\"/><Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/></DataTrigger>" +
        "</DataTemplate.Triggers></DataTemplate>");

    static readonly DataTemplate TplLocation = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<TextBlock Text=\"{Binding Location}\" FontFamily=\"Consolas, Microsoft YaHei UI\" FontSize=\"12\" " +
        "Foreground=\"{DynamicResource TextSecondary}\" TextTrimming=\"CharacterEllipsis\" VerticalAlignment=\"Center\" Margin=\"2,0\"/>" +
        "</DataTemplate>");

    static DataTemplate ParseTemplate(string xaml) {
        return (DataTemplate)XamlReader.Parse(xaml);
    }

    internal App(Core core) {
        C = core;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml")) {
            Win = (Window)XamlReader.Load(stream);
        }
        Win.Resources.MergedDictionaries.Add(Theme.LoadDictionary());

        var verAttr = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
            Assembly.GetExecutingAssembly(), typeof(AssemblyInformationalVersionAttribute));
        string ver = verAttr != null && !String.IsNullOrWhiteSpace(verAttr.InformationalVersion)
            ? verAttr.InformationalVersion
            : Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        VersionText = "v" + ver;
        Txt("VersionLabel").Text = VersionText;

        IsDark = Theme.LoadPreference(DataDir);
        Theme.Apply(Win.Resources, IsDark, false);

        Win.MaxHeight = SystemParameters.WorkArea.Height;
        Win.MaxWidth = SystemParameters.WorkArea.Width;

        Rows = Get<ListView>("Rows");
        Edit = Get<TextBox>("Editor");

        Edit.TextChanged += (s, e) => {
            UpdateLineNumbers();
            if (!loading && page == 5) {
                dirty = true;
                Say("有未保存的改动");
                var footRight = Txt("EditorFootRight");
                if (footRight != null) footRight.Text = "有未保存的改动";
            }
        };
        Edit.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((s, e) => {
            var lns = Get<ScrollViewer>("LineNumScroll");
            if (lns != null) lns.ScrollToVerticalOffset(e.VerticalOffset);
        }));

        Win.Closing += (s, e) => {
            if (restarting) {
                e.Cancel = true;
                Say("音频服务重启中，请等待完成。");
                return;
            }
            if (!Leave()) e.Cancel = true;
        };
        Win.Closed += (s, e) => {
            if (download != null) download.Cancel();
        };
        Win.SizeChanged += (s, e) => UpdateResponsiveLayout();

        Rows.SelectionChanged += (s, e) => ShowInfo();
        Rows.MouseDoubleClick += (s, e) => Run(() => {
            if (Rows.SelectedItem == null) return;
            if (page == 8) OpenResource();
            else if (page != 6 && page != 9) OpenFolder();
        });

        var lightBtn = Get<Button>("ThemeLightBtn");
        var darkBtn = Get<Button>("ThemeDarkBtn");
        if (lightBtn != null) lightBtn.Click += (s, e) => SetTheme(false, true);
        if (darkBtn != null) darkBtn.Click += (s, e) => SetTheme(true, true);
        UpdateThemeToggleUi();

        var crumbBtn = Get<Button>("HomeCrumbBtn");
        if (crumbBtn != null) crumbBtn.Click += (s, e) => Go(0);

        var topRefresh = Get<Button>("TopRefresh");
        if (topRefresh != null) {
            topRefresh.Click += (s, e) => Run(() => {
                if (page == 1) Scan();
                else if (page >= 0) Go(page);
            });
        }

        admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        var permText = Txt("PermText");
        if (permText != null) permText.Text = admin ? "管理员权限" : "普通权限";

        var adminBtn = Get<Button>("Elevate");
        adminBtn.Content = BuildButtonContent(admin ? "管理员模式" : "提升权限", "\uEA18");
        adminBtn.ToolTip = admin ? "当前已以管理员身份运行" : "以管理员身份重新打开";
        adminBtn.IsEnabled = !admin;
        adminBtn.Click += (s, e) => Run(() => {
            if (!Leave()) return;
            var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location) {
                UseShellExecute = true,
                Verb = "runas"
            };
            if (Process.Start(start) != null) {
                dirty = false;
                Win.Close();
            }
        });

        BuildSidebarNavigation();
        UpdateResponsiveLayout();
        Go(0);
    }

    void BuildSidebarNavigation() {
        var nav = PanelOf("Nav");
        nav.Children.Clear();
        navEntries.Clear();

        // Grouped sidebar order matching design specification:
        // Workbench (0) | 音频管理 (1, 2, 10, 9) | 本地备份 (3, 4) | 系统与资源 (7, 6, 5, 8)
        int[] order = { 0, 1, 2, 10, 9, 3, 4, 7, 6, 5, 8 };
        for (int idx = 0; idx < order.Length; idx++) {
            int i = order[idx];
            if (i == 1 || i == 3 || i == 7) {
                string groupTitle = i == 1 ? "音频管理" : i == 3 ? "本地备份" : "系统与资源";
                var caption = Text(groupTitle, 11, "SidebarMuted");
                caption.Margin = new Thickness(12, 14, 0, 5);
                nav.Children.Add(caption);
            }

            int pageTarget = i;
            var button = new Button {
                Tag = i,
                Margin = new Thickness(0, 1, 0, 1)
            };
            button.SetResourceReference(FrameworkElement.StyleProperty, "NavBtn");
            button.Click += (s, e) => Run(() => Go(pageTarget));

            var dock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

            var pill = new Border {
                Width = 3,
                Height = 18,
                CornerRadius = new CornerRadius(1.5),
                Margin = new Thickness(0, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            pill.SetResourceReference(Border.BackgroundProperty, "Highlight");
            DockPanel.SetDock(pill, Dock.Left);
            dock.Children.Add(pill);

            var chevron = new TextBlock {
                Text = "\uE76C",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 10,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 1, 2, 0),
                Visibility = Visibility.Collapsed
            };
            DockPanel.SetDock(chevron, Dock.Right);
            dock.Children.Add(chevron);

            var inner = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var ico = Icon(icons[i], "SidebarText", 15);
            ico.Width = 22;
            ico.Margin = new Thickness(0, 1, 8, 0);
            var lbl = Text(titles[i], 13, "SidebarText");
            inner.Children.Add(ico);
            inner.Children.Add(lbl);
            dock.Children.Add(inner);

            button.Content = dock;
            nav.Children.Add(button);
            navEntries.Add(new NavEntry {
                Index = i,
                Button = button,
                Pill = pill,
                Icon = ico,
                Label = lbl,
                Chevron = chevron
            });
        }
    }

    internal void SetTheme(bool dark, bool animate = true) {
        IsDark = dark;
        Theme.Apply(Win.Resources, dark, animate);
        UpdateThemeToggleUi();
        Theme.SavePreference(DataDir, dark);
    }

    void UpdateThemeToggleUi() {
        var lightBtn = Get<Button>("ThemeLightBtn");
        var darkBtn = Get<Button>("ThemeDarkBtn");
        ApplyThemeToggleButton(lightBtn, !IsDark);
        ApplyThemeToggleButton(darkBtn, IsDark);
    }

    void ApplyThemeToggleButton(Button btn, bool active) {
        if (btn == null) return;
        if (active) {
            btn.SetResourceReference(Control.BackgroundProperty, "Surface");
            btn.SetResourceReference(Control.BorderBrushProperty, "Divider");
            btn.SetResourceReference(Control.ForegroundProperty, "Brand");
        } else {
            btn.Background = Brushes.Transparent;
            btn.BorderBrush = Brushes.Transparent;
            btn.SetResourceReference(Control.ForegroundProperty, "TextSecondary");
        }
    }

    internal void UpdateResponsiveLayout() {
        if (Win == null) return;
        double w = Win.ActualWidth > 0 ? Win.ActualWidth : Win.Width;

        var sidebarCol = Get<ColumnDefinition>("SidebarCol");
        if (sidebarCol != null) {
            sidebarCol.Width = new GridLength(w < 1100 ? 192 : 224);
        }

        var sideCard = Get<Border>("SideCard");
        var sideCol = Get<ColumnDefinition>("SideCol");
        var sideRow = Get<RowDefinition>("SideRow");
        if (sideCard == null || sideCol == null || sideRow == null) return;

        if (!sideWanted) {
            sideCard.Visibility = Visibility.Collapsed;
            sideCol.Width = new GridLength(0);
            sideRow.Height = new GridLength(0);
            return;
        }

        sideCard.Visibility = Visibility.Visible;
        if (w < 960) {
            Grid.SetRow(sideCard, 1);
            Grid.SetColumn(sideCard, 0);
            sideCard.Margin = new Thickness(0, 12, 0, 0);
            sideCard.MaxHeight = 220;
            sideCol.Width = new GridLength(0);
            sideRow.Height = GridLength.Auto;
        } else {
            Grid.SetRow(sideCard, 0);
            Grid.SetColumn(sideCard, 1);
            sideCard.Margin = new Thickness(14, 0, 0, 0);
            sideCard.MaxHeight = Double.PositiveInfinity;
            sideCol.Width = new GridLength(w < 1100 ? 236 : 284);
            sideRow.Height = new GridLength(0);
        }
    }

    internal void UpdateLineNumbers() {
        var ln = Txt("LineNumbers");
        if (ln == null || Edit == null) return;
        string text = Edit.Text ?? "";
        int lines = 1;
        for (int i = 0; i < text.Length; i++) {
            if (text[i] == '\n') lines++;
        }
        var sb = new StringBuilder(lines * 4);
        for (int i = 1; i <= lines; i++) {
            if (i > 1) sb.Append('\n');
            sb.Append(i);
        }
        ln.Text = sb.ToString();
    }

    // Shared UI lookup and resource-binding helpers
    internal T Get<T>(string s) where T : class {
        return Win.FindName(s) as T;
    }

    internal TextBlock Txt(string name) {
        return Get<TextBlock>(name);
    }

    internal Panel PanelOf(string s) {
        return Get<Panel>(s);
    }

    internal static Brush ColorOf(string color) {
        return (Brush)new BrushConverter().ConvertFrom(color);
    }

    internal void BindFg(TextBlock tb, string brushKey) {
        if (tb == null || String.IsNullOrEmpty(brushKey)) return;
        if (brushKey.StartsWith("#", StringComparison.Ordinal) || !Theme.Light.ContainsKey(brushKey)) {
            tb.Foreground = ColorOf(brushKey);
        } else {
            tb.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        }
    }

    internal void BindBg(Control c, string brushKey) {
        if (c == null || String.IsNullOrEmpty(brushKey)) return;
        if (brushKey.StartsWith("#", StringComparison.Ordinal) || !Theme.Light.ContainsKey(brushKey)) {
            c.Background = ColorOf(brushKey);
        } else {
            c.SetResourceReference(Control.BackgroundProperty, brushKey);
        }
    }

    internal void BindBg(Border b, string brushKey) {
        if (b == null || String.IsNullOrEmpty(brushKey)) return;
        if (brushKey.StartsWith("#", StringComparison.Ordinal) || !Theme.Light.ContainsKey(brushKey)) {
            b.Background = ColorOf(brushKey);
        } else {
            b.SetResourceReference(Border.BackgroundProperty, brushKey);
        }
    }

    internal TextBlock Text(string s, int size, string brushKey, bool bold = false) {
        var tb = new TextBlock {
            Text = s,
            FontSize = size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center
        };
        BindFg(tb, brushKey);
        return tb;
    }

    internal TextBlock Icon(string glyph, string brushKey, int size = 16) {
        var tb = Text(glyph, size, brushKey);
        tb.FontFamily = new FontFamily("Segoe MDL2 Assets");
        return tb;
    }

    static object BuildButtonContent(string title, string glyph) {
        if (String.IsNullOrEmpty(glyph)) return title;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var ico = new TextBlock {
            Text = glyph,
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = String.IsNullOrEmpty(title) ? new Thickness(0) : new Thickness(0, 1, 6, 0)
        };
        sp.Children.Add(ico);
        if (!String.IsNullOrEmpty(title)) {
            sp.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        }
        return sp;
    }

    internal Button Btn(string title, Action action, bool primary = false, string glyph = null) {
        var b = new Button {
            Content = BuildButtonContent(title, glyph),
            VerticalAlignment = VerticalAlignment.Center
        };
        b.SetResourceReference(FrameworkElement.StyleProperty, primary ? "PrimaryBtn" : "SecondaryBtn");
        if (action != null) {
            b.Click += (s, e) => Run(action);
        }
        return b;
    }

    internal Button SegBtn(string title, Action action, bool active) {
        var b = new Button {
            Content = title,
            VerticalAlignment = VerticalAlignment.Center
        };
        b.SetResourceReference(FrameworkElement.StyleProperty, "SegBtn");
        SetSegActive(b, active);
        if (action != null) {
            b.Click += (s, e) => Run(action);
        }
        return b;
    }

    internal void SetSegActive(Button b, bool active) {
        if (b == null) return;
        if (active) {
            b.SetResourceReference(Control.BackgroundProperty, "Surface");
            b.SetResourceReference(Control.BorderBrushProperty, "Divider");
            b.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
            b.FontWeight = FontWeights.SemiBold;
        } else {
            b.Background = Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent;
            b.SetResourceReference(Control.ForegroundProperty, "TextSecondary");
            b.FontWeight = FontWeights.Normal;
        }
    }

    internal Border Badge(string text, string bgKey, string fgKey, bool withDot = false) {
        var pill = new Border {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3, 8, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        BindBg(pill, bgKey);
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (withDot) {
            var dot = new Ellipse {
                Width = 6,
                Height = 6,
                Margin = new Thickness(0, 1, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!String.IsNullOrEmpty(fgKey) && Theme.Light.ContainsKey(fgKey)) {
                dot.SetResourceReference(Shape.FillProperty, fgKey);
            } else if (!String.IsNullOrEmpty(fgKey)) {
                dot.Fill = ColorOf(fgKey);
            }
            sp.Children.Add(dot);
        }
        sp.Children.Add(Text(text, 12, fgKey));
        pill.Child = sp;
        return pill;
    }

    internal void SetBanner(string text, bool warning = true) {
        var banner = Get<Border>("Banner");
        var icon = Txt("BannerIcon");
        var body = Txt("BannerText");
        if (banner == null || body == null) return;
        if (String.IsNullOrEmpty(text)) {
            ClearBanner();
            return;
        }
        banner.SetResourceReference(FrameworkElement.StyleProperty, warning ? "BannerWarning" : "BannerInfo");
        if (icon != null) {
            icon.Text = warning ? "\uE7BA" : "\uE946";
            BindFg(icon, warning ? "Warning" : "Brand");
        }
        body.Text = text;
        BindFg(body, warning ? "Warning" : "Brand");
        banner.Visibility = Visibility.Visible;
    }

    internal void ClearBanner() {
        var banner = Get<Border>("Banner");
        if (banner != null) banner.Visibility = Visibility.Collapsed;
    }

    internal void SetSideVisible(bool visible) {
        sideWanted = visible;
        UpdateResponsiveLayout();
    }

    internal void SetActionHint(string text, bool warning = false) {
        var hint = Txt("ActionHint");
        var icon = Txt("ActionHintIcon");
        if (hint == null) return;
        hint.Text = text ?? "";
        BindFg(hint, warning ? "Warning" : "TextSecondary");
        if (icon != null) {
            if (!String.IsNullOrEmpty(text) && warning) {
                icon.Text = "\uE7BA";
                BindFg(icon, "Warning");
                icon.Visibility = Visibility.Visible;
            } else {
                icon.Visibility = Visibility.Collapsed;
            }
        }
    }

    internal void SetTableFoot(string left, string right = "") {
        var l = Txt("TableFootLeft");
        var r = Txt("TableFootRight");
        if (l != null) l.Text = left ?? "";
        if (r != null) r.Text = right ?? "";
    }

    internal void Tool(string label, Action a, bool primary = false, string glyph = null) {
        PanelOf("Toolbar").Children.Add(Btn(label, a, primary, glyph));
    }

    internal void ToolRight(string label, Action a, bool primary = false, string glyph = null) {
        var b = Btn(label, a, primary, glyph);
        b.Margin = new Thickness(8, 0, 0, 0);
        PanelOf("ToolbarRight").Children.Add(b);
    }

    internal void Do(string label, Action a, bool primary = false, string glyph = null) {
        PanelOf("Actions").Children.Add(Btn(label, a, primary, glyph));
    }

    internal void ShowCustomView() {
        Get<Grid>("Detail").Visibility = Visibility.Collapsed;
        Get<ScrollViewer>("HomeScroll").Visibility = Visibility.Collapsed;
        Get<ScrollViewer>("UtilityScroll").Visibility = Visibility.Collapsed;
        var customScroll = Get<ScrollViewer>("CustomScroll");
        if (customScroll != null) {
            PanelOf("CustomPage").Children.Clear();
            customScroll.Visibility = Visibility.Visible;
            customScroll.ScrollToTop();
        }
    }

    internal void Toast(string message) {
        if (String.IsNullOrEmpty(message)) return;
        var host = Get<Border>("ToastHost");
        var txt = Txt("ToastText");
        if (host == null || txt == null) return;
        toastGen++;
        txt.Text = message;
        host.Visibility = Visibility.Visible;
        Motion.FadeSlideIn(host, 0.0, 10, Win.IsVisible ? 220 : 0);

        if (toastTimer == null) {
            toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2800) };
            toastTimer.Tick += (s, e) => {
                toastTimer.Stop();
                int current = toastGen;
                Motion.FadeOut(host, 180, () => { if (current == toastGen) host.Visibility = Visibility.Collapsed; });
            };
        }
        toastTimer.Stop();
        toastTimer.Start();
    }

    internal void Say(string s) {
        var st = Txt("Status");
        if (st != null) {
            st.Text = s;
            st.ToolTip = s;
        }
    }

    internal void Error(Exception ex) {
        Say("操作未完成");
        string msg = ex is UnauthorizedAccessException
            ? "访问被拒绝。请检查文件权限，必要时以管理员身份重新打开。\n" + ex.Message
            : ex.Message;
        Motion.ShowNotice(Win, "操作未完成", msg, true);
    }

    internal void Notice(string s) {
        Motion.ShowNotice(Win, "声熠工具箱", s, false);
    }

    internal bool Confirm(string s, string confirmText = "确定", string cancelText = "取消") {
        return Motion.ShowConfirm(Win, "确认操作", s, confirmText, cancelText, true);
    }

    internal void Run(Action a) {
        try {
            a();
        } catch (Exception ex) {
            Error(ex);
        }
    }

    internal bool Leave() {
        if (download != null) {
            Say("下载中，请等待或取消下载再离开。");
            return false;
        }
        return !dirty || Confirm("放弃尚未保存的 Hosts 改动？", "放弃改动", "继续编辑");
    }

    internal void ResetRowsToTable(string[] headers, double[] widths, bool withCheckBox = false, bool plainTypeColumn = false) {
        var gv = new GridView { AllowsColumnReorder = false };
        if (withCheckBox) {
            var hdrCheck = new CheckBox {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "全选 / 取消全选"
            };
            hdrCheck.Click += (s, e) => {
                if (hdrCheck.IsChecked == true) Rows.SelectAll();
                else Rows.UnselectAll();
            };
            gv.Columns.Add(new GridViewColumn {
                Header = hdrCheck,
                Width = 40,
                CellTemplate = TplCheckBox
            });
        }

        DataTemplate[] templates = {
            TplName,
            plainTypeColumn ? TplTypePlain : TplTypePill,
            TplStatePill,
            TplLocation
        };

        int count = headers != null ? headers.Length : 0;
        for (int i = 0; i < count; i++) {
            double colW = widths != null && i < widths.Length ? widths[i] : 140;
            var col = new GridViewColumn {
                Header = headers[i],
                Width = colW
            };
            if (i < templates.Length) {
                col.CellTemplate = templates[i];
            }
            gv.Columns.Add(col);
        }
        Rows.ItemTemplate = null;
        Rows.View = gv;
    }

    internal void SetSideCard(
        string heading,
        string title,
        string subtitle,
        string iconGlyph,
        List<KeyValuePair<string, string>> kvPairs,
        string pathBox,
        UIElement[] buttons,
        string footerNote = null) {
        var panel = PanelOf("SidePanel");
        if (panel == null) return;
        panel.Children.Clear();
        var info = Txt("Info");
        if (info != null) info.Text = "";

        if (!String.IsNullOrEmpty(heading)) {
            var h = Text(heading, 14, "TextPrimary", true);
            h.Margin = new Thickness(0, 0, 0, 12);
            panel.Children.Add(h);
        }

        if (!String.IsNullOrEmpty(title) || !String.IsNullOrEmpty(iconGlyph)) {
            var headerRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 12) };
            if (!String.IsNullOrEmpty(iconGlyph)) {
                var badge = new Border {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(0, 0, 11, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                BindBg(badge, "BrandSoft");
                var ico = Icon(iconGlyph, "Brand", 16);
                ico.HorizontalAlignment = HorizontalAlignment.Center;
                badge.Child = ico;
                DockPanel.SetDock(badge, Dock.Left);
                headerRow.Children.Add(badge);
            }
            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (!String.IsNullOrEmpty(title)) {
                var t = Text(title, 14, "TextPrimary", true);
                t.TextWrapping = TextWrapping.Wrap;
                titleStack.Children.Add(t);
            }
            if (!String.IsNullOrEmpty(subtitle)) {
                var st = Text(subtitle, 12, "TextSecondary");
                st.Margin = new Thickness(0, 2, 0, 0);
                st.TextWrapping = TextWrapping.Wrap;
                titleStack.Children.Add(st);
            }
            headerRow.Children.Add(titleStack);
            panel.Children.Add(headerRow);
        }

        if (kvPairs != null && kvPairs.Count > 0) {
            for (int i = 0; i < kvPairs.Count; i++) {
                var kv = kvPairs[i];
                var row = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 4, 0, 4) };
                var k = Text(kv.Key, 12, "TextSecondary");
                k.MinWidth = 66;
                k.Margin = new Thickness(0, 0, 8, 0);
                DockPanel.SetDock(k, Dock.Left);
                row.Children.Add(k);
                var v = Text(kv.Value, 12, "TextPrimary", true);
                v.TextWrapping = TextWrapping.Wrap;
                row.Children.Add(v);
                panel.Children.Add(row);
            }
        }

        if (!String.IsNullOrEmpty(pathBox)) {
            var box = new Border { Margin = new Thickness(0, 10, 0, 10), Padding = new Thickness(10, 8, 10, 8) };
            box.SetResourceReference(FrameworkElement.StyleProperty, "SubtleCard");
            var pt = Text(pathBox, 11, "TextSecondary");
            pt.FontFamily = new FontFamily("Consolas, Microsoft YaHei UI");
            pt.TextWrapping = TextWrapping.Wrap;
            pt.ToolTip = pathBox;
            box.Child = pt;
            panel.Children.Add(box);
        }

        if (buttons != null && buttons.Length > 0) {
            var btnWrap = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            for (int i = 0; i < buttons.Length; i++) {
                var el = buttons[i];
                if (el == null) continue;
                var fe = el as FrameworkElement;
                if (fe != null) {
                    fe.HorizontalAlignment = HorizontalAlignment.Stretch;
                    fe.Margin = new Thickness(0, 0, 0, 8);
                }
                var btn = el as Button;
                if (btn != null) {
                    btn.HorizontalContentAlignment = HorizontalAlignment.Left;
                    btn.Padding = new Thickness(12, 8, 12, 8);
                }
                btnWrap.Children.Add(el);
            }
            panel.Children.Add(btnWrap);
        }

        if (!String.IsNullOrEmpty(footerNote)) {
            var note = Text(footerNote, 11, "TextSecondary");
            note.TextWrapping = TextWrapping.Wrap;
            note.LineHeight = 18;
            note.Margin = new Thickness(0, 6, 0, 0);
            panel.Children.Add(note);
        }

        SetSideVisible(true);
    }

    internal void Go(int n) {
        if (!Leave()) return;
        dirty = false;
        page = n;
        generation++;
        detailBuilder = null;

        for (int i = 0; i < navEntries.Count; i++) {
            var entry = navEntries[i];
            bool selected = entry.Index == n;
            if (selected) {
                entry.Button.SetResourceReference(Control.BackgroundProperty, "SidebarSelected");
                entry.Pill.Visibility = Visibility.Visible;
                entry.Chevron.Visibility = Visibility.Visible;
                entry.Icon.Foreground = Brushes.White;
                entry.Label.Foreground = Brushes.White;
                entry.Label.FontWeight = FontWeights.SemiBold;
            } else {
                entry.Button.Background = Brushes.Transparent;
                entry.Pill.Visibility = Visibility.Collapsed;
                entry.Chevron.Visibility = Visibility.Collapsed;
                entry.Icon.SetResourceReference(TextBlock.ForegroundProperty, "SidebarText");
                entry.Label.SetResourceReference(TextBlock.ForegroundProperty, "SidebarText");
                entry.Label.FontWeight = FontWeights.Normal;
            }
        }

        Txt("Heading").Text = titles[n];
        Txt("Breadcrumb").Text = titles[n];
        Txt("Sub").Text = subs[n];
        Txt("Sub").Visibility = Visibility.Collapsed;

        var scope = Txt("PageScopeLabel");
        if (scope != null) scope.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;

        var homeScroll = Get<ScrollViewer>("HomeScroll");
        var utilScroll = Get<ScrollViewer>("UtilityScroll");
        var customScroll = Get<ScrollViewer>("CustomScroll");
        var detail = Get<Grid>("Detail");

        homeScroll.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
        utilScroll.Visibility = n == 7 ? Visibility.Visible : Visibility.Collapsed;
        customScroll.Visibility = Visibility.Collapsed;
        detail.Visibility = (n == 0 || n == 7) ? Visibility.Collapsed : Visibility.Visible;

        ClearBanner();
        PanelOf("Toolbar").Children.Clear();
        PanelOf("ToolbarRight").Children.Clear();
        PanelOf("Actions").Children.Clear();
        PanelOf("SidePanel").Children.Clear();
        Get<Border>("ActionBar").Visibility = Visibility.Visible;
        SetActionHint("");
        SetTableFoot("", "");

        Get<Grid>("EditorHost").Visibility = n == 5 ? Visibility.Visible : Visibility.Collapsed;
        Rows.Visibility = n == 5 ? Visibility.Collapsed : Visibility.Visible;
        Get<Border>("TableFoot").Visibility = n == 5 ? Visibility.Collapsed : Visibility.Visible;

        Rows.ItemsSource = null;
        Rows.SelectionMode = n == 1 ? SelectionMode.Extended : SelectionMode.Single;
        Txt("Empty").Text = "";
        Txt("Info").Text = "";
        SetSideVisible(n != 0 && n != 7);
        Say("就绪");

        if (n != 0 && n != 7 && n != 5) {
            ResetRowsToTable(
                new[] { "名称", "类型", "状态", "位置" },
                new double[] { 212, 96, 110, 260 },
                false);
        }

        if (n == 0) Home();
        else if (n == 1) PluginPage();
        else if (n == 2) ScanResetPage();
        else if (n == 3) PlayerBackupPage();
        else if (n == 4) BackupHistoryPage();
        else if (n == 5) HostsPage();
        else if (n == 6) HostNetworkPage();
        else if (n == 7) SystemPage();
        else if (n == 8) ResourcesPage();
        else if (n == 9) AudioPage();
        else if (n == 10) CleanupPage();

        if (detail.Visibility == Visibility.Visible) {
            bool hasActions = PanelOf("Actions").Children.Count > 0 || !String.IsNullOrEmpty(Txt("ActionHint").Text);
            Get<Border>("ActionBar").Visibility = hasActions ? Visibility.Visible : Visibility.Collapsed;
        }

        UIElement activeView = n == 0
            ? (UIElement)homeScroll
            : n == 7
                ? (UIElement)utilScroll
                : customScroll.Visibility == Visibility.Visible
                    ? (UIElement)customScroll
                    : (UIElement)detail;
        Motion.FadeSlideIn(activeView, 0.25, 6, Win.IsVisible ? 230 : 0);
    }

    internal void ShowInfo() {
        var item = Rows.SelectedItem as Item;
        if (detailBuilder != null) {
            detailBuilder(item);
            return;
        }
        if (page == 9 && item != null) {
            Txt("Info").Text = item.Name + "  ·  " + item.Location;
            Txt("Info").ToolTip = Txt("Info").Text;
            return;
        }
        if (page == 8 && item != null) {
            Txt("Info").Text = item.Location;
            Txt("Info").ToolTip = item.Location;
            return;
        }
        string value = item == null ? "请选择一行查看详情" : item.Location;
        if (item != null && item.Paths != null) {
            value += "\n" + (item.Paths.Length > 0 ? String.Join("  ·  ", item.Paths.Select(Path.GetFileName)) : "无匹配文件");
        }
        if (page == 1 && Rows.SelectedItems.Count > 1) {
            value = "已选择 " + Rows.SelectedItems.Count + " 项，停用和恢复仅作用于选中项。";
        }
        Txt("Info").Text = value;
        Txt("Info").ToolTip = value;
    }

    internal void Fill(List<Item> list, string empty) {
        Rows.ItemsSource = list;
        Txt("Empty").Text = list.Count == 0 ? empty : "";
        SetTableFoot("共 " + list.Count + " 项", "");
        ShowInfo();
    }

    internal Item Selected() {
        var x = Rows.SelectedItem as Item;
        if (x == null) throw new IOException("请先选中要操作的一项。");
        return x;
    }

    internal void OpenFolder() {
        var r = Selected();
        string dir = r.Location;
        if (!Directory.Exists(dir) && !File.Exists(dir)) throw new IOException("路径不存在，请刷新后重试。");
        Process.Start(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            (page == 1 ? "/select," : "") + "\"" + dir + "\"");
    }

    internal void ConfigAction(int n) {
        var row = Selected();
        if (row.Paths == null || row.Paths.Length == 0) throw new IOException("未找到匹配的配置文件，当前无需操作。");
        if (n == 4 && row.Key == "Hosts" && !admin) throw new IOException("请以管理员身份重开后恢复 Hosts。");
        C.CheckClosed(row.Key);
        string verb = n == 2 ? "备份并移出扫描记录" : n == 3 ? "备份配置" : "恢复配置";
        string tip = n == 2 ? "重启后请让宿主扫描插件。" : n == 3 ? "仅保存到本机。" : "同名配置将被替换，替换前会保存一份快照。";
        if (!Confirm(verb + "  ·  " + row.Name + "\n\n" + row.Location + "\n" +
            String.Join("\n", row.Paths.Select(Path.GetFileName)) + "\n\n" + tip)) return;
        if (n == 2) C.Reset(row);
        if (n == 3) C.Save(row.Key, row.Paths);
        if (n == 4) C.Restore(row);
        string doneMsg = row.Name + "   ·   " + verb + "成功" + (n == 2 ? "，请重新启动宿主并扫描。" : "");
        Go(4);
        Say(doneMsg);
        Toast(doneMsg);
    }
}
}
