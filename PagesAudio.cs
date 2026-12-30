using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using Path = System.IO.Path;

namespace Yuyin {
internal partial class App {
    Button pluginRescanBtn;
    TextBlock pluginSelCountText;
    Grid homeLowerGrid;
    Border homeLeftCard;
    StackPanel homeRightStack;

    void UpdateHomeResponsiveLayout(double w) {
        if (homeLowerGrid == null || homeLeftCard == null || homeRightStack == null) return;
        if (w < 1040) {
            homeLowerGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            homeLowerGrid.ColumnDefinitions[1].Width = new GridLength(0);
            Grid.SetRow(homeLeftCard, 0);
            Grid.SetColumn(homeLeftCard, 0);
            homeLeftCard.Margin = new Thickness(0, 0, 0, 14);
            Grid.SetRow(homeRightStack, 1);
            Grid.SetColumn(homeRightStack, 0);
        } else {
            homeLowerGrid.ColumnDefinitions[0].Width = new GridLength(1.06, GridUnitType.Star);
            homeLowerGrid.ColumnDefinitions[1].Width = new GridLength(1.0, GridUnitType.Star);
            Grid.SetRow(homeLeftCard, 0);
            Grid.SetColumn(homeLeftCard, 0);
            homeLeftCard.Margin = new Thickness(0, 0, 14, 0);
            Grid.SetRow(homeRightStack, 0);
            Grid.SetColumn(homeRightStack, 1);
        }
    }

    static readonly Style HeroCtaBtnStyle = (Style)XamlReader.Parse(
        "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"Button\">" +
        "<Setter Property=\"Cursor\" Value=\"Hand\"/>" +
        "<Setter Property=\"Background\" Value=\"{DynamicResource Highlight}\"/>" +
        "<Setter Property=\"Foreground\" Value=\"#103A34\"/>" +
        "<Setter Property=\"BorderThickness\" Value=\"0\"/>" +
        "<Setter Property=\"Padding\" Value=\"18,0\"/>" +
        "<Setter Property=\"Height\" Value=\"40\"/>" +
        "<Setter Property=\"FontSize\" Value=\"13\"/>" +
        "<Setter Property=\"FontWeight\" Value=\"Bold\"/>" +
        "<Setter Property=\"HorizontalContentAlignment\" Value=\"Center\"/>" +
        "<Setter Property=\"VerticalContentAlignment\" Value=\"Center\"/>" +
        "<Setter Property=\"RenderTransformOrigin\" Value=\"0.5,0.5\"/>" +
        "<Setter Property=\"RenderTransform\"><Setter.Value><ScaleTransform ScaleX=\"1\" ScaleY=\"1\"/></Setter.Value></Setter>" +
        "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"Button\">" +
        "<Border x:Name=\"bd\" Background=\"{TemplateBinding Background}\" Padding=\"{TemplateBinding Padding}\" CornerRadius=\"9\" SnapsToDevicePixels=\"True\">" +
        "<ContentPresenter HorizontalAlignment=\"{TemplateBinding HorizontalContentAlignment}\" VerticalAlignment=\"{TemplateBinding VerticalContentAlignment}\" RecognizesAccessKey=\"True\"/>" +
        "</Border>" +
        "<ControlTemplate.Triggers>" +
        "<Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"bd\" Property=\"Opacity\" Value=\"0.92\"/></Trigger>" +
        "<Trigger Property=\"IsPressed\" Value=\"True\"><Setter Property=\"RenderTransform\"><Setter.Value><ScaleTransform ScaleX=\"0.98\" ScaleY=\"0.98\"/></Setter.Value></Setter><Setter TargetName=\"bd\" Property=\"Opacity\" Value=\"0.85\"/></Trigger>" +
        "</ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");

    static readonly Style TileCardBtnStyle = (Style)XamlReader.Parse(
        "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"Button\">" +
        "<Setter Property=\"Cursor\" Value=\"Hand\"/>" +
        "<Setter Property=\"Background\" Value=\"{DynamicResource SurfaceSubtle}\"/>" +
        "<Setter Property=\"BorderBrush\" Value=\"{DynamicResource Divider}\"/>" +
        "<Setter Property=\"BorderThickness\" Value=\"1\"/>" +
        "<Setter Property=\"Foreground\" Value=\"{DynamicResource TextPrimary}\"/>" +
        "<Setter Property=\"Padding\" Value=\"12,11\"/>" +
        "<Setter Property=\"HorizontalContentAlignment\" Value=\"Stretch\"/>" +
        "<Setter Property=\"VerticalContentAlignment\" Value=\"Center\"/>" +
        "<Setter Property=\"RenderTransformOrigin\" Value=\"0.5,0.5\"/>" +
        "<Setter Property=\"RenderTransform\"><Setter.Value><ScaleTransform ScaleX=\"1\" ScaleY=\"1\"/></Setter.Value></Setter>" +
        "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"Button\">" +
        "<Border x:Name=\"bd\" Background=\"{TemplateBinding Background}\" BorderBrush=\"{TemplateBinding BorderBrush}\" BorderThickness=\"{TemplateBinding BorderThickness}\" Padding=\"{TemplateBinding Padding}\" CornerRadius=\"11\" SnapsToDevicePixels=\"True\">" +
        "<ContentPresenter HorizontalAlignment=\"{TemplateBinding HorizontalContentAlignment}\" VerticalAlignment=\"{TemplateBinding VerticalContentAlignment}\" RecognizesAccessKey=\"True\"/>" +
        "</Border>" +
        "<ControlTemplate.Triggers>" +
        "<Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"bd\" Property=\"Background\" Value=\"{DynamicResource SurfaceHover}\"/><Setter TargetName=\"bd\" Property=\"BorderBrush\" Value=\"{DynamicResource BrandBorder}\"/></Trigger>" +
        "<Trigger Property=\"IsPressed\" Value=\"True\"><Setter Property=\"RenderTransform\"><Setter.Value><ScaleTransform ScaleX=\"0.99\" ScaleY=\"0.99\"/></Setter.Value></Setter></Trigger>" +
        "</ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");

    static string HostShortTag(string key) {
        if (String.IsNullOrEmpty(key)) return "DAW";
        if (key.EndsWith("x86", StringComparison.Ordinal)) return key.Substring(0, key.Length - 3);
        return key;
    }

    static string BackupKindLabel(string key) {
        if (key == "Hosts") return "Hosts 配置";
        if (key == "QQMusic" || key == "cloudmusic" || key == "KuGou" || key == "WeSing") return "播放器配置";
        return "宿主扫描";
    }

    UIElement BuildSummaryCell(string glyph, string label, string countText, int targetPage) {
        var btn = new Button {
            Margin = new Thickness(0),
            Padding = new Thickness(14, 8, 14, 8),
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        btn.SetResourceReference(FrameworkElement.StyleProperty, "GhostBtn");
        btn.Click += (s, e) => Run(() => Go(targetPage));

        var dock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

        var val = Text(countText, 20, "TextPrimary", true);
        val.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
        val.FontWeight = FontWeights.Bold;
        val.Margin = new Thickness(10, 0, 0, 0);
        DockPanel.SetDock(val, Dock.Right);
        dock.Children.Add(val);

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icoBox = new Border {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        BindBg(icoBox, "BrandSoft");
        var ico = Icon(glyph, "Brand", 15);
        ico.HorizontalAlignment = HorizontalAlignment.Center;
        icoBox.Child = ico;
        left.Children.Add(icoBox);
        left.Children.Add(Text(label, 13, "TextSecondary"));
        dock.Children.Add(left);

        btn.Content = dock;
        return btn;
    }

    Button BuildToolTile(string glyph, string title, string subtitle, int targetPage) {
        var btn = new Button {
            Style = TileCardBtnStyle,
            Margin = new Thickness(0, 0, 10, 10)
        };
        btn.Click += (s, e) => Run(() => Go(targetPage));

        var dock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

        var chevron = Icon("\uE76C", "TextSecondary", 10);
        chevron.Margin = new Thickness(8, 1, 0, 0);
        DockPanel.SetDock(chevron, Dock.Right);
        dock.Children.Add(chevron);

        var icoBox = new Border {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Margin = new Thickness(0, 0, 11, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        BindBg(icoBox, "BrandSoft");
        var ico = Icon(glyph, "Brand", 15);
        ico.HorizontalAlignment = HorizontalAlignment.Center;
        icoBox.Child = ico;
        DockPanel.SetDock(icoBox, Dock.Left);
        dock.Children.Add(icoBox);

        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(Text(title, 13, "TextPrimary", true));
        var sub = Text(subtitle, 11, "TextSecondary");
        sub.Margin = new Thickness(0, 2, 0, 0);
        stack.Children.Add(sub);
        dock.Children.Add(stack);

        btn.Content = dock;
        return btn;
    }

    UIElement BuildHeroBanner() {
        var outer = new Border {
            CornerRadius = new CornerRadius(16),
            Margin = new Thickness(0, 0, 0, 14),
            ClipToBounds = true
        };
        outer.SetResourceReference(Border.BackgroundProperty, "HeroStart");

        var root = new Grid();

        // Dynamic HeroEnd gradient overlay driven by resource brush so theme switches animate smoothly.
        var endOverlay = new Border {
            CornerRadius = new CornerRadius(16),
            IsHitTestVisible = false,
            OpacityMask = new LinearGradientBrush(
                Color.FromArgb(0, 0, 0, 0),
                Color.FromArgb(255, 0, 0, 0),
                new Point(0.15, 0.5),
                new Point(1.0, 0.5))
        };
        endOverlay.SetResourceReference(Border.BackgroundProperty, "HeroEnd");
        root.Children.Add(endOverlay);

        // Subtle translucent decorative cards on the far right matching mockup silhouette.
        var decoCanvas = new Grid {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 24, 0),
            IsHitTestVisible = false
        };
        var decoBack = new Border {
            Width = 70,
            Height = 70,
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(16, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(28, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new TransformGroup {
                Children = new TransformCollection {
                    new RotateTransform(-12),
                    new TranslateTransform(18, 6)
                }
            }
        };
        var decoFront = new Border {
            Width = 70,
            Height = 70,
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(52, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(-10)
        };
        var decoIcon = new TextBlock {
            Text = "\uE81E",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 24,
            Foreground = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        decoFront.Child = decoIcon;
        decoCanvas.Children.Add(decoBack);
        decoCanvas.Children.Add(decoFront);
        root.Children.Add(decoCanvas);

        var contentGrid = new Grid { Margin = new Thickness(26, 22, 118, 22) };
        contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleStack = new StackPanel {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 22, 0)
        };
        var heading = new TextBlock {
            Text = "查找效果器",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White
        };
        var caption = new TextBlock {
            Text = "从本机插件目录快速定位",
            FontSize = 12,
            Foreground = ColorOf("#BCE0D4"),
            Margin = new Thickness(0, 4, 0, 0)
        };
        titleStack.Children.Add(heading);
        titleStack.Children.Add(caption);
        Grid.SetColumn(titleStack, 0);
        contentGrid.Children.Add(titleStack);

        var inputWrap = new Grid {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            MinWidth = 180,
            MaxWidth = 460,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var heroInput = new TextBox {
            Height = 40,
            MinHeight = 40,
            Padding = new Thickness(14, 0, 14, 0),
            FontSize = 13,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(Color.FromArgb(44, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            Foreground = Brushes.White,
            CaretBrush = Brushes.White,
            ToolTip = "输入插件名称或路径，按 Enter 查找"
        };
        var heroPlaceholder = new TextBlock {
            Text = "输入插件名称或路径",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromArgb(185, 214, 232, 227)),
            Margin = new Thickness(16, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        heroInput.TextChanged += (s, e) => {
            heroPlaceholder.Visibility = String.IsNullOrEmpty(heroInput.Text) ? Visibility.Visible : Visibility.Collapsed;
        };
        Action doHeroSearch = () => {
            pendingSearch = heroInput.Text.Trim();
            Go(1);
        };
        heroInput.KeyDown += (s, e) => {
            if (e.Key == Key.Enter) {
                e.Handled = true;
                Run(doHeroSearch);
            }
        };
        inputWrap.Children.Add(heroInput);
        inputWrap.Children.Add(heroPlaceholder);
        Grid.SetColumn(inputWrap, 1);
        contentGrid.Children.Add(inputWrap);

        var cta = new Button {
            Style = HeroCtaBtnStyle,
            Content = "查找插件  →",
            VerticalAlignment = VerticalAlignment.Center
        };
        cta.Click += (s, e) => Run(doHeroSearch);
        Grid.SetColumn(cta, 2);
        contentGrid.Children.Add(cta);

        root.Children.Add(contentGrid);
        outer.Child = root;
        return outer;
    }

    void Home() {
        var home = Get<Grid>("Home");
        home.Children.Clear();
        home.RowDefinitions.Clear();
        home.ColumnDefinitions.Clear();

        var versions = C.Profiles().Where(x => x.Key != "Scan").ToList();
        var musicList = C.Music();
        int musicReady = musicList.Count(r => r.Paths != null && r.Paths.Length > 0);
        var history = C.History();

        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

        // 1. Hero Search Banner
        root.Children.Add(BuildHeroBanner());

        // 2. Summary Strip Card
        var summaryCard = new Border {
            Padding = new Thickness(8, 10, 8, 10),
            Margin = new Thickness(0, 0, 0, 14)
        };
        summaryCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");

        var summaryGrid = new Grid();
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var m0 = BuildSummaryCell("\uE7F4", "宿主配置", versions.Count.ToString(), 2);
        Grid.SetColumn(m0, 0);
        summaryGrid.Children.Add(m0);

        var div1 = new Border { Width = 1, Margin = new Thickness(0, 4, 0, 4) };
        BindBg(div1, "Divider");
        Grid.SetColumn(div1, 1);
        summaryGrid.Children.Add(div1);

        var m1 = BuildSummaryCell("\uE768", "播放器配置", musicReady + " / 4", 3);
        Grid.SetColumn(m1, 2);
        summaryGrid.Children.Add(m1);

        var div2 = new Border { Width = 1, Margin = new Thickness(0, 4, 0, 4) };
        BindBg(div2, "Divider");
        Grid.SetColumn(div2, 3);
        summaryGrid.Children.Add(div2);

        var m2 = BuildSummaryCell("\uE81E", "本地备份", history.Count.ToString(), 4);
        Grid.SetColumn(m2, 4);
        summaryGrid.Children.Add(m2);

        summaryCard.Child = summaryGrid;
        root.Children.Add(summaryCard);

        // 3. Responsive Two-Column Lower Grid
        var lower = new Grid();
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.06, GridUnitType.Star) });
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
        lower.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        lower.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Left Column: Common Tools + System Tools
        var leftCard = new Border {
            Margin = new Thickness(0, 0, 14, 0),
            Padding = new Thickness(18, 16, 18, 16)
        };
        leftCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var leftStack = new StackPanel();

        var commonTitle = Text("常用工具", 15, "TextPrimary", true);
        commonTitle.Margin = new Thickness(0, 0, 0, 12);
        leftStack.Children.Add(commonTitle);

        var toolGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -10, 0) };
        toolGrid.Children.Add(BuildToolTile("\uE72C", "扫描重置", "备份扫描记录", 2));
        toolGrid.Children.Add(BuildToolTile("\uE74D", "插件清理", "配置隔离与恢复", 10));
        toolGrid.Children.Add(BuildToolTile("\uE8B7", "播放器备份", "保存应用设置", 3));
        toolGrid.Children.Add(BuildToolTile("\uE767", "系统通道", "设备音量快照", 9));
        leftStack.Children.Add(toolGrid);

        var sysTitle = Text("系统工具", 14, "TextPrimary", true);
        sysTitle.Margin = new Thickness(0, 8, 0, 10);
        leftStack.Children.Add(sysTitle);

        var sysRow = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -8, 10) };
        Action<string, string, int> addSysBtn = (label, glyph, target) => {
            var b = Btn(label, () => Go(target), false, glyph);
            b.SetResourceReference(FrameworkElement.StyleProperty, "SubtleBtn");
            b.Margin = new Thickness(0, 0, 8, 0);
            b.Padding = new Thickness(6, 7, 6, 7);
            b.FontSize = 12;
            sysRow.Children.Add(b);
        };
        addSysBtn("Hosts 编辑", "\uE70F", 5);
        addSysBtn("宿主网络", "\uE968", 6);
        addSysBtn("资源中心", "\uE896", 8);
        leftStack.Children.Add(sysRow);

        var sysBottom = new Button {
            Style = TileCardBtnStyle,
            Margin = new Thickness(0, 2, 0, 0),
            Padding = new Thickness(12, 10, 12, 10)
        };
        sysBottom.Click += (s, e) => Run(() => Go(7));
        var sysBottomDock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

        var openHint = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 2, 0) };
        var openChev = Icon("\uE76C", "TextSecondary", 10);
        openChev.Margin = new Thickness(0, 1, 5, 0);
        openHint.Children.Add(openChev);
        openHint.Children.Add(Text("打开", 12, "TextSecondary"));
        DockPanel.SetDock(openHint, Dock.Right);
        sysBottomDock.Children.Add(openHint);

        var sysIcoBox = new Border {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Margin = new Thickness(0, 0, 11, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        BindBg(sysIcoBox, "BrandSoft");
        var sysIco = Icon("\uE713", "Brand", 15);
        sysIco.HorizontalAlignment = HorizontalAlignment.Center;
        sysIcoBox.Child = sysIco;
        DockPanel.SetDock(sysIcoBox, Dock.Left);
        sysBottomDock.Children.Add(sysIcoBox);

        var sysBottomText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sysBottomText.Children.Add(Text("系统工具", 13, "TextPrimary", true));
        var sysBottomSub = Text("声音、性能、网络与常用目录", 11, "TextSecondary");
        sysBottomSub.Margin = new Thickness(0, 2, 0, 0);
        sysBottomText.Children.Add(sysBottomSub);
        sysBottomDock.Children.Add(sysBottomText);

        sysBottom.Content = sysBottomDock;
        leftStack.Children.Add(sysBottom);

        leftCard.Child = leftStack;
        Grid.SetColumn(leftCard, 0);
        lower.Children.Add(leftCard);

        // Right Column: Detected Hosts + Recent Backups
        var rightStack = new StackPanel();

        // Card 1: 本机宿主
        var hostCard = new Border {
            Margin = new Thickness(0, 0, 0, 14),
            Padding = new Thickness(18, 16, 18, 14)
        };
        hostCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var hostPanel = new StackPanel();

        var hostHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var hostCount = Text(versions.Count + " 个版本", 12, "TextSecondary");
        DockPanel.SetDock(hostCount, Dock.Right);
        hostHeader.Children.Add(hostCount);
        hostHeader.Children.Add(Text("本机宿主", 15, "TextPrimary", true));
        hostPanel.Children.Add(hostHeader);

        if (versions.Count == 0) {
            var emptyHost = Text("未检测到支持的宿主配置", 12, "TextSecondary");
            emptyHost.Margin = new Thickness(0, 12, 0, 10);
            hostPanel.Children.Add(emptyHost);
        } else {
            int maxHosts = Math.Min(4, versions.Count);
            for (int i = 0; i < maxHosts; i++) {
                var v = versions[i];
                var rowBorder = new Border {
                    Padding = new Thickness(0, 9, 0, 9),
                    BorderThickness = i < maxHosts - 1 ? new Thickness(0, 0, 0, 1) : new Thickness(0)
                };
                rowBorder.SetResourceReference(Border.BorderBrushProperty, "Divider");

                var rowDock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

                var rightOps = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                rightOps.Children.Add(Badge("已检测", "BrandSoft", "Brand", true));
                var resetBtn = Btn("重置扫描", () => Go(2), false, "\uE72C");
                resetBtn.SetResourceReference(FrameworkElement.StyleProperty, "GhostBtn");
                resetBtn.FontSize = 12;
                resetBtn.Padding = new Thickness(8, 4, 8, 4);
                resetBtn.Margin = new Thickness(6, 0, 0, 0);
                rightOps.Children.Add(resetBtn);
                DockPanel.SetDock(rightOps, Dock.Right);
                rowDock.Children.Add(rightOps);

                var leftInfo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var tagBox = new Border {
                    MinWidth = 34,
                    Height = 26,
                    Padding = new Thickness(6, 0, 6, 0),
                    CornerRadius = new CornerRadius(7),
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                BindBg(tagBox, "BrandSoft");
                var tagTxt = Text(HostShortTag(v.Key), 11, "Brand", true);
                tagTxt.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
                tagTxt.HorizontalAlignment = HorizontalAlignment.Center;
                tagBox.Child = tagTxt;
                leftInfo.Children.Add(tagBox);

                var nameTxt = Text(v.Name, 13, "TextPrimary", true);
                nameTxt.TextTrimming = TextTrimming.CharacterEllipsis;
                leftInfo.Children.Add(nameTxt);
                rowDock.Children.Add(leftInfo);

                rowBorder.Child = rowDock;
                hostPanel.Children.Add(rowBorder);
            }
        }
        hostCard.Child = hostPanel;
        rightStack.Children.Add(hostCard);

        // Card 2: 最近备份
        var backupCard = new Border { Padding = new Thickness(18, 16, 18, 14) };
        backupCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var backupPanel = new StackPanel();

        var backupHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var allLink = new Button {
            Content = "全部记录 →",
            FontSize = 12,
            Padding = new Thickness(6, 3, 6, 3),
            Margin = new Thickness(0)
        };
        allLink.SetResourceReference(FrameworkElement.StyleProperty, "GhostBtn");
        allLink.SetResourceReference(Control.ForegroundProperty, "Brand");
        allLink.Click += (s, e) => Run(() => Go(4));
        DockPanel.SetDock(allLink, Dock.Right);
        backupHeader.Children.Add(allLink);
        backupHeader.Children.Add(Text("最近备份", 15, "TextPrimary", true));
        backupPanel.Children.Add(backupHeader);

        if (history.Count == 0) {
            var emptyBak = Text("暂无备份，完成首次备份后会在这里显示", 12, "TextSecondary");
            emptyBak.Margin = new Thickness(0, 10, 0, 10);
            backupPanel.Children.Add(emptyBak);
        } else {
            int maxBak = Math.Min(3, history.Count);
            for (int i = 0; i < maxBak; i++) {
                var h = history[i];
                var rowWrap = new Border {
                    BorderThickness = i < maxBak - 1 ? new Thickness(0, 0, 0, 1) : new Thickness(0),
                    Padding = new Thickness(0, 2, 0, 2)
                };
                rowWrap.SetResourceReference(Border.BorderBrushProperty, "Divider");

                var rowBtn = new Button {
                    Margin = new Thickness(0),
                    Padding = new Thickness(6, 7, 6, 7),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch
                };
                rowBtn.SetResourceReference(FrameworkElement.StyleProperty, "GhostBtn");
                rowBtn.Click += (s, e) => Run(() => Go(4));

                var rowDock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };
                var chev = Icon("\uE76C", "TextSecondary", 10);
                chev.Margin = new Thickness(8, 1, 0, 0);
                DockPanel.SetDock(chev, Dock.Right);
                rowDock.Children.Add(chev);

                var clk = Icon("\uE81C", "TextSecondary", 14);
                clk.Margin = new Thickness(0, 1, 10, 0);
                DockPanel.SetDock(clk, Dock.Left);
                rowDock.Children.Add(clk);

                var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                infoStack.Children.Add(Text(h.Name, 13, "TextPrimary", true));
                var meta = Text(BackupKindLabel(h.Key) + " · " + h.Type + " " + h.State, 11, "TextSecondary");
                meta.Margin = new Thickness(0, 2, 0, 0);
                infoStack.Children.Add(meta);
                rowDock.Children.Add(infoStack);

                rowBtn.Content = rowDock;
                rowWrap.Child = rowBtn;
                backupPanel.Children.Add(rowWrap);
            }
        }
        backupCard.Child = backupPanel;
        rightStack.Children.Add(backupCard);

        Grid.SetColumn(rightStack, 1);
        lower.Children.Add(rightStack);

        homeLowerGrid = lower;
        homeLeftCard = leftCard;
        homeRightStack = rightStack;
        UpdateHomeResponsiveLayout(Win.ActualWidth > 0 ? Win.ActualWidth : Win.Width);

        root.Children.Add(lower);
        home.Children.Add(root);

        Txt("Sub").Text = Branding("# 欢迎=", subs[0]);
        Say(Branding("# 公告=", "本地运行   ·   无后台服务   ·   可在资源中心管理下载和个人链接"));
    }

    void PluginPage() {
        ResetRowsToTable(
            new[] { "名称", "格式", "状态", "位置" },
            new double[] { 195, 92, 98, 270 },
            true,
            false);
        Rows.SelectionMode = SelectionMode.Extended;

        // Search input with visual placeholder so search.Text remains empty when no query is entered.
        var searchWrap = new Grid {
            Width = 210,
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        search = new TextBox {
            MinHeight = 34,
            Padding = new Thickness(30, 6, 10, 6),
            ToolTip = "按名称或路径筛选",
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var searchIcon = Icon("\uE721", "TextSecondary", 12);
        searchIcon.HorizontalAlignment = HorizontalAlignment.Left;
        searchIcon.Margin = new Thickness(10, 1, 0, 0);
        searchIcon.IsHitTestVisible = false;

        var searchPlaceholder = Text("搜索名称或路径", 12, "TextSecondary");
        searchPlaceholder.HorizontalAlignment = HorizontalAlignment.Left;
        searchPlaceholder.Margin = new Thickness(29, 0, 10, 0);
        searchPlaceholder.IsHitTestVisible = false;

        searchWrap.Children.Add(search);
        searchWrap.Children.Add(searchIcon);
        searchWrap.Children.Add(searchPlaceholder);
        PanelOf("Toolbar").Children.Add(searchWrap);

        // Backing ComboBox kept synchronized with segmented filter pills.
        string[] modes = { "全部格式", "VST3", "CLAP", "DLL 候选", "Waves", "已停用" };
        filter = new ComboBox { ItemsSource = modes, SelectedIndex = 0 };

        var segBox = new Border {
            Padding = new Thickness(3),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        segBox.SetResourceReference(FrameworkElement.StyleProperty, "SubtleCard");
        var segPanel = new StackPanel { Orientation = Orientation.Horizontal };
        var segButtons = new Button[modes.Length];
        Action syncSegButtons = () => {
            int activeIdx = filter.SelectedIndex;
            for (int j = 0; j < segButtons.Length; j++) {
                SetSegActive(segButtons[j], j == activeIdx);
            }
        };
        for (int i = 0; i < modes.Length; i++) {
            int idx = i;
            segButtons[i] = SegBtn(modes[i], () => {
                if (filter.SelectedIndex != idx) filter.SelectedIndex = idx;
                else Filter();
                syncSegButtons();
            }, i == 0);
            segPanel.Children.Add(segButtons[i]);
        }
        segBox.Child = segPanel;
        PanelOf("Toolbar").Children.Add(segBox);

        search.TextChanged += (s, e) => {
            searchPlaceholder.Visibility = String.IsNullOrEmpty(search.Text) ? Visibility.Visible : Visibility.Collapsed;
            Filter();
        };
        filter.SelectionChanged += (s, e) => {
            syncSegButtons();
            Filter();
        };

        if (!String.IsNullOrEmpty(pendingSearch)) {
            search.Text = pendingSearch;
            pendingSearch = null;
            searchPlaceholder.Visibility = String.IsNullOrEmpty(search.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        // Toolbar right buttons
        ToolRight("添加目录", () => {
            using (var pick = new Forms.FolderBrowserDialog {
                ShowNewFolderButton = false,
                Description = "选一个专用插件目录，仅查看，本次会话有效。"
            }) {
                if (pick.ShowDialog() != Forms.DialogResult.OK) return;
                var dir = pick.SelectedPath;
                if (dir == Path.GetPathRoot(dir) || dir.StartsWith(@"\\") || Core.IsLinked(dir)) {
                    throw new IOException("请选本地插件子目录。");
                }
                custom = dir;
                Scan();
            }
        }, false, "\uE710");

        pluginRescanBtn = Btn("重新扫描", Scan, true, "\uE72C");
        pluginRescanBtn.Margin = new Thickness(8, 0, 0, 0);
        PanelOf("ToolbarRight").Children.Add(pluginRescanBtn);

        // Bottom ActionBar
        pluginSelCountText = Text("已选 0 项", 12, "TextSecondary");
        pluginSelCountText.Margin = new Thickness(4, 0, 12, 0);
        PanelOf("Actions").Children.Add(pluginSelCountText);

        Do("停用 / 恢复", Toggle, true, "\uE7E8");
        Do("Waves 卸载说明", () => {
            if (Confirm("彻底卸载请使用 Waves Central → Settings → Maintenance，选择产品或版本。\n\n要在浏览器中打开 Waves 官方说明吗？")) {
                Process.Start(new ProcessStartInfo("https://www.waves.com/support/how-to-uninstall-waves-products") { UseShellExecute = true });
            }
        }, false, "\uE8A7");
        Do("全选", () => Rows.SelectAll(), false, "\uE8B3");
        SetActionHint("操作前请退出宿主", true);

        // Right Side Detail Card builder
        detailBuilder = item => {
            int count = Rows.SelectedItems.Count;
            if (pluginSelCountText != null) {
                pluginSelCountText.Text = "已选 " + count + " 项";
            }
            if (count == 0 || item == null) {
                SetSideCard(
                    "所选插件",
                    "未选择插件",
                    "点击列表行查看详情",
                    "\uE74C",
                    null,
                    null,
                    null,
                    "支持 Ctrl / Shift 多选或勾选左侧复选框。");
                return;
            }
            if (count > 1) {
                var group = Rows.SelectedItems.Cast<Item>().ToList();
                int activeCnt = group.Count(x => x.Key == "on");
                int offCnt = group.Count(x => x.Key == "off");
                string dist = (activeCnt > 0 ? "已发现 " + activeCnt : "") +
                    (activeCnt > 0 && offCnt > 0 ? " · " : "") +
                    (offCnt > 0 ? "已停用 " + offCnt : "");
                var multiKv = new List<KeyValuePair<string, string>> {
                    new KeyValuePair<string, string>("已选数量", count + " 项"),
                    new KeyValuePair<string, string>("状态分布", dist),
                    new KeyValuePair<string, string>("扫描方式", "仅检查文件")
                };
                SetSideCard(
                    "所选插件",
                    "已选择 " + count + " 项",
                    "停用和恢复仅作用于选中项",
                    "\uE74C",
                    multiKv,
                    null,
                    new UIElement[] {
                        Btn("打开首项位置", OpenFolder, false, "\uE838"),
                        Btn("取消选择", () => Rows.UnselectAll(), false, "\uE711")
                    },
                    activeCnt > 0 && offCnt > 0 ? "当前同时包含已发现与已停用项，请分开操作。" : "批量停用或恢复前请先退出宿主。");
                return;
            }

            var kvs = new List<KeyValuePair<string, string>> {
                new KeyValuePair<string, string>("格式", item.Type),
                new KeyValuePair<string, string>("文件状态", item.State),
                new KeyValuePair<string, string>("扫描方式", "仅检查文件")
            };
            SetSideCard(
                "所选插件",
                item.Name,
                item.Type,
                "\uE74C",
                kvs,
                item.Location,
                new UIElement[] {
                    Btn("打开所在位置", OpenFolder, false, "\uE838"),
                    Btn("复制路径", () => {
                        Clipboard.SetText(Selected().Location);
                        Say("已复制完整路径");
                        Toast("已复制完整路径");
                    }, false, "\uE8C8")
                });
        };

        Scan();
    }

    internal async void Scan() {
        int current = ++generation;
        string path = custom;
        plugins = null;
        if (pluginRescanBtn != null) pluginRescanBtn.IsEnabled = false;
        Fill(new List<Item>(), "正在扫描本机插件目录…");
        SetTableFoot("扫描中…", "仅读取文件名和路径");
        Say("正在扫描本机插件目录…");
        try {
            int missing = 0;
            var result = await Task.Run(() => C.Plugins(path, out missing));
            if (current != generation) return;
            plugins = result;
            skipped = missing;
            Filter();
        } catch (Exception ex) {
            if (current == generation) Error(ex);
        } finally {
            if (current == generation && pluginRescanBtn != null) pluginRescanBtn.IsEnabled = true;
        }
    }

    void Filter() {
        if (plugins == null || page != 1) return;
        string q = search != null ? search.Text.Trim() : "";
        int mode = filter != null ? filter.SelectedIndex : 0;
        string selectedType = filter != null ? filter.SelectedItem as string : null;
        var hits = plugins.Where(x =>
            (x.Location.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) &&
            (mode == 0 ||
             (mode > 0 && mode < 4 && x.Type == selectedType) ||
             (mode == 4 && (x.Name.StartsWith("WaveShell", StringComparison.OrdinalIgnoreCase) || x.Location.IndexOf(@"\Waves\", StringComparison.OrdinalIgnoreCase) >= 0)) ||
             (mode == 5 && x.Key == "off"))
        ).ToList();
        Fill(hits, "没有匹配项，请更换筛选条件或添加插件目录。");
        SetTableFoot("共 " + hits.Count + " 项", custom != null ? "自选目录仅查看 · " + custom : "本机扫描 · 仅检查文件");
        Say("显示 " + hits.Count + " / " + plugins.Count + " 项   ·   跳过 " + skipped + " 项   ·   自选目录仅查看" + (custom != null ? "   ·   " + custom : ""));
    }

    void Toggle() {
        var row = Selected();
        var group = Rows.SelectedItems.Cast<Item>().ToArray();
        if (group.Any(x => x.Key != row.Key)) throw new IOException("请分别选择要停用或恢复的插件。");
        bool enable = row.Key == "off";
        string msg = enable ? "恢复原始扩展名" : "追加 .yuyin-off 后缀，宿主可能无法再加载该插件";
        if (!enable && group.Any(x => x.Type == "DLL 候选")) msg += "。\nDLL 可能是共享依赖，请确认它是独立的 VST2 插件";
        if (!enable && group.Any(x => x.Name.StartsWith("WaveShell", StringComparison.OrdinalIgnoreCase))) msg += "。\n这个 WaveShell 可能关联多个 Waves 效果器";
        string preview = group.Length == 1 ? row.Location : String.Join("\n", group.Take(8).Select(x => x.Name)) + (group.Length > 8 ? "\n…" : "");
        if (!Confirm(msg + "\n\n" + preview + "\n\n请关闭所有音频软件。确定处理所选的 " + group.Length + " 项？")) return;
        C.Toggle(group);
        Scan();
        Toast("操作完成，请重启宿主并重新扫描");
        Notice("操作完成。请重启宿主并重新扫描。");
    }

    void ScanResetPage() {
        SetBanner("重置前请保存工程并退出宿主。仅备份扫描记录与屏蔽列表，保留声卡、路由与工程。", true);
        ResetRowsToTable(
            new[] { "宿主版本", "类型", "状态", "配置位置" },
            new double[] { 180, 82, 92, 280 },
            false,
            true);

        var list = C.Profiles();

        Tool("重新检测", () => Go(2), false, "\uE72C");
        var countLabel = Text("检测到 " + list.Count + " 个宿主版本", 12, "TextSecondary");
        countLabel.Margin = new Thickness(6, 0, 0, 0);
        PanelOf("Toolbar").Children.Add(countLabel);

        detailBuilder = item => {
            if (item == null) {
                SetSideCard(
                    "重置范围",
                    "未选择宿主版本",
                    "从左侧列表选择一项查看范围",
                    "\uE7F4",
                    new List<KeyValuePair<string, string>> {
                        new KeyValuePair<string, string>("插件扫描记录", "备份后移出"),
                        new KeyValuePair<string, string>("屏蔽 / 黑名单", "备份后移出"),
                        new KeyValuePair<string, string>("声卡与路由", "保持不变")
                    },
                    null,
                    null);
                Txt("Info").Text = "";
                return;
            }
            int fileCount = item.Paths != null ? item.Paths.Length : 0;
            var kvs = new List<KeyValuePair<string, string>> {
                new KeyValuePair<string, string>("插件扫描记录", "备份后移出"),
                new KeyValuePair<string, string>("屏蔽 / 黑名单", "备份后移出"),
                new KeyValuePair<string, string>("声卡与路由", "保持不变"),
                new KeyValuePair<string, string>("匹配文件数", fileCount + " 个")
            };
            SetSideCard(
                "重置范围",
                item.Name,
                item.Type + " · 版本配置",
                "\uE7F4",
                kvs,
                item.Location,
                new UIElement[] { Btn("打开配置目录", OpenFolder, false, "\uE838") });

            string filesText = fileCount > 0
                ? String.Join("  ·  ", item.Paths.Select(Path.GetFileName))
                : "无匹配文件";
            Txt("Info").Text = item.Location + "\n" + filesText;
            Txt("Info").ToolTip = Txt("Info").Text;
        };

        Fill(list, "未找到支持的宿主配置，请先运行一次宿主。");
        SetTableFoot("共 " + list.Count + " 项", "保留 VST 路径、声卡与工程");

        Do("备份并重置", () => ConfigAction(2), true, "\uE72C");
        Do("查看备份", () => Go(4), false, "\uE81C");
        Do("扫描说明", () => Notice("Studio One 仅处理插件扫描和屏蔽记录。Cubase 13–15 仅处理已知 VST 列表和黑名单 XML，不移动整个偏好目录。\n\n重启宿主并启用启动扫描。如仍缺插件，请在「视图 → 插件管理器」中重置屏蔽列表并清除插件设置。共享扫描器会影响多个版本，请单独确认。"), false, "\uE946");
        SetActionHint("先备份，再重置", false);

        Say("不会启动或强制关闭音频软件");
    }
}
}
