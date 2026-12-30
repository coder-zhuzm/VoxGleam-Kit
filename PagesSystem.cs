using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Path = System.IO.Path;

namespace Yuyin {
internal partial class App {
    bool rowsViewHooked;

    static readonly Style CardListItemStyle = (Style)XamlReader.Parse(
        "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ListViewItem\">" +
        "<Setter Property=\"Background\" Value=\"Transparent\"/>" +
        "<Setter Property=\"Padding\" Value=\"0\"/>" +
        "<Setter Property=\"Margin\" Value=\"0\"/>" +
        "<Setter Property=\"Cursor\" Value=\"Hand\"/>" +
        "<Setter Property=\"HorizontalContentAlignment\" Value=\"Stretch\"/>" +
        "<Setter Property=\"VerticalContentAlignment\" Value=\"Stretch\"/>" +
        "<Setter Property=\"ToolTip\" Value=\"{Binding Location}\"/>" +
        "<Setter Property=\"FocusVisualStyle\" Value=\"{DynamicResource ControlFocusVisual}\"/>" +
        "<Setter Property=\"Template\"><Setter.Value>" +
        "<ControlTemplate TargetType=\"ListViewItem\">" +
        "<ContentPresenter HorizontalAlignment=\"Stretch\" VerticalAlignment=\"Stretch\"/>" +
        "</ControlTemplate></Setter.Value></Setter></Style>");

    static readonly ItemsPanelTemplate CardPanel2Col = (ItemsPanelTemplate)XamlReader.Parse(
        "<ItemsPanelTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<UniformGrid Columns=\"2\" VerticalAlignment=\"Top\"/>" +
        "</ItemsPanelTemplate>");

    static readonly ItemsPanelTemplate CardPanel3Col = (ItemsPanelTemplate)XamlReader.Parse(
        "<ItemsPanelTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
        "<UniformGrid Columns=\"3\" VerticalAlignment=\"Top\"/>" +
        "</ItemsPanelTemplate>");

    static readonly DataTemplate TplPlayerCard = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
        "<Border x:Name=\"cardBd\" Background=\"{DynamicResource Surface}\" BorderBrush=\"{DynamicResource Divider}\" " +
        "BorderThickness=\"1\" CornerRadius=\"14\" Padding=\"18,16\" Margin=\"0,0,12,12\" SnapsToDevicePixels=\"True\">" +
        "<StackPanel>" +
        "<DockPanel Margin=\"0,0,0,14\" LastChildFill=\"True\">" +
        "<Border x:Name=\"monoBd\" DockPanel.Dock=\"Left\" Width=\"42\" Height=\"42\" CornerRadius=\"11\" " +
        "Background=\"{DynamicResource BrandSoft}\" Margin=\"0,0,12,0\" VerticalAlignment=\"Center\">" +
        "<TextBlock x:Name=\"monoTxt\" Text=\"♪\" FontSize=\"14\" FontWeight=\"Bold\" " +
        "Foreground=\"{DynamicResource Brand}\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\"/>" +
        "</Border>" +
        "<StackPanel VerticalAlignment=\"Center\">" +
        "<TextBlock Text=\"{Binding Name}\" FontSize=\"15\" FontWeight=\"SemiBold\" " +
        "Foreground=\"{DynamicResource TextPrimary}\" TextTrimming=\"CharacterEllipsis\"/>" +
        "<Border x:Name=\"statePill\" Background=\"{DynamicResource BrandSoft}\" CornerRadius=\"6\" " +
        "Padding=\"8,2\" Margin=\"0,5,0,0\" HorizontalAlignment=\"Left\">" +
        "<StackPanel Orientation=\"Horizontal\" VerticalAlignment=\"Center\">" +
        "<Ellipse x:Name=\"stateDot\" Width=\"6\" Height=\"6\" Fill=\"{DynamicResource Brand}\" Margin=\"0,1,5,0\" VerticalAlignment=\"Center\"/>" +
        "<TextBlock x:Name=\"stateTxt\" Text=\"{Binding State}\" FontSize=\"11\" Foreground=\"{DynamicResource Brand}\"/>" +
        "</StackPanel></Border>" +
        "</StackPanel></DockPanel>" +
        "<Border Background=\"{DynamicResource SurfaceSubtle}\" CornerRadius=\"8\" Padding=\"11,8\" Margin=\"0,0,0,14\">" +
        "<TextBlock Text=\"{Binding Location}\" FontFamily=\"Consolas, Microsoft YaHei UI\" FontSize=\"11.5\" " +
        "Foreground=\"{DynamicResource TextSecondary}\" TextTrimming=\"CharacterEllipsis\" ToolTip=\"{Binding Location}\"/>" +
        "</Border>" +
        "<Border x:Name=\"pickPill\" Background=\"{DynamicResource Surface}\" BorderBrush=\"{DynamicResource Divider}\" " +
        "BorderThickness=\"1\" CornerRadius=\"9\" Padding=\"14,7\" HorizontalAlignment=\"Left\">" +
        "<StackPanel Orientation=\"Horizontal\" VerticalAlignment=\"Center\">" +
        "<TextBlock x:Name=\"pickIco\" Text=\"&#xE76C;\" FontFamily=\"Segoe MDL2 Assets\" FontSize=\"10\" " +
        "Foreground=\"{DynamicResource TextSecondary}\" VerticalAlignment=\"Center\" Margin=\"0,1,7,0\"/>" +
        "<TextBlock x:Name=\"pickTxt\" Text=\"选择应用\" FontSize=\"12.5\" FontWeight=\"SemiBold\" " +
        "Foreground=\"{DynamicResource TextPrimary}\" VerticalAlignment=\"Center\"/>" +
        "</StackPanel></Border>" +
        "</StackPanel></Border>" +
        "<DataTemplate.Triggers>" +
        "<DataTrigger Binding=\"{Binding Name}\" Value=\"QQ 音乐\"><Setter TargetName=\"monoTxt\" Property=\"Text\" Value=\"QQ\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding Name}\" Value=\"网易云音乐\"><Setter TargetName=\"monoTxt\" Property=\"Text\" Value=\"云\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding Name}\" Value=\"酷狗音乐\"><Setter TargetName=\"monoTxt\" Property=\"Text\" Value=\"KG\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding Name}\" Value=\"全民 K 歌\"><Setter TargetName=\"monoTxt\" Property=\"Text\" Value=\"K\"/></DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"未找到\">" +
        "<Setter TargetName=\"monoBd\" Property=\"Background\" Value=\"{DynamicResource SurfaceSubtle}\"/>" +
        "<Setter TargetName=\"monoTxt\" Property=\"Foreground\" Value=\"{DynamicResource TextSecondary}\"/>" +
        "<Setter TargetName=\"statePill\" Property=\"Background\" Value=\"{DynamicResource BadgeNeutralBg}\"/>" +
        "<Setter TargetName=\"stateTxt\" Property=\"Foreground\" Value=\"{DynamicResource BadgeNeutralText}\"/>" +
        "<Setter TargetName=\"stateTxt\" Property=\"Text\" Value=\"未检测到\"/>" +
        "<Setter TargetName=\"stateDot\" Property=\"Visibility\" Value=\"Collapsed\"/>" +
        "</DataTrigger>" +
        "<DataTrigger Binding=\"{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=ListViewItem}}\" Value=\"True\">" +
        "<Setter TargetName=\"cardBd\" Property=\"BorderBrush\" Value=\"{DynamicResource BrandBorder}\"/>" +
        "<Setter TargetName=\"cardBd\" Property=\"Background\" Value=\"{DynamicResource RowHover}\"/>" +
        "</DataTrigger>" +
        "<DataTrigger Binding=\"{Binding IsSelected, RelativeSource={RelativeSource AncestorType=ListViewItem}}\" Value=\"True\">" +
        "<Setter TargetName=\"cardBd\" Property=\"BorderBrush\" Value=\"{DynamicResource Brand}\"/>" +
        "<Setter TargetName=\"cardBd\" Property=\"Background\" Value=\"{DynamicResource SelectionSurface}\"/>" +
        "<Setter TargetName=\"pickPill\" Property=\"Background\" Value=\"{DynamicResource PrimaryButton}\"/>" +
        "<Setter TargetName=\"pickPill\" Property=\"BorderBrush\" Value=\"{DynamicResource PrimaryButton}\"/>" +
        "<Setter TargetName=\"pickIco\" Property=\"Foreground\" Value=\"{DynamicResource PrimaryButtonText}\"/>" +
        "<Setter TargetName=\"pickTxt\" Property=\"Foreground\" Value=\"{DynamicResource PrimaryButtonText}\"/>" +
        "</DataTrigger>" +
        "</DataTemplate.Triggers></DataTemplate>");

    static readonly DataTemplate TplNetStatePill = ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
        "<Border x:Name=\"pill\" Background=\"{DynamicResource BadgeNeutralBg}\" CornerRadius=\"6\" Padding=\"8,3\" " +
        "HorizontalAlignment=\"Left\" VerticalAlignment=\"Center\">" +
        "<StackPanel Orientation=\"Horizontal\" VerticalAlignment=\"Center\">" +
        "<Ellipse x:Name=\"dot\" Width=\"6\" Height=\"6\" Margin=\"0,1,5,0\" Visibility=\"Collapsed\" " +
        "Fill=\"{DynamicResource Brand}\" VerticalAlignment=\"Center\"/>" +
        "<TextBlock x:Name=\"lbl\" Text=\"{Binding State}\" FontSize=\"11.5\" " +
        "Foreground=\"{DynamicResource BadgeNeutralText}\" TextTrimming=\"CharacterEllipsis\"/>" +
        "</StackPanel></Border>" +
        "<DataTemplate.Triggers>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已连接\">" +
        "<Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/>" +
        "<Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/>" +
        "<Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/>" +
        "</DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"已建立\">" +
        "<Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/>" +
        "<Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/>" +
        "<Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/>" +
        "</DataTrigger>" +
        "<DataTrigger Binding=\"{Binding State}\" Value=\"ESTABLISHED\">" +
        "<Setter TargetName=\"pill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/>" +
        "<Setter TargetName=\"lbl\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/>" +
        "<Setter TargetName=\"dot\" Property=\"Visibility\" Value=\"Visible\"/>" +
        "</DataTrigger>" +
        "</DataTemplate.Triggers></DataTemplate>");

    void EnsureRowsViewHook() {
        if (rowsViewHooked || Rows == null) return;
        rowsViewHooked = true;
        var dpd = DependencyPropertyDescriptor.FromProperty(ListView.ViewProperty, typeof(ListView));
        if (dpd != null) {
            dpd.AddValueChanged(Rows, OnRowsViewChanged);
        }
    }

    void OnRowsViewChanged(object sender, EventArgs e) {
        if (Rows == null || Rows.View == null) return;
        Rows.ClearValue(ItemsControl.ItemsPanelProperty);
        Rows.ClearValue(ItemsControl.ItemContainerStyleProperty);
        Rows.ClearValue(Control.PaddingProperty);
        Rows.ClearValue(ScrollViewer.HorizontalScrollBarVisibilityProperty);
        Rows.ClearValue(ScrollViewer.CanContentScrollProperty);
        SetMainCardChrome(true);
    }

    internal void SetMainCardChrome(bool cardChrome) {
        var mc = Get<Border>("MainCard");
        if (mc == null) return;
        if (cardChrome) {
            mc.ClearValue(Border.BackgroundProperty);
            mc.ClearValue(Border.BorderBrushProperty);
            mc.ClearValue(Border.BorderThicknessProperty);
            mc.ClearValue(Border.CornerRadiusProperty);
            mc.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
            mc.Padding = new Thickness(0);
        } else {
            mc.Background = Brushes.Transparent;
            mc.BorderBrush = Brushes.Transparent;
            mc.BorderThickness = new Thickness(0);
            mc.Padding = new Thickness(0);
        }
    }

    internal void SetRowsCardGrid(int columns, DataTemplate itemTemplate) {
        EnsureRowsViewHook();
        Rows.View = null;
        Rows.ItemsPanel = columns == 3 ? CardPanel3Col : CardPanel2Col;
        Rows.ItemContainerStyle = CardListItemStyle;
        Rows.ItemTemplate = itemTemplate;
        Rows.Padding = new Thickness(0);
        ScrollViewer.SetHorizontalScrollBarVisibility(Rows, ScrollBarVisibility.Disabled);
        ScrollViewer.SetCanContentScroll(Rows, false);
        SetMainCardChrome(false);
    }

    void OpenBackupStore() {
        if (Core.IsLinked(C.Store)) throw new IOException("为保护原文件，已跳过符号链接或联接点。\n" + C.Store);
        if (!Directory.Exists(C.Store)) {
            Notice("尚未创建本地快照目录，完成首次备份后会自动生成。\n" + C.Store);
            return;
        }
        Explore(C.Store);
    }

    void PlayerBackupPage() {
        SetBanner("退出播放器后备份。仅保存指定配置文件，不复制音乐、曲库或缓存。", false);
        SetRowsCardGrid(2, TplPlayerCard);
        var foot = Get<Border>("TableFoot");
        if (foot != null) foot.Visibility = Visibility.Collapsed;

        detailBuilder = item => {
            if (item == null) {
                SetSideCard(
                    "备份对象",
                    "未选择播放器",
                    "点击左侧卡片查看配置详情",
                    "\uE8B7",
                    new List<KeyValuePair<string, string>> {
                        new KeyValuePair<string, string>("备份范围", "仅指定配置文件"),
                        new KeyValuePair<string, string>("存储", "本地快照")
                    },
                    null,
                    null);
                return;
            }
            int count = item.Paths != null ? item.Paths.Length : 0;
            string statusText = count > 0 ? "可备份（" + item.State + "）" : "未检测到";
            string detailPath = count > 0
                ? String.Join("\n", item.Paths.Select(Path.GetFileName)) + "\n" + item.Location
                : item.Location;
            SetSideCard(
                "备份对象",
                item.Name,
                item.Type,
                "\uE8B7",
                new List<KeyValuePair<string, string>> {
                    new KeyValuePair<string, string>("配置状态", statusText),
                    new KeyValuePair<string, string>("存储", "本地快照"),
                    new KeyValuePair<string, string>("匹配文件", count + " 个")
                },
                detailPath,
                new UIElement[] { Btn("打开配置目录", OpenFolder, false, "\uE838") });
        };

        var list = C.Music();
        Fill(list, "未检测到支持的播放器配置。");
        if (list.Count > 0) Rows.SelectedIndex = 0;

        Do("备份所选", () => ConfigAction(3), true, "\uE74E");
        Do("查看备份", () => Go(4), false, "\uE81C");
        Do("刷新", () => Go(3), false, "\uE72C");
        SetActionHint("配置可能含个人偏好，请勿公开", true);
        Say("仅备份指定的配置文件，不复制音乐、缓存或曲库");
    }

    void BackupHistoryPage() {
        ResetRowsToTable(
            new[] { "备份对象", "日期", "时间", "快照目录" },
            new double[] { 170, 96, 92, 275 },
            false,
            true);

        Tool("打开备份目录", OpenBackupStore, false, "\uE838");
        var storePath = Text(C.Store, 12, "TextSecondary");
        storePath.FontFamily = new FontFamily("Consolas, Microsoft YaHei UI");
        storePath.Margin = new Thickness(4, 0, 8, 0);
        storePath.TextTrimming = TextTrimming.CharacterEllipsis;
        storePath.MaxWidth = 360;
        storePath.ToolTip = C.Store;
        PanelOf("Toolbar").Children.Add(storePath);

        PanelOf("ToolbarRight").Children.Add(Badge("本地快照", "BrandSoft", "Brand", true));
        ToolRight("刷新", () => Go(4), false, "\uE72C");

        detailBuilder = item => {
            if (item == null) {
                SetSideCard(
                    "快照详情",
                    "未选择快照",
                    "从左侧列表选择一条备份记录",
                    "\uE81C",
                    new List<KeyValuePair<string, string>> {
                        new KeyValuePair<string, string>("恢复策略", "先备份当前版本"),
                        new KeyValuePair<string, string>("存储", "本地快照")
                    },
                    C.Store,
                    new UIElement[] { Btn("打开备份目录", OpenBackupStore, false, "\uE838") });
                return;
            }
            int count = item.Paths != null ? item.Paths.Length : 0;
            SetSideCard(
                "快照详情",
                item.Name,
                item.Key,
                "\uE81C",
                new List<KeyValuePair<string, string>> {
                    new KeyValuePair<string, string>("日期", item.Type),
                    new KeyValuePair<string, string>("时间", item.State),
                    new KeyValuePair<string, string>("恢复策略", "先备份当前版本"),
                    new KeyValuePair<string, string>("文件数", count + " 个")
                },
                item.Location,
                new UIElement[] { Btn("打开备份目录", OpenFolder, false, "\uE838") });
        };

        var list = C.History();
        Fill(list, "暂无备份，完成首次备份后会在这里显示。");
        if (list.Count > 0) Rows.SelectedIndex = 0;

        Do("恢复所选", () => ConfigAction(4), true, "\uE81C");
        Do("打开备份目录", OpenFolder, false, "\uE838");
        SetActionHint("恢复前备份同名配置", false);
        SetTableFoot("共 " + list.Count + " 项", "快照目录：" + C.Store);
        Say("备份路径   ·   " + C.Store);
    }

    void HostNetworkPage() {
        SetBanner("仅展示当前已建立的 IPv4 TCP 连接。不包括 UDP、IPv6 或历史连接。", false);
        ResetRowsToTable(
            new[] { "进程", "PID", "状态", "远端地址" },
            new double[] { 175, 78, 96, 260 },
            false,
            true);
        var gv = Rows.View as GridView;
        if (gv != null && gv.Columns.Count > 2) {
            gv.Columns[2].CellTemplate = TplNetStatePill;
        }

        Tool("程序联网控制", ProgramRules, true, "\uE968");
        Tool("防火墙管理", () => ShellTool("firewall.cpl"), false, "\uEA18");
        Tool("网络适配器", () => ShellTool("ncpa.cpl"), false, "\uE839");
        ToolRight("刷新连接", () => Go(6), false, "\uE72C");

        detailBuilder = item => {
            var kv = new List<KeyValuePair<string, string>> {
                new KeyValuePair<string, string>("规则类型", "Windows 出站规则"),
                new KeyValuePair<string, string>("生效范围", "所选本地程序"),
                new KeyValuePair<string, string>("权限", "按需管理员")
            };
            SetSideCard(
                "出站规则",
                "按程序管理",
                item != null ? (item.Name + " · PID " + item.Type) : "Windows 防火墙出站控制",
                "\uE968",
                kv,
                item != null ? item.Location : null,
                new UIElement[] { Btn("选择程序", ProgramRules, false, "\uE838") },
                "限制会持续生效，退出工具后不会自动移除。");
        };

        var list = Network.Inspect();
        Fill(list, "未检测到正在运行的 Studio One 或 Studio Pro。");
        if (list.Count > 0) Rows.SelectedIndex = 0;

        Do("打开资源监视器", () => Process.Start(Path.Combine(Environment.SystemDirectory, "resmon.exe")), true, "\uE9D9");
        Do("高级防火墙", () => ShellTool("WF.msc"), false, "\uEA18");
        SetActionHint("只读检查 · 不探测外部地址", false);
        SetTableFoot("共 " + list.Count + " 项", "仅检查本机 IPv4 TCP");
        Say("上次检查   ·   " + DateTime.Now.ToString("HH:mm:ss") + "   ·   不含 UDP、IPv6 和历史连接");
    }
}
}
