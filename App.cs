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
using System.Threading.Tasks;
using System.Net;
using System.Text.RegularExpressions;
using Forms=System.Windows.Forms;
[assembly:AssemblyTitle("声熠工具箱")]
[assembly:AssemblyCompany("余音 / zhuzm")]
[assembly:AssemblyProduct("VoxGleam Kit")]
[assembly:AssemblyCopyright("© 2026 余音 / zhuzm")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Yuyin {
internal partial class App {
    [STAThread] static void Main(){
        var app=new Application();
        try{
            System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(System.Windows.Threading.Dispatcher.CurrentDispatcher));
            var ui=new App(new Core());
            app.Run(ui.Win);
        }catch(Exception ex){MessageBox.Show(ex.Message,"声熠工具箱");}
    }
    internal Window Win;
    internal Core C;
    T Get<T>(string s) where T:class{return Win.FindName(s) as T;}
    TextBlock Txt(string name){return Get<TextBlock>(name);}
    Panel PanelOf(string s){return Get<Panel>(s);}
    internal ListView Rows;
    TextBox Edit;
    readonly List<Button> links=new List<Button>();
    static Brush ColorOf(string color){return (Brush)new BrushConverter().ConvertFrom(color);}
    static TextBlock Text(string s,int size,string color,bool bold=false){
        return new TextBlock{Text=s,Foreground=ColorOf(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock Icon(string s,string color){var t=Text(s,17,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;}
    void Error(Exception ex){
        Say("操作未完成");
        MessageBox.Show(Win,ex is UnauthorizedAccessException?"访问被拒绝。请检查文件权限，必要时以管理员身份重新打开。\n"+ex.Message:ex.Message,"声熠工具箱",MessageBoxButton.OK,MessageBoxImage.Warning);
    }
    void Run(Action a){try{a();}catch(Exception ex){Error(ex);}}
    bool Confirm(string s){return MessageBox.Show(Win,s,"确认操作",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;}
    void Notice(string s){MessageBox.Show(Win,s,"声熠工具箱",MessageBoxButton.OK,MessageBoxImage.Information);}
    Button Btn(string title,Action action,bool primary=false){
        var b=new Button{Content=title,VerticalAlignment=VerticalAlignment.Center};
        if(!primary){b.Background=ColorOf("#E0ECE8");b.Foreground=ColorOf("#146254");}
        b.Click+=(s,e)=>Run(action);
        return b;
    }
    void Tool(string label,Action a,bool main=false){PanelOf("Toolbar").Children.Add(Btn(label,a,main));}
    void Do(string label,Action a,bool main=false){PanelOf("Actions").Children.Add(Btn(label,a,main));}
    internal void Say(string s){Txt("Status").Text=s;Txt("Status").ToolTip=s;}
    static readonly string[] titles={"工作台","插件列表","扫描重置","播放器备份","备份记录","Hosts 编辑","宿主网络","系统工具","资源中心","系统通道","插件清理"};
    static readonly string[] icons={"\uE80F","\uE74C","\uE72C","\uE8B7","\uE81C","\uE70F","\uE968","\uE713","\uE896","\uE767","\uE74D"};
    static readonly string[] subs={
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
        "检查本机厂商目录。建议先使用厂商卸载器，再按需隔离残留。不会批量删除注册表、预设或授权。"};
    int page=-1,generation;
    bool admin,dirty,loading;
    List<Item> plugins;
    string custom;
    int skipped;
    TextBox search;
    ComboBox filter;
    internal App(Core core){
        C=core;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))Win=(Window)XamlReader.Load(stream);
        var verAttr=(AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(Assembly.GetExecutingAssembly(),typeof(AssemblyInformationalVersionAttribute));
        string ver=verAttr!=null&&!String.IsNullOrWhiteSpace(verAttr.InformationalVersion)?verAttr.InformationalVersion:Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        Txt("VersionLabel").Text="v"+ver+"    ·    Windows x64";
        Win.MaxHeight=SystemParameters.WorkArea.Height;
        Win.MaxWidth=SystemParameters.WorkArea.Width;
        Rows=Get<ListView>("Rows");Edit=Get<TextBox>("Editor");
        Edit.TextChanged+=(s,e)=>{if(!loading&&page==5){dirty=true;Say("有未保存的改动");}};
        Win.Closing+=(s,e)=>{if(restarting){e.Cancel=true;Say("音频服务重启中，请等待完成。");return;}if(!Leave())e.Cancel=true;};
        Rows.SelectionChanged+=(s,e)=>ShowInfo();
        Rows.MouseDoubleClick+=(s,e)=>Run(()=>{if(Rows.SelectedItem==null)return;if(page==8)OpenResource();else if(page!=6&&page!=9)OpenFolder();});
        admin=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        var adminBtn=Get<Button>("Elevate");
        adminBtn.Content=admin?"管理员模式":"以管理员身份重开";
        adminBtn.IsEnabled=!admin;
        adminBtn.Click+=(s,e)=>Run(()=>{
            if(!Leave())return;
            var start=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location){UseShellExecute=true,Verb="runas"};
            if(Process.Start(start)!=null){dirty=false;Win.Close();}
        });
        foreach(int i in new[]{0,8,1,2,10,3,4,9,5,6,7}){
            int index=i;
            if(i==1||i==5){
                var caption=Text(i==1?"音频管理":"系统工具",11,"#92ADA6");
                caption.Margin=new Thickness(15,11,0,6);PanelOf("Nav").Children.Add(caption);
            }
            var button=Btn("",()=>Go(index));
            var p=new StackPanel{Orientation=Orientation.Horizontal};
            var ico=Icon(icons[i],"White");ico.Margin=new Thickness(0,0,14,0);ico.Width=21;
            p.Children.Add(ico);p.Children.Add(Text(titles[i],14,"White"));p.Width=130;
            button.Tag=i;button.Content=p;button.Padding=new Thickness(10,8,10,8);button.Margin=new Thickness(0,0,0,2);
            PanelOf("Nav").Children.Add(button);links.Add(button);
        }
        Win.Closed+=(s,e)=>{if(download!=null)download.Cancel();};
        Go(0);
    }
    bool Leave(){if(download!=null){Say("下载中，请等待或取消下载再离开。");return false;}return !dirty||Confirm("放弃尚未保存的 Hosts 改动？");}
    void Metric(string label,string number,string tip,int index){
        var border=new Border{Style=(Style)Win.FindResource("card"),Margin=new Thickness(index==0?0:6,0,index==2?0:6,0)};
        var p=new StackPanel();
        p.Children.Add(Text(label,13,index==0?"#E4F7F0":"#4F6B65"));
        var count=Text(number,30,index==0?"White":"#183E38",true);count.Margin=new Thickness(0,4,0,5);p.Children.Add(count);
        p.Children.Add(Text(tip,12,index==0?"#DAF2EB":"#71857F"));
        if(index==0){border.Background=ColorOf("#156E60");border.BorderBrush=border.Background;}
        border.Child=p;PanelOf("Metrics").Children.Add(border);
    }
    void Shortcut(int n,string label,string desc,string action){
        var grid=new DockPanel{LastChildFill=true,VerticalAlignment=VerticalAlignment.Center};
        var icon=new Border{Child=Icon(icons[n],"#217A68"),Width=39,Height=39,Background=ColorOf("#EAF4EF"),CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,14,0)};
        ((TextBlock)icon.Child).HorizontalAlignment=HorizontalAlignment.Center;
        grid.Children.Add(icon);
        var b=Btn(action,()=>Go(n),n==1);b.Margin=new Thickness(0);b.MinWidth=96;DockPanel.SetDock(b,Dock.Right);grid.Children.Add(b);
        var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center};p.Children.Add(Text(label,14,"#183633",true));
        var t=Text(desc,12,"#647973");t.Margin=new Thickness(0,4,0,0);p.Children.Add(t);grid.Children.Add(p);
        PanelOf("Quick").Children.Add(new Border{Child=grid,BorderBrush=ColorOf("#ECF0EE"),BorderThickness=new Thickness(0,n==1?0:1,0,0)});
    }
    void Home(){
        PanelOf("Quick").Children.Clear();PanelOf("Metrics").Children.Clear();
        var versions=C.Profiles().Where(r=>r.Key!="Scan").ToList();
        Metric("宿主配置",versions.Count.ToString(),versions.Count==0?"未检测到配置":versions.Count>3?"查看扫描重置页":String.Join(" · ",versions.Select(x=>x.Name.Replace("Studio One ","S1 ").Replace("Fender Studio Pro ","Pro "))),0);
        Metric("播放器配置",C.Music().Count(r=>r.Paths.Length>0)+" / 4","本机可备份的播放器",1);
        Metric("本地备份",C.History().Count.ToString(),"可恢复的配置快照",2);
        Shortcut(1,"查找或停用插件","查看安装路径，筛选 Waves 和已停用的插件。","查看插件");
        Shortcut(2,"让宿主重新扫描","备份并重置当前版本的插件扫描记录。","选择版本");
        Shortcut(3,"备份播放器设置","支持网易云音乐、QQ 音乐、酷狗和全民 K 歌。","选择应用");
        Shortcut(4,"恢复之前的设置","按时间查看本机备份，检查文件后再恢复。","查看备份");
        Txt("Sub").Text=Branding("# 欢迎=",subs[0]);
        Say(Branding("# 公告=","本地运行   ·   无后台服务   ·   可在资源中心管理下载和个人链接"));
    }
    internal void Go(int n){
        if(!Leave())return;
        dirty=false;page=n;generation++;
        for(int i=0;i<links.Count;i++){
            var btn=links[i];bool selected=(int)btn.Tag==n;btn.Background=ColorOf(selected?"#265047":"Transparent");
            foreach(TextBlock t in ((Panel)btn.Content).Children)t.Foreground=ColorOf(selected?"#ACF3D3":"#D1E1DD");
        }
        Txt("Heading").Text=titles[n];Txt("Sub").Text=subs[n];
        PanelOf("Home").Visibility=n==0?Visibility.Visible:Visibility.Collapsed;
        PanelOf("Detail").Visibility=n==0||n==7?Visibility.Collapsed:Visibility.Visible;
        Get<ScrollViewer>("UtilityScroll").Visibility=n==7?Visibility.Visible:Visibility.Collapsed;
        PanelOf("Toolbar").Children.Clear();PanelOf("Actions").Children.Clear();
        Edit.Visibility=n==5?Visibility.Visible:Visibility.Collapsed;Rows.Visibility=n==5?Visibility.Collapsed:Visibility.Visible;
        Rows.ItemsSource=null;Rows.SelectionMode=n==1?SelectionMode.Extended:SelectionMode.Single;Txt("Empty").Text="";Txt("Info").Text="";Say("就绪");
        if(n==0){Home();return;}
        var cols=((GridView)Rows.View).Columns;
        string[] h=n==6?new[]{"进程","PID","状态","远端地址"}:n==4?new[]{"备份对象","日期","时间","快照目录"}:new[]{"名称","类型","状态","位置"};
        for(int i=0;i<4;i++)cols[i].Header=h[i];
        if(n==7){SystemPage();return;}
        if(n==8){ResourcesPage();return;}
        if(n==9){AudioPage();return;}
        if(n==10){CleanupPage();return;}
        if(n==1){PluginPage();return;}
        if(n==5){HostsPage();return;}
        Tool("刷新",()=>Go(n));
        if(n==2){
            Fill(C.Profiles(),"未找到支持的宿主配置，请先运行一次宿主。");
            Do("备份并重置",()=>ConfigAction(2),true);
            Do("打开配置目录",OpenFolder);
            Do("扫描说明",()=>Notice("Studio One 仅处理插件扫描和屏蔽记录。Cubase 13–15 仅处理已知 VST 列表和黑名单 XML，不移动整个偏好目录。\n\n重启宿主并启用启动扫描。如仍缺插件，请在「视图 → 插件管理器」中重置屏蔽列表并清除插件设置。共享扫描器会影响多个版本，请单独确认。"));
            Say("不会启动或强制关闭音频软件");
        }
        if(n==3){
            Fill(C.Music(),"未找到配置");Do("备份所选",()=>ConfigAction(3),true);Do("打开配置目录",OpenFolder);Do("查看备份",()=>Go(4));
            Say("仅备份指定的配置文件，不复制音乐、缓存或曲库");
        }
        if(n==4){
            Fill(C.History(),"暂无备份，完成首次备份后会在这里显示。");Do("恢复所选",()=>ConfigAction(4),true);Do("打开备份目录",OpenFolder);
            Say("备份路径   ·   "+C.Store);
        }
        if(n==6){
            Tool("程序联网控制",ProgramRules,true);Tool("防火墙管理",()=>ShellTool("firewall.cpl"));Tool("网络适配器",()=>ShellTool("ncpa.cpl"));
            Fill(Network.Inspect(),"未检测到正在运行的 Studio One 或 Studio Pro。");
            Do("打开资源监视器",()=>Process.Start(Path.Combine(Environment.SystemDirectory,"resmon.exe")),true);
            Say("上次检查   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   不含 UDP、IPv6 和历史连接");
        }
    }
    void ShowInfo(){
        var item=Rows.SelectedItem as Item;
        if(page==9&&item!=null){Txt("Info").Text=item.Name+"  ·  "+item.Location;Txt("Info").ToolTip=Txt("Info").Text;return;}
        if(page==8&&item!=null){Txt("Info").Text=item.Location;Txt("Info").ToolTip=item.Location;return;}
        string value=item==null?"请选择一行查看详情":item.Location;
        if(item!=null&&item.Paths!=null)value+="\n"+(item.Paths.Length>0?String.Join("  ·  ",item.Paths.Select(Path.GetFileName)):"无匹配文件");
        if(page==1&&Rows.SelectedItems.Count>1)value="已选择 "+Rows.SelectedItems.Count+" 项，停用和恢复仅作用于选中项。";
        Txt("Info").Text=value;Txt("Info").ToolTip=value;
    }
    void Fill(List<Item> list,string empty){
        Rows.ItemsSource=list;Txt("Empty").Text=list.Count==0?empty:"";
        ShowInfo();
    }
    Item Selected(){
        var x=Rows.SelectedItem as Item;
        if(x==null)throw new IOException("请先选中要操作的一项。");
        return x;
    }
    void OpenFolder(){
        var r=Selected();string dir=r.Location;
        if(!Directory.Exists(dir)&&!File.Exists(dir))throw new IOException("路径不存在，请刷新后重试。");
        Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),(page==1?"/select,":"")+"\""+dir+"\"");
    }
    void ConfigAction(int n){
        var row=Selected();
        if(row.Paths.Length==0)throw new IOException("未找到匹配的配置文件，当前无需操作。");
        if(n==4&&row.Key=="Hosts"&&!admin)throw new IOException("请以管理员身份重开后恢复 Hosts。");
        C.CheckClosed(row.Key);
        string verb=n==2?"备份并移出扫描记录":n==3?"备份配置":"恢复配置";
        string tip=n==2?"重启后请让宿主扫描插件。":n==3?"仅保存到本机。":"同名配置将被替换，替换前会保存一份快照。";
        if(!Confirm(verb+"  ·  "+row.Name+"\n\n"+row.Location+"\n"+String.Join("\n",row.Paths.Select(Path.GetFileName))+"\n\n"+tip))return;
        if(n==2)C.Reset(row);
        if(n==3)C.Save(row.Key,row.Paths);
        if(n==4)C.Restore(row);
        Go(4);Say(row.Name+"   ·   "+verb+"成功"+(n==2?"，请重新启动宿主并扫描。":""));
    }
    void PluginPage(){
        search=new TextBox{Width=151,Padding=new Thickness(8,7,8,7),VerticalContentAlignment=VerticalAlignment.Center,BorderBrush=ColorOf("#C1D4CD"),ToolTip="按名称或路径筛选",Margin=new Thickness(0,0,8,0)};
        filter=new ComboBox{ItemsSource=new[]{"全部格式","VST3","CLAP","DLL 候选","Waves","已停用"},Width=115,SelectedIndex=0,Padding=new Thickness(8,7,8,7),Margin=new Thickness(0,0,8,0)};
        var label=Text("搜索  ",13,"#47645C");PanelOf("Toolbar").Children.Add(label);
        PanelOf("Toolbar").Children.Add(search);PanelOf("Toolbar").Children.Add(filter);
        search.TextChanged+=(s,e)=>Filter();filter.SelectionChanged+=(s,e)=>Filter();
        Tool("重新扫描",Scan);Tool("添加目录",()=>{
            using(var pick=new Forms.FolderBrowserDialog{ShowNewFolderButton=false,Description="选一个专用插件目录，仅查看，本次会话有效。"}){
                if(pick.ShowDialog()!=Forms.DialogResult.OK)return;
                var dir=pick.SelectedPath;
                if(dir==Path.GetPathRoot(dir)||dir.StartsWith(@"\\")||Core.IsLinked(dir))throw new IOException("请选本地插件子目录。");
                custom=dir;Scan();
            }
        });
        Tool("Waves",()=>{search.Clear();filter.SelectedIndex=4;});Tool("全选",()=>Rows.SelectAll());
        Do("打开所在位置",OpenFolder,true);Do("停用 / 恢复",Toggle);Do("复制路径",()=>{Clipboard.SetText(Selected().Location);Say("已复制完整路径");});
        Do("Waves 卸载说明",()=>{if(Confirm("彻底卸载请使用 Waves Central → Settings → Maintenance，选择产品或版本。\n\n要在浏览器中打开 Waves 官方说明吗？"))Process.Start(new ProcessStartInfo("https://www.waves.com/support/how-to-uninstall-waves-products"){UseShellExecute=true});});
        Scan();
    }
    internal async void Scan(){
        int current=++generation;
        string path=custom;
        plugins=null;Fill(new List<Item>(),"正在扫描本机插件目录…");Say("仅读取文件名和路径");
        try{
            int missing=0;
            var result=await Task.Run(()=>C.Plugins(path,out missing));
            if(current!=generation)return;
            plugins=result;skipped=missing;Filter();
        }catch(Exception ex){if(current==generation)Error(ex);}
    }
    void Filter(){
        if(plugins==null||page!=1)return;
        string q=search.Text.Trim();
        int mode=filter.SelectedIndex;
        var hits=plugins.Where(x=>(x.Location.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)&&
            (mode==0||(mode>0&&mode<4&&x.Type==(string)filter.SelectedItem)||(mode==4&&
            (x.Name.StartsWith("WaveShell",StringComparison.OrdinalIgnoreCase)||x.Location.IndexOf(@"\Waves\",StringComparison.OrdinalIgnoreCase)>=0))||
            (mode==5&&x.Key=="off"))).ToList();
        Fill(hits,"没有匹配项，请更换筛选条件或添加插件目录。");
        Say("显示 "+hits.Count+" / "+plugins.Count+" 项   ·   跳过 "+skipped+" 项   ·   自选目录仅查看"+(custom!=null?"   ·   "+custom:""));
    }
    void Toggle(){
        var row=Selected();
        var group=Rows.SelectedItems.Cast<Item>().ToArray();
        if(group.Any(x=>x.Key!=row.Key))throw new IOException("请分别选择要停用或恢复的插件。");
        bool enable=row.Key=="off";
        string msg=enable?"恢复原始扩展名":"追加 .yuyin-off 后缀，宿主可能无法再加载该插件";
        if(!enable&&group.Any(x=>x.Type=="DLL 候选"))msg+="。\nDLL 可能是共享依赖，请确认它是独立的 VST2 插件";
        if(!enable&&group.Any(x=>x.Name.StartsWith("WaveShell",StringComparison.OrdinalIgnoreCase)))msg+="。\n这个 WaveShell 可能关联多个 Waves 效果器";
        string preview=group.Length==1?row.Location:String.Join("\n",group.Take(8).Select(x=>x.Name))+(group.Length>8?"\n…":"");
        if(!Confirm(msg+"\n\n"+preview+"\n\n请关闭所有音频软件。确定处理所选的 "+group.Length+" 项？"))return;
        C.Toggle(group);Scan();Notice("操作完成。请重启宿主并重新扫描。");
    }
}
}
