using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Yuyin {
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEndpoints {
    void EnumAudioEndpoints(int flow,uint mask,out IntPtr values);
    void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDevice {
    void Activate(ref Guid iid,uint flags,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
    void OpenPropertyStore(uint access,out IAudioStore store);
    void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVolume {
    void RegisterControlChangeNotify(IntPtr value);
    void UnregisterControlChangeNotify(IntPtr value);
    void GetChannelCount(out uint count);
    void SetMasterVolumeLevel(float value,IntPtr context);
    void SetMasterVolumeLevelScalar(float value,IntPtr context);
    void GetMasterVolumeLevel(out float value);
    void GetMasterVolumeLevelScalar(out float value);
    void SetChannelVolumeLevel(uint index,float value,IntPtr context);
    void SetChannelVolumeLevelScalar(uint index,float value,IntPtr context);
    void GetChannelVolumeLevel(uint index,out float value);
    void GetChannelVolumeLevelScalar(uint index,out float value);
    void SetMute([MarshalAs(UnmanagedType.Bool)]bool state,IntPtr context);
    void GetMute([MarshalAs(UnmanagedType.Bool)]out bool state);
}
[StructLayout(LayoutKind.Sequential)]
internal struct AudioKey {public Guid Id;public uint Pid;}
[StructLayout(LayoutKind.Explicit,Size=24)]
internal struct AudioValue {
    [FieldOffset(0)]public ushort Type;
    [FieldOffset(8)]public IntPtr Str;
}
[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioStore {
    void GetCount(out uint count);
    void GetAt(uint index,out AudioKey key);
    void GetValue(ref AudioKey key,out AudioValue val);
}
internal class Endpoint {
    [DllImport("ole32.dll")]static extern int PropVariantClear(ref AudioValue val);
    static string FriendlyName(IDevice device){
        IAudioStore props=null;
        try{
            device.OpenPropertyStore(0,out props);
            AudioKey key=new AudioKey{Id=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),Pid=14};
            AudioValue val;props.GetValue(ref key,out val);
            try{return val.Type==31?Marshal.PtrToStringUni(val.Str):null;}
            finally{PropVariantClear(ref val);}
        }catch(COMException){return null;}
        finally{if(props!=null)Marshal.ReleaseComObject(props);}
    }
    internal int Flow,Role;
    internal string Name,Id;
    internal float Level;
    internal bool Mute;
    internal string Status{get{return Mute?"静音":Math.Round(Level*100)+"%";}}
    internal string Line{get{return String.Join("|",Id,Level.ToString("R",CultureInfo.InvariantCulture),Mute?"1":"0");}}
    internal static Endpoint Parse(string line){
        var s=line.Split('|');float level;
        if(s.Length!=3||String.IsNullOrWhiteSpace(s[0])||!float.TryParse(s[1],NumberStyles.Float,CultureInfo.InvariantCulture,out level)||!(level>=0&&level<=1)||(s[2]!="1"&&s[2]!="0"))throw new InvalidDataException("音量快照无效。");
        return new Endpoint{Id=s[0],Level=level,Mute=s[2]=="1"};
    }
    internal static Endpoint Access(int flow,int role,Endpoint desired=null){
        IEndpoints api=null;IDevice device=null;object activated=null;
        try{
            api=(IEndpoints)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            api.GetDefaultAudioEndpoint(flow,role,out device);
            string id;device.GetId(out id);
            var iid=typeof(IVolume).GUID;
            device.Activate(ref iid,23,IntPtr.Zero,out activated);
            var vol=(IVolume)activated;
            if(desired!=null){
                if(desired.Id!=id)throw new IOException("默认设备发生变化，请先在 Windows 声音设置中切回备份时的设备。");
                if(desired.Mute)vol.SetMute(true,IntPtr.Zero);
                vol.SetMasterVolumeLevelScalar(desired.Level,IntPtr.Zero);
                if(!desired.Mute)vol.SetMute(false,IntPtr.Zero);
            }
            var state=new Endpoint{Flow=flow,Role=role,Id=id};
            vol.GetMasterVolumeLevelScalar(out state.Level);vol.GetMute(out state.Mute);
            string tail=id.Substring(id.LastIndexOf('{'));
            string path=@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\"+(flow==0?"Render":"Capture")+@"\"+tail+@"\Properties";
            state.Name=FriendlyName(device)??Registry.GetValue(path,"{a45c254e-df1c-4efd-8020-67d146a850e0},14",null) as string??(flow==0?"默认输出":"默认输入");
            return state;
        }finally{
            if(activated!=null)Marshal.ReleaseComObject(activated);
            if(device!=null)Marshal.ReleaseComObject(device);
            if(api!=null)Marshal.ReleaseComObject(api);
        }
    }
}
internal partial class App {
    readonly Dictionary<Item,Endpoint> endpoints=new Dictionary<Item,Endpoint>();
    readonly Dictionary<Item,Border> audioRowCards=new Dictionary<Item,Border>();
    StackPanel audioSnapshotPanel;

    static string FormatAudioSnapshotTime(string filePath, string prefix) {
        string name = Path.GetFileNameWithoutExtension(filePath);
        if (name != null && name.StartsWith(prefix, StringComparison.Ordinal)) {
            string stamp = name.Substring(prefix.Length);
            if (stamp.Length >= 15 && stamp[8] == '-') {
                return stamp.Substring(4, 2) + "-" + stamp.Substring(6, 2) + " " +
                    stamp.Substring(9, 2) + ":" + stamp.Substring(11, 2);
            }
        }
        return File.GetLastWriteTime(filePath).ToString("MM-dd HH:mm");
    }

    void UpdateAudioSelection(Item selected) {
        foreach (var pair in audioRowCards) {
            bool isSel = pair.Key == selected;
            var card = pair.Value;
            if (isSel) {
                card.SetResourceReference(Border.BackgroundProperty, "SelectionSurface");
                card.SetResourceReference(Border.BorderBrushProperty, "BrandBorder");
            } else {
                card.Background = Brushes.Transparent;
                card.BorderBrush = Brushes.Transparent;
            }
        }
        UpdateAudioSnapshots(selected);
    }

    void UpdateAudioSnapshots(Item selected) {
        if (audioSnapshotPanel == null) return;
        audioSnapshotPanel.Children.Clear();
        Endpoint ep;
        if (selected == null || !endpoints.TryGetValue(selected, out ep)) {
            var hint = Text(endpoints.Count == 0 ? "暂无已保存的通道快照" : "选择上方设备通道以查看对应快照记录", 12, "TextSecondary");
            hint.Margin = new Thickness(0, 4, 0, 4);
            audioSnapshotPanel.Children.Add(hint);
            return;
        }

        string[] roles = { "系统", "多媒体", "通信" };
        string roleName = ep.Role >= 0 && ep.Role < roles.Length ? roles[ep.Role] : "";
        string pattern = ep.Flow + "-" + ep.Role + "-";
        var matchedFiles = new List<string>();

        if (Directory.Exists(AudioDir) && !Core.IsLinked(AudioDir)) {
            try {
                foreach (var file in Directory.GetFiles(AudioDir, pattern + "*.txt").OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)) {
                    try {
                        if (Core.IsLinked(file) || new FileInfo(file).Length > 1024) continue;
                        var parsed = Endpoint.Parse(File.ReadAllText(file).Trim());
                        if (parsed.Id == ep.Id) matchedFiles.Add(file);
                    } catch (IOException) {
                    } catch (InvalidDataException) {
                    } catch (UnauthorizedAccessException) {
                    }
                }
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        if (matchedFiles.Count == 0) {
            var empty = Text("暂无已保存的通道快照", 12, "TextSecondary");
            empty.Margin = new Thickness(0, 4, 0, 4);
            audioSnapshotPanel.Children.Add(empty);
            return;
        }

        string latestTime = FormatAudioSnapshotTime(matchedFiles[0], pattern);
        var dock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

        var badge = Badge("可还原", "BrandSoft", "Brand", true);
        badge.Margin = new Thickness(12, 0, 0, 0);
        DockPanel.SetDock(badge, Dock.Right);
        dock.Children.Add(badge);

        var icoBox = new Border {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        BindBg(icoBox, "BrandSoft");
        var ico = Icon("\uE81C", "Brand", 15);
        ico.HorizontalAlignment = HorizontalAlignment.Center;
        icoBox.Child = ico;
        DockPanel.SetDock(icoBox, Dock.Left);
        dock.Children.Add(icoBox);

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var title = Text(ep.Name + " · " + roleName, 13, "TextPrimary", true);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        info.Children.Add(title);
        var sub = Text(latestTime + " · 已保存主音量与静音（共 " + matchedFiles.Count + " 份快照）", 11, "TextSecondary");
        sub.Margin = new Thickness(0, 2, 0, 0);
        info.Children.Add(sub);
        dock.Children.Add(info);

        audioSnapshotPanel.Children.Add(dock);
    }

    Border BuildEndpointColumnCard(string title, string scopeText, int flow, string emptyMessage) {
        var card = new Border { Padding = new Thickness(18, 16, 18, 12) };
        card.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var panel = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var rightLbl = Text(scopeText, 12, "TextSecondary");
        DockPanel.SetDock(rightLbl, Dock.Right);
        header.Children.Add(rightLbl);
        header.Children.Add(Text(title, 15, "TextPrimary", true));
        panel.Children.Add(header);

        string[] roleNames = { "系统", "多媒体", "通信" };
        var flowRows = endpoints.Where(p => p.Value.Flow == flow).ToList();
        if (flowRows.Count == 0) {
            var empty = Text(emptyMessage, 12, "TextSecondary");
            empty.Margin = new Thickness(0, 14, 0, 12);
            panel.Children.Add(empty);
        } else {
            for (int i = 0; i < flowRows.Count; i++) {
                var rowItem = flowRows[i].Key;
                var ep = flowRows[i].Value;
                string roleName = ep.Role >= 0 && ep.Role < roleNames.Length ? roleNames[ep.Role] : "";

                var rowCard = new Border {
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Brushes.Transparent,
                    Background = Brushes.Transparent,
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 8),
                    Cursor = Cursors.Hand,
                    ToolTip = ep.Name + "  ·  " + roleName + "\n" + ep.Id
                };

                var dock = new DockPanel { LastChildFill = true, VerticalAlignment = VerticalAlignment.Center };

                var rightMetrics = new StackPanel {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0)
                };

                // Read-only volume progress bar (display only, never mutates live volume).
                double clamped = ep.Level < 0 ? 0 : (ep.Level > 1 ? 1 : ep.Level);
                var barGrid = new Grid {
                    Width = 64,
                    Height = 6,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                var track = new Border { CornerRadius = new CornerRadius(3) };
                BindBg(track, "SurfaceSubtle");
                var fill = new Border {
                    CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Width = Math.Round(64 * clamped)
                };
                BindBg(fill, ep.Mute ? "TextSecondary" : "Brand");
                barGrid.Children.Add(track);
                barGrid.Children.Add(fill);
                rightMetrics.Children.Add(barGrid);

                var pct = Text(Math.Round(clamped * 100) + "%", 12, "TextPrimary", true);
                pct.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
                pct.MinWidth = 34;
                pct.TextAlignment = TextAlignment.Right;
                pct.Margin = new Thickness(0, 0, 8, 0);
                rightMetrics.Children.Add(pct);

                rightMetrics.Children.Add(Badge(
                    ep.Mute ? "静音" : "未静音",
                    ep.Mute ? "WarningSurface" : "BrandSoft",
                    ep.Mute ? "Warning" : "Brand",
                    true));
                DockPanel.SetDock(rightMetrics, Dock.Right);
                dock.Children.Add(rightMetrics);

                var icoBox = new Border {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(9),
                    Margin = new Thickness(0, 0, 11, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                BindBg(icoBox, "BrandSoft");
                var ico = Icon(flow == 0 ? "\uE767" : "\uE720", "Brand", 15);
                ico.HorizontalAlignment = HorizontalAlignment.Center;
                icoBox.Child = ico;
                DockPanel.SetDock(icoBox, Dock.Left);
                dock.Children.Add(icoBox);

                var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var nameTb = Text(ep.Name, 13, "TextPrimary", true);
                nameTb.TextTrimming = TextTrimming.CharacterEllipsis;
                textStack.Children.Add(nameTb);
                var roleTb = Text(roleName + "  ·  默认设备", 11, "TextSecondary");
                roleTb.Margin = new Thickness(0, 2, 0, 0);
                textStack.Children.Add(roleTb);
                dock.Children.Add(textStack);

                rowCard.Child = dock;

                Item capturedItem = rowItem;
                rowCard.MouseLeftButtonDown += (s, e) => {
                    Rows.SelectedItem = capturedItem;
                    UpdateAudioSelection(capturedItem);
                };
                rowCard.MouseEnter += (s, e) => {
                    if (Rows.SelectedItem != capturedItem) {
                        rowCard.SetResourceReference(Border.BackgroundProperty, "RowHover");
                    }
                };
                rowCard.MouseLeave += (s, e) => {
                    if (Rows.SelectedItem != capturedItem) {
                        rowCard.Background = Brushes.Transparent;
                    }
                };

                audioRowCards[rowItem] = rowCard;
                panel.Children.Add(rowCard);
            }
        }

        card.Child = panel;
        return card;
    }

    void AudioPage(){
        endpoints.Clear();
        audioRowCards.Clear();
        var errors=new List<string>();
        for(int f=0;f<2;f++)for(int r=0;r<3;r++){
            try{
                var e=Endpoint.Access(f,r);
                var row=new Item(e.Name,f==0?"播放":"录音",e.Status,new[]{"系统","多媒体","通信"}[r]+"  ·  "+e.Id);
                endpoints.Add(row,e);
            }catch(Exception ex){errors.Add(ex.Message);}
        }

        // Keep Rows populated and synced for Tests.cs and Selected().
        var allRows = endpoints.Keys.ToList();
        Rows.ItemsSource = allRows;
        detailBuilder = item => UpdateAudioSelection(item);

        ShowCustomView();
        var customHost = PanelOf("CustomPage");
        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

        // Top Warning Banner
        var banner = new Border { Margin = new Thickness(0, 0, 0, 12) };
        banner.SetResourceReference(FrameworkElement.StyleProperty, "BannerWarning");
        var bannerRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var bannerIco = Icon("\uE7BA", "Warning", 14);
        bannerIco.Margin = new Thickness(0, 1, 8, 0);
        var bannerTxt = Text("暂停播放和录音，再恢复音量。仅记录 Windows 默认端点主音量与静音，不含 ASIO 或应用路由。", 12, "Warning");
        bannerTxt.TextWrapping = TextWrapping.Wrap;
        bannerRow.Children.Add(bannerIco);
        bannerRow.Children.Add(bannerTxt);
        banner.Child = bannerRow;
        root.Children.Add(banner);

        // Toolbar Row
        var toolDock = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 12) };
        var refreshBtn = Btn("刷新", () => Go(9), false, "\uE72C");
        refreshBtn.Margin = new Thickness(0);
        DockPanel.SetDock(refreshBtn, Dock.Right);
        toolDock.Children.Add(refreshBtn);

        var leftTools = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        leftTools.Children.Add(Btn("声音设置", () => ShellTool("mmsys.cpl"), false, "\uE767"));
        leftTools.Children.Add(Btn("应用音量", () => ShellTool("ms-settings:apps-volume"), false, "\uE9E9"));
        toolDock.Children.Add(leftTools);
        root.Children.Add(toolDock);

        // Dual-Column Equal Grid: Playback & Recording Devices
        var dualGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        dualGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dualGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var playCard = BuildEndpointColumnCard("播放设备", "输出", 0, "未读取到默认播放设备");
        playCard.Margin = new Thickness(0, 0, 14, 0);
        Grid.SetColumn(playCard, 0);
        dualGrid.Children.Add(playCard);

        var recCard = BuildEndpointColumnCard("录音设备", "输入", 1, "未读取到默认录音设备");
        Grid.SetColumn(recCard, 1);
        dualGrid.Children.Add(recCard);
        root.Children.Add(dualGrid);

        // Channel Snapshots Card
        var snapCard = new Border {
            Margin = new Thickness(0, 0, 0, 14),
            Padding = new Thickness(18, 14, 18, 14)
        };
        snapCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var snapOuter = new StackPanel();
        var snapHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var snapScope = Text("按设备及角色匹配", 12, "TextSecondary");
        DockPanel.SetDock(snapScope, Dock.Right);
        snapHeader.Children.Add(snapScope);
        snapHeader.Children.Add(Text("通道快照", 15, "TextPrimary", true));
        snapOuter.Children.Add(snapHeader);

        audioSnapshotPanel = new StackPanel();
        snapOuter.Children.Add(audioSnapshotPanel);
        snapCard.Child = snapOuter;
        root.Children.Add(snapCard);

        // Bottom ActionBar Card
        var actionCard = new Border { Padding = new Thickness(14, 10, 14, 10) };
        actionCard.SetResourceReference(FrameworkElement.StyleProperty, "CardBorder");
        var actionWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        actionWrap.Children.Add(Btn("备份所选通道", () => EndpointAction(false), true, "\uE74E"));
        actionWrap.Children.Add(Btn("还原所选通道", () => EndpointAction(true), false, "\uE81C"));
        actionWrap.Children.Add(Btn("查看快照目录", () => {
            if (!Directory.Exists(AudioDir)) throw new IOException("还没有通道快照。");
            Explore(AudioDir);
        }, false, "\uE838"));
        actionCard.Child = actionWrap;
        root.Children.Add(actionCard);

        customHost.Children.Add(root);

        if (allRows.Count > 0) {
            Rows.SelectedIndex = 0;
        }
        UpdateAudioSelection(Rows.SelectedItem as Item);

        Say("每种默认用途单独保存   ·   同一物理设备可能共用音量"+(errors.Count==0?"":"   ·   未读取 "+errors.Count+" 项"));
    }
    string AudioDir{get{return Path.Combine(DataDir,"Levels");}}
    void EndpointAction(bool restore){
        var e=endpoints[Selected()];
        var current=Endpoint.Access(e.Flow,e.Role);
        if(e.Id!=current.Id)throw new IOException("设备发生变化，请刷新列表。");
        if(Core.IsLinked(AudioDir))throw new IOException("快照目录不能是链接。");
        string pattern=e.Flow+"-"+e.Role+"-";
        if(!restore){
            Directory.CreateDirectory(AudioDir);
            string file=Path.Combine(AudioDir,pattern+DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff")+".txt");
            using(var output=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write)))output.WriteLine(current.Line);
            UpdateAudioSnapshots(Rows.SelectedItem as Item);
            Say("已保存   ·   "+e.Name+"   ·   "+current.Status);
            Toast("已保存通道快照 · "+e.Name);
            return;
        }
        if(!Directory.Exists(AudioDir))throw new IOException("请先备份设备音量。");
        var picker=new OpenFileDialog{Title="选择对应通道快照",InitialDirectory=AudioDir,Filter="音量记录|"+pattern+"*.txt",CheckFileExists=true};
        if(picker.ShowDialog(Win)!=true)return;
        var path=picker.FileName;
        if(!String.Equals(Path.GetDirectoryName(path),AudioDir,StringComparison.OrdinalIgnoreCase)||Core.IsLinked(path)||new FileInfo(path).Length>1024||!Path.GetFileName(path).StartsWith(pattern))throw new IOException("请选择本通道的快照。");
        var old=Endpoint.Parse(File.ReadAllText(path).Trim());
        if(old.Id!=e.Id)throw new IOException("所选快照属于不同的设备。");
        if(!Confirm(e.Name+"\n当前 "+current.Status+" → 还原至 "+old.Status+"（音量 "+Math.Round(old.Level*100)+"%）\n可能改变麦克风静音或输出音量。请先暂停播放并摘下耳机。确定继续？"))return;
        try{Endpoint.Access(e.Flow,e.Role,old);}catch{Endpoint.Access(e.Flow,e.Role,current);throw;}
        Go(9);Say("已还原选定设备的音量和静音状态");Toast("已还原选定设备的音量和静音状态");
    }
}
}