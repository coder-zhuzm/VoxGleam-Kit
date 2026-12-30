using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace Yuyin {
internal partial class App {
    internal static void ShellTool(string name,string args=""){
        string path=ToolPath(name);
        Process.Start(new ProcessStartInfo(path,args){UseShellExecute=true});
    }
    internal static string ToolPath(string name){
        if(name.StartsWith("ms-settings:"))return name;
        return Path.Combine(name=="regedit.exe"?Environment.GetFolderPath(Environment.SpecialFolder.Windows):Environment.SystemDirectory,name);
    }
    static void Explore(string location){
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+location+"\""){UseShellExecute=true});
    }
    void Section(string title,string[] options,string[] glyphs,Action[] operations){
        var group=new Border{Margin=new Thickness(0,0,2,12),Padding=new Thickness(18,16,10,10)};
        group.SetResourceReference(FrameworkElement.StyleProperty,"CardBorder");
        var panel=new StackPanel();
        var h=Text(title,14,"TextPrimary",true);h.Margin=new Thickness(2,0,0,12);panel.Children.Add(h);
        var grid=new UniformGrid{Columns=4};
        for(int i=0;i<options.Length;i++){
            Action op=operations[i];
            string glyph=glyphs!=null&&i<glyphs.Length?glyphs[i]:"\uE713";
            var tile=new Button{
                Padding=new Thickness(12,10,12,10),
                Margin=new Thickness(0,0,8,8),
                MinHeight=42,
                HorizontalContentAlignment=HorizontalAlignment.Left,
                VerticalContentAlignment=VerticalAlignment.Center
            };
            tile.SetResourceReference(FrameworkElement.StyleProperty,"SubtleBtn");
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            var ico=Icon(glyph,"Brand",15);
            ico.Margin=new Thickness(0,1,9,0);
            var lbl=Text(options[i],13,"TextPrimary");
            lbl.TextTrimming=TextTrimming.CharacterEllipsis;
            row.Children.Add(ico);
            row.Children.Add(lbl);
            tile.Content=row;
            tile.ToolTip=options[i];
            tile.Click+=(s,e)=>Run(op);
            grid.Children.Add(tile);
        }
        panel.Children.Add(grid);group.Child=panel;PanelOf("Utility").Children.Add(group);
    }
    void SystemPage(){
        PanelOf("Utility").Children.Clear();
        Section("声音与录音",
            new[]{"声音设置","音量合成器","混音器选项","麦克风权限","重启音频服务","Studio 优先级","系统通道","设备管理器"},
            new[]{"\uE767","\uE9E9","\uE9E9","\uE720","\uE72C","\uE7F4","\uE767","\uE713"},
            new Action[]{()=>ShellTool("mmsys.cpl"),()=>ShellTool("sndvol.exe"),()=>ShellTool("ms-settings:apps-volume"),()=>ShellTool("ms-settings:privacy-microphone"),RestartAudio,Priority,()=>Go(9),()=>ShellTool("devmgmt.msc")});
        Section("性能与桌面",
            new[]{"高性能 / 还原","电源和睡眠","右键菜单管理","刷新资源管理器","任务管理器","控制面板","应用和功能","系统设置"},
            new[]{"\uE7E8","\uE7E8","\uE8FD","\uE72C","\uE7F4","\uE713","\uE7B8","\uE713"},
            new Action[]{PowerPlan,()=>ShellTool("ms-settings:powersleep"),ContextMenuMode,RefreshShell,()=>ShellTool("taskmgr.exe"),()=>ShellTool("control.exe"),()=>ShellTool("ms-settings:appsfeatures"),()=>ShellTool("ms-settings:about")});
        Section("网络与权限",
            new[]{"程序联网控制","防火墙管理","网络适配器","安全中心","用户账户控制","注册表编辑器","宿主连接","高级防火墙"},
            new[]{"\uE968","\uEA18","\uE839","\uEA18","\uEA18","\uE8FD","\uE968","\uEA18"},
            new Action[]{ProgramRules,()=>ShellTool("firewall.cpl"),()=>ShellTool("ncpa.cpl"),()=>ShellTool("ms-settings:windowsdefender"),()=>ShellTool("UserAccountControlSettings.exe"),()=>ShellTool("regedit.exe"),()=>Go(6),()=>ShellTool("WF.msc")});
        Section("常用目录",
            new[]{"此电脑","临时文件","程序数据","下载目录"},
            new[]{"\uE7F4","\uE838","\uE838","\uE896"},
            new Action[]{()=>Explore("shell:MyComputerFolder"),()=>Explore(Path.GetTempPath().TrimEnd('\\')),()=>Explore(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)),()=>Explore("shell:Downloads")});
        Get<ScrollViewer>("UtilityScroll").ScrollToTop();
        Say("涉及权限、安全与网卡的开关由 Windows 确认。录音期间请勿重启音频服务。");
    }
    internal int Choice(string heading,string prompt,params string[] choices){
        return Motion.ShowChoice(Win,heading,prompt,choices);
    }
    void Priority(){
        var names=new[]{"Studio One","Studio Pro","Fender Studio Pro"};
        var ids=names.SelectMany(x=>Process.GetProcessesByName(x)).ToList();
        try{
            if(ids.Count==0){Notice("请先打开 Studio One 或 Studio Pro。");return;}
            int act=Choice("宿主进程优先级","仅作用于当前进程，重启宿主后由系统重新分配。\n"+String.Join("\n",ids.Select(x=>x.ProcessName+" · "+x.Id+" · "+x.PriorityClass)),"高于正常","正常","高");
            if(act<0)return;
            var set=new[]{ProcessPriorityClass.AboveNormal,ProcessPriorityClass.Normal,ProcessPriorityClass.High}[act];
            foreach(var proc in ids)proc.PriorityClass=set;
            Say("已更新 "+ids.Count+" 个进程的优先级 · "+set);
        }finally{foreach(var proc in ids)proc.Dispose();}
    }
    [DllImport("powrprof.dll")]static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr value);
    [DllImport("powrprof.dll")]static extern uint PowerSetActiveScheme(IntPtr root,ref Guid scheme);
    [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr ptr);
    internal static Guid CurrentPlan(){
        IntPtr value;uint rc=PowerGetActiveScheme(IntPtr.Zero,out value);
        if(rc!=0)throw new System.ComponentModel.Win32Exception((int)rc);
        try{return (Guid)Marshal.PtrToStructure(value,typeof(Guid));}finally{LocalFree(value);}
    }
    internal string DataDir{get{return Path.GetDirectoryName(C.Store);}}
    void PowerPlan(){
        var hi=new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        var now=CurrentPlan();string file=Path.Combine(DataDir,"power-plan.txt");
        var dest=hi;
        if(Core.IsLinked(file))throw new IOException("不支持链接目录。");
        if(now==hi&&(!File.Exists(file)||!Guid.TryParse(File.ReadAllText(file),out dest))){
            Notice("当前已是高性能模式，没有上次切换记录。请在电源选项中选择其他方案。");ShellTool("powercfg.cpl");return;
        }
        if(!Confirm(now==hi?"恢复工具箱上次记录的电源方案？":"切换为高性能模式？耗电和发热可能增加。再次点击可恢复原方案。"))return;
        if(now!=hi){Directory.CreateDirectory(DataDir);File.WriteAllText(file,now.ToString());}
        uint code=PowerSetActiveScheme(IntPtr.Zero,ref dest);
        if(code!=0||CurrentPlan()!=dest)throw new IOException("此设备没有对应的电源方案或当前策略不允许切换，请在系统电源设置中检查。");
        Say(now==hi?"已还原原电源方案":"已切换至高性能模式");
    }
    [DllImport("shell32.dll")]static extern void SHChangeNotify(uint ev,uint flags,IntPtr a,IntPtr b);
    void RefreshShell(){
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
        Say("已通知 Windows 刷新外壳。若界面没有更新，可在任务管理器中重启 Windows 资源管理器。");
    }
    void ContextMenuMode(){
        int build;var version=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","") as string;
        if(!Int32.TryParse(version,out build)||build<22000){Notice("此功能只适用于 Windows 11。Windows 10 默认使用经典菜单。");return;}
        const string cls=@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        const string sub=cls+@"\InprocServer32";
        const string flag="VoxGleamKitCreated";
        bool exists;
        using(var k=Registry.CurrentUser.OpenSubKey(cls)){
            exists=k!=null;
            if(exists&&(!Object.Equals(k.GetValue(flag),1)||k.GetSubKeyNames().Length!=1||k.ValueCount!=1))throw new IOException("存在非本工具创建的配置，已保留。");
        }
        if(!Confirm((exists?"还原 Windows 11 默认右键菜单？":"尝试切换为经典右键菜单？部分新版 Windows 可能忽略该项。")+"\n只修改当前用户的菜单选项。注销再登录后生效。"))return;
        if(!exists){
            using(var k=Registry.CurrentUser.CreateSubKey(cls))k.SetValue(flag,1);
            using(var k=Registry.CurrentUser.CreateSubKey(sub))k.SetValue("","");
        }else{
            using(var k=Registry.CurrentUser.OpenSubKey(sub)){
                if(k==null||k.SubKeyCount!=0||k.ValueCount!=1||!Object.Equals(k.GetValue(""),""))throw new IOException("检测到其他更改，已保留。");
            }
            Registry.CurrentUser.DeleteSubKey(sub);
            Registry.CurrentUser.DeleteSubKey(cls);
        }
        RefreshShell();Say("已更新当前用户的菜单偏好，请保存工作并在方便时注销再登录。");
    }
    bool restarting;
    async void RestartAudio(){
        if(restarting)return;
        if(!admin){Notice("请先用右上角按钮以管理员身份重开。");return;}
        if(!Confirm("会暂时中断播放、录音和通话。请先保存工程并关闭音频软件。确定重启 Windows 音频及终结点服务？"))return;
        restarting=true;Say("正在重启音频服务，请稍候…");
        try{
            C.CheckClosed("Audio");
            await Task.Run((Action)RestartServices);
            Say("音频服务已恢复运行");Notice("Windows 音频服务已重新启动。");
        }catch(Exception ex){Error(ex);}finally{restarting=false;}
    }
    static void RestartServices(){
        using(var audio=new ServiceController("Audiosrv"))
        using(var builder=new ServiceController("AudioEndpointBuilder")){
            var pair=new[]{audio,builder};
            foreach(var service in pair){
                if(service.Status!=ServiceControllerStatus.Running)throw new IOException("有音频服务未处于运行状态，请先检查 Windows 服务。");
                foreach(var dep in service.DependentServices)using(dep)
                    if(dep.Status!=ServiceControllerStatus.Stopped&&!dep.ServiceName.Equals("Audiosrv",StringComparison.OrdinalIgnoreCase))throw new IOException("存在正在使用的其他依赖服务，已取消。");
            }
            var changed=new Stack<ServiceController>();
            var timeout=TimeSpan.FromSeconds(15);
            try{
                foreach(var s in pair){s.Stop();changed.Push(s);s.WaitForStatus(ServiceControllerStatus.Stopped,timeout);}
            }finally{
                var failed=new List<string>();
                foreach(var s in changed)try{
                    s.Refresh();if(s.Status==ServiceControllerStatus.StopPending)s.WaitForStatus(ServiceControllerStatus.Stopped,timeout);
                    if(s.Status==ServiceControllerStatus.Stopped)s.Start();s.WaitForStatus(ServiceControllerStatus.Running,timeout);
                }catch{failed.Add(s.ServiceName);}
                if(failed.Count>0)throw new IOException("请在 services.msc 检查这些服务是否恢复运行："+String.Join("、",failed));
            }
        }
    }
    void ProgramRules(){
        int choice=Choice("程序联网控制","可以为自己选择的本地应用暂停出站联网，或撤销由本工具创建的限制。不会更改系统防火墙开关。","选择本地应用","在 Windows 中管理已有规则");
        if(choice<0)return;
        if(choice==1){ShellTool("WF.msc");return;}
        var dialog=new OpenFileDialog{Filter="应用程序 (*.exe)|*.exe",CheckFileExists=true,Multiselect=false};
        if(dialog.ShowDialog(Win)!=true)return;
        string path=Path.GetFullPath(dialog.FileName);
        if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||path.StartsWith(@"\\")||Core.IsLinked(path)||path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\",StringComparison.OrdinalIgnoreCase))throw new IOException("请选择本地的非系统应用。");
        if(!admin){Notice("修改规则需要管理员权限，请在右上角重开。");return;}
        string id;
        using(var hash=System.Security.Cryptography.SHA256.Create())
            id="VoxGleamKit | "+Path.GetFileName(path)+" | "+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant()))).Substring(0,23);
        dynamic fw=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2",true));
        const string owner="VoxGleam Kit / outbound";
        bool exists=false;
        foreach(dynamic r in fw.Rules){
            if(!String.Equals((string)r.Name,id,StringComparison.OrdinalIgnoreCase))continue;
            if(exists||r.Description!=owner||r.Direction!=2||r.Action!=0||!String.Equals((string)r.ApplicationName,path,StringComparison.OrdinalIgnoreCase))
                throw new IOException("同名规则已有其他配置，请在高级防火墙中检查。");
            exists=true;
        }
        if(!Confirm(path+"\n\n"+(exists?"撤销本工具添加的出站阻止规则？其他防火墙策略不变。":"为此应用添加 Windows 防火墙出站阻止规则？此规则持续生效，可能中断同步及更新。再次选择同一文件可撤销。")))return;
        if(exists)fw.Rules.Remove(id);
        else{
            dynamic rule=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FWRule",true));
            rule.Name=id;rule.Description=owner;rule.ApplicationName=path;rule.Direction=2;rule.Profiles=7;rule.Action=0;rule.Enabled=true;
            fw.Rules.Add(rule);
        }
        Say(exists?"已撤销该应用的工具箱规则":"已创建该应用的出站规则，实际生效取决于系统策略。");
    }
}
}
