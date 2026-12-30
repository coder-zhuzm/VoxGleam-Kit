using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Net.Http;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Yuyin {
internal static class Catalog {
    internal static readonly string[] Types={"全部分类","首页推荐","宿主机架","插件效果","声卡驱动","常用软件","更多功能"};
    internal static readonly string[] Defaults={
            "首页推荐|PreSonus 技术支持|https://support.presonus.com/",
            "首页推荐|Steinberg 帮助中心|https://helpcenter.steinberg.de/",
            "首页推荐|Waves 技术支持|https://www.waves.com/support",
            "宿主机架|Fender Studio Pro|https://www.fender.com/products/fender-studio-pro",
            "宿主机架|REAPER|https://www.reaper.fm/download.php",
            "宿主机架|Cubase|https://www.steinberg.net/cubase/",
            "宿主机架|Ableton Live|https://www.ableton.com/en/download/",
            "宿主机架|FL Studio|https://www.image-line.com/fl-studio-download/",
            "插件效果|Waves Central|https://www.waves.com/downloads/central",
            "插件效果|FabFilter|https://www.fabfilter.com/download",
            "插件效果|Native Access|https://www.native-instruments.com/en/specials/native-access-2/",
            "插件效果|Voxengo SPAN|https://www.voxengo.com/product/span/",
            "插件效果|TDR Nova|https://www.tokyodawn.net/tdr-nova/",
            "声卡驱动|迷笛 MIDIPLUS|https://midiplus.com/support.aspx?id=1",
            "声卡驱动|Focusrite|https://downloads.focusrite.com/",
            "声卡驱动|RME|https://www.rme-audio.de/downloads.html",
            "声卡驱动|ASIO4ALL|https://www.asio4all.org/",
            "声卡驱动|PreSonus|https://www.presonus.com/",
            "常用软件|Audacity|https://www.audacityteam.org/download/windows/",
            "常用软件|OBS Studio|https://obsproject.com/download",
            "常用软件|foobar2000|https://www.foobar2000.org/download",
            "更多功能|VB-CABLE|https://vb-audio.com/Cable/",
            "更多功能|LatencyMon|https://www.resplendence.com/latencymon",
            "更多功能|Room EQ Wizard|https://www.roomeqwizard.com/"
    };
    internal static Uri Link(string link){
        Uri addr;
        if(!Uri.TryCreate(link,UriKind.Absolute,out addr)||addr.Scheme!="https"||addr.IsLoopback||addr.UserInfo!=""||addr.HostNameType!=UriHostNameType.Dns||link.Any(Char.IsControl)||link.Contains("\\")||link.Contains("\""))throw new InvalidDataException("资源仅支持 HTTPS 域名链接。");
        return addr;
    }
    internal static List<Item> Parse(IEnumerable<string> lines){
        var result=new List<Item>();int n=0;
        foreach(string line in lines){
            n++;if(String.IsNullOrWhiteSpace(line)||line.TrimStart().StartsWith("#"))continue;
            string[] cells=line.Split('|').Select(s=>s.Trim()).ToArray();
            if(cells.Length<3||cells.Length>4||!Types.Skip(1).Contains(cells[0])||cells[1].Length==0||cells[1].Length>90)throw new InvalidDataException("请检查第 "+n+" 行的分类、标题及列数。");
            string alt=cells.Length==4?cells[3]:"";
            if(alt!="")Link(alt);
            string link=Link(cells[2]).AbsoluteUri;
            if(result.Any(x=>x.Location==link&&x.Key==alt))continue;
            result.Add(new Item(cells[1],cells[0],alt.Length>0?"含直链":"网页",link,alt));
        }
        return result;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr attr,uint creation,uint flags,IntPtr template);
    internal static void TagDownload(string path){
        using(var h=CreateFile(path+":Zone.Identifier",0x40000000,0,IntPtr.Zero,1,0x80,IntPtr.Zero)){
            if(h.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            using(var file=new FileStream(h,FileAccess.Write)){
                var bytes=Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                file.Write(bytes,0,bytes.Length);file.Flush(true);
            }
        }
    }
    internal static async Task Fetch(Uri uri,string target,CancellationToken ct,Action<string> progress,HttpMessageHandler handler=null){
        if(File.Exists(target)||Directory.Exists(target)||Core.IsLinked(target))throw new IOException("请使用尚不存在的本地文件名。");
        string part=target+"."+Guid.NewGuid().ToString("N")+".part";
        bool created=false;
        try{
            using(var client=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})){
                client.Timeout=TimeSpan.FromSeconds(40);
                for(int i=0;i<6;i++){
                    Link(uri.AbsoluteUri);
                    using(var response=await client.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct)){
                        var status=(int)response.StatusCode;
                        if(status>=300&&status<400&&response.Headers.Location!=null){
                            uri=new Uri(uri,response.Headers.Location);continue;
                        }
                        response.EnsureSuccessStatusCode();
                        var len=response.Content.Headers.ContentLength;
                        var mime=response.Content.Headers.ContentType;
                        if(status!=200||mime!=null&&String.Equals(mime.MediaType,"text/html",StringComparison.OrdinalIgnoreCase))throw new IOException("该地址没有返回完整文件，请用网页入口访问。");
                        long total=0;var sw=Stopwatch.StartNew();
                        using(var input=await response.Content.ReadAsStreamAsync())
                        using(var stream=new FileStream(part,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){
                            created=true;byte[] data=new byte[81920];long last=0;
                            using(ct.Register(()=>input.Dispose())){
                                while(true){
                                    int read=await input.ReadAsync(data,0,data.Length,ct);
                                    if(read==0)break;
                                    await stream.WriteAsync(data,0,read,ct);total+=read;
                                    if(sw.ElapsedMilliseconds-last<240)continue;
                                    last=sw.ElapsedMilliseconds;
                                    progress((len>0?(total*100/len.Value)+"%    ":"")+(total/1048576d).ToString("0.0")+" MiB    "+(total/1048576d/sw.Elapsed.TotalSeconds).ToString("0.00")+" MiB/s");
                                }
                            }
                        }
                        ct.ThrowIfCancellationRequested();
                        if(total==0||len.HasValue&&len.Value!=total)throw new IOException("文件长度不符，下载已取消。");
                        TagDownload(part);
                        File.Move(part,target);created=false;return;
                    }
                }
                throw new IOException("重定向过多，已取消。");
            }
        }finally{if(created&&File.Exists(part))File.Delete(part);}
    }
}
internal partial class App {
    CancellationTokenSource download;
    string CatalogFile{get{return Path.Combine(DataDir,"resources.txt");}}
    internal string Branding(string prefix,string fallback){
        try{
            if(File.Exists(CatalogFile)&&!Core.IsLinked(CatalogFile)&&new FileInfo(CatalogFile).Length<=1048576){
                string line=File.ReadLines(CatalogFile,Encoding.UTF8).FirstOrDefault(x=>x.StartsWith(prefix,StringComparison.Ordinal));
                if(line!=null){var value=line.Substring(prefix.Length).Trim();if(value.Length>0&&value.Length<=120)return value;}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return fallback;
    }
    static readonly DataTemplate TplResourceCard=ParseTemplate(
        "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "+
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">"+
        "<Border x:Name=\"cardBd\" Background=\"{DynamicResource Surface}\" BorderBrush=\"{DynamicResource Divider}\" "+
        "BorderThickness=\"1\" CornerRadius=\"14\" Padding=\"14,13\" Margin=\"0,0,10,10\" SnapsToDevicePixels=\"True\">"+
        "<StackPanel>"+
        "<DockPanel Margin=\"0,0,0,12\" LastChildFill=\"True\">"+
        "<Border DockPanel.Dock=\"Left\" Width=\"36\" Height=\"36\" CornerRadius=\"10\" "+
        "Background=\"{DynamicResource BrandSoft}\" Margin=\"0,0,11,0\" VerticalAlignment=\"Center\">"+
        "<TextBlock x:Name=\"catIco\" Text=\"&#xE7B8;\" FontFamily=\"Segoe MDL2 Assets\" FontSize=\"15\" "+
        "Foreground=\"{DynamicResource Brand}\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\"/>"+
        "</Border>"+
        "<StackPanel VerticalAlignment=\"Center\">"+
        "<TextBlock Text=\"{Binding Name}\" FontSize=\"13\" FontWeight=\"SemiBold\" "+
        "Foreground=\"{DynamicResource TextPrimary}\" TextTrimming=\"CharacterEllipsis\"/>"+
        "<TextBlock Text=\"{Binding Type}\" FontSize=\"11\" Foreground=\"{DynamicResource TextSecondary}\" "+
        "Margin=\"0,2,0,0\" TextTrimming=\"CharacterEllipsis\"/>"+
        "</StackPanel></DockPanel>"+
        "<DockPanel LastChildFill=\"True\">"+
        "<Border x:Name=\"modePill\" DockPanel.Dock=\"Right\" Background=\"{DynamicResource BadgeNeutralBg}\" "+
        "CornerRadius=\"6\" Padding=\"7,2\" Margin=\"8,0,0,0\" VerticalAlignment=\"Center\">"+
        "<StackPanel Orientation=\"Horizontal\" VerticalAlignment=\"Center\">"+
        "<TextBlock x:Name=\"modeIco\" Text=\"&#xE8A7;\" FontFamily=\"Segoe MDL2 Assets\" FontSize=\"10\" "+
        "Foreground=\"{DynamicResource BadgeNeutralText}\" VerticalAlignment=\"Center\" Margin=\"0,1,4,0\"/>"+
        "<TextBlock x:Name=\"modeTxt\" Text=\"{Binding State}\" FontSize=\"11\" "+
        "Foreground=\"{DynamicResource BadgeNeutralText}\" VerticalAlignment=\"Center\"/>"+
        "</StackPanel></Border>"+
        "<TextBlock Text=\"{Binding Location}\" FontFamily=\"Consolas, Microsoft YaHei UI\" FontSize=\"11\" "+
        "Foreground=\"{DynamicResource TextSecondary}\" TextTrimming=\"CharacterEllipsis\" "+
        "VerticalAlignment=\"Center\" ToolTip=\"{Binding Location}\"/>"+
        "</DockPanel>"+
        "</StackPanel></Border>"+
        "<DataTemplate.Triggers>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"首页推荐\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE734;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"宿主机架\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE7F4;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"插件效果\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE74C;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"声卡驱动\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE7F6;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"常用软件\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE768;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding Type}\" Value=\"更多功能\"><Setter TargetName=\"catIco\" Property=\"Text\" Value=\"&#xE7B8;\"/></DataTrigger>"+
        "<DataTrigger Binding=\"{Binding State}\" Value=\"含直链\">"+
        "<Setter TargetName=\"modePill\" Property=\"Background\" Value=\"{DynamicResource BrandSoft}\"/>"+
        "<Setter TargetName=\"modeIco\" Property=\"Text\" Value=\"&#xE896;\"/>"+
        "<Setter TargetName=\"modeIco\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/>"+
        "<Setter TargetName=\"modeTxt\" Property=\"Foreground\" Value=\"{DynamicResource Brand}\"/>"+
        "</DataTrigger>"+
        "<DataTrigger Binding=\"{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=ListViewItem}}\" Value=\"True\">"+
        "<Setter TargetName=\"cardBd\" Property=\"BorderBrush\" Value=\"{DynamicResource BrandBorder}\"/>"+
        "<Setter TargetName=\"cardBd\" Property=\"Background\" Value=\"{DynamicResource RowHover}\"/>"+
        "</DataTrigger>"+
        "<DataTrigger Binding=\"{Binding IsSelected, RelativeSource={RelativeSource AncestorType=ListViewItem}}\" Value=\"True\">"+
        "<Setter TargetName=\"cardBd\" Property=\"BorderBrush\" Value=\"{DynamicResource Brand}\"/>"+
        "<Setter TargetName=\"cardBd\" Property=\"Background\" Value=\"{DynamicResource SelectionSurface}\"/>"+
        "</DataTrigger>"+
        "</DataTemplate.Triggers></DataTemplate>");

    void ResourcesPage(){
        SetSideVisible(false);
        SetRowsCardGrid(3,TplResourceCard);

        var searchWrap=new Grid{Width=200,Margin=new Thickness(0,0,10,4),VerticalAlignment=VerticalAlignment.Center};
        var q=new TextBox{Width=200,Padding=new Thickness(30,7,10,7),ToolTip="搜索名称与网址"};
        var qIcon=Icon("\uE721","TextSecondary",12);
        qIcon.HorizontalAlignment=HorizontalAlignment.Left;
        qIcon.Margin=new Thickness(11,1,0,0);
        qIcon.IsHitTestVisible=false;
        var qHint=Text("搜索资源名称",12,"TextSecondary");
        qHint.HorizontalAlignment=HorizontalAlignment.Left;
        qHint.Margin=new Thickness(31,0,0,0);
        qHint.IsHitTestVisible=false;
        searchWrap.Children.Add(q);
        searchWrap.Children.Add(qIcon);
        searchWrap.Children.Add(qHint);
        PanelOf("Toolbar").Children.Add(searchWrap);

        var segBorder=new Border{CornerRadius=new CornerRadius(10),Padding=new Thickness(3),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,8,4),VerticalAlignment=VerticalAlignment.Center};
        BindBg(segBorder,"SurfaceSubtle");
        segBorder.SetResourceReference(Border.BorderBrushProperty,"Divider");
        var segWrap=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
        segBorder.Child=segWrap;
        PanelOf("Toolbar").Children.Add(segBorder);

        ToolRight("编辑目录",()=>{
            if(Core.IsLinked(CatalogFile))throw new IOException("不能打开链接文件。");
            if(!File.Exists(CatalogFile)){
                Directory.CreateDirectory(DataDir);
                using(var output=new StreamWriter(new FileStream(CatalogFile,FileMode.CreateNew,FileAccess.Write),Encoding.UTF8)){
                    output.WriteLine("# 欢迎=查看本机的音频环境，选择要处理的项目。");
                    output.WriteLine("# 公告=本地运行   ·   无后台服务   ·   可在资源中心管理下载和个人链接");
                    output.WriteLine("# 主页=https://github.com/coder-zhuzm");
                    output.WriteLine("# 分类|名称|网页或网盘地址|可选 HTTPS 文件直链");
                    output.WriteLine("# "+String.Join("、",Catalog.Types.Skip(1)));
                    output.WriteLine("# 保存后返回工具箱点刷新。不要填入登录凭据或令牌。");
                    foreach(string line in Catalog.Defaults)output.WriteLine(line);
                }
            }
            ShellTool("notepad.exe","\""+CatalogFile+"\"");
        },false,"\uE70F");
        ToolRight("下载目录",()=>Explore("shell:Downloads"),false,"\uE838");
        ToolRight("刷新",()=>Go(8),false,"\uE72C");

        Do("打开网页 / 网盘",OpenResource,true,"\uE8A7");
        Do("下载直链",DownloadFile,false,"\uE896");
        Do("取消下载",()=>{if(download!=null)download.Cancel();else Say("当前没有下载任务");},false,"\uE711");
        Do("复制链接",()=>{Clipboard.SetText(Selected().Location);Say("已复制网页地址");Toast("已复制网页地址");},false,"\uE8C8");
        Do("作者主页",()=>Visit(Branding("# 主页=","https://github.com/coder-zhuzm")),false,"\uE774");

        var items=Catalog.Parse(Catalog.Defaults);
        bool problem=false;
        if(File.Exists(CatalogFile))try{
            if(Core.IsLinked(CatalogFile)||new FileInfo(CatalogFile).Length>1024*1024)throw new IOException("目录超过 1 MiB 或为链接文件。");
            items=Catalog.Parse(File.ReadAllLines(CatalogFile,Encoding.UTF8));
        }catch(Exception e){problem=true;Say("临时显示内置目录  ·  "+e.Message);}

        string activeType=Catalog.Types[0];
        var segButtons=new List<Button>();
        Action apply=()=>{
            qHint.Visibility=String.IsNullOrEmpty(q.Text)?Visibility.Visible:Visibility.Collapsed;
            string keyword=q.Text.Trim();
            var results=items.Where(x=>(activeType==Catalog.Types[0]||x.Type==activeType)&&(x.Name+" "+x.Location).IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0).ToList();
            Fill(results,"没有匹配资源");
            if(results.Count>0&&Rows.SelectedIndex<0)Rows.SelectedIndex=0;
            SetTableFoot("共 "+results.Count+" 项","内置条目均为网页 · 可通过编辑目录添加直链");
            if(!problem)Say("共 "+results.Count+" 项   ·   内置条目均为网页。用「编辑目录」添加自己的直链。");
        };

        for(int i=0;i<Catalog.Types.Length;i++){
            string cat=Catalog.Types[i];
            Button seg=null;
            seg=SegBtn(cat,()=>{
                activeType=cat;
                for(int j=0;j<segButtons.Count;j++){
                    SetSegActive(segButtons[j],Object.Equals(segButtons[j].Tag,activeType));
                }
                apply();
            },i==0);
            seg.Tag=cat;
            segButtons.Add(seg);
            segWrap.Children.Add(seg);
        }

        q.TextChanged+=(s,e)=>apply();
        apply();
    }
    void Visit(string target){
        var url=Catalog.Link(target);
        if(Confirm("将在默认浏览器中打开以下地址。请核对域名。\n\n"+url.AbsoluteUri))Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});
    }
    void OpenResource(){Visit(Selected().Location);}
    async void DownloadFile(){
        try{
            if(download!=null)throw new IOException("已有一个下载任务。");
            if(admin)throw new IOException("请用普通用户权限重新打开工具箱后下载。");
            var row=Selected();
            if(String.IsNullOrEmpty(row.Key)){Notice("这个条目只有网页入口。可在「编辑目录」中增加第四列 HTTPS 文件直链。");return;}
            var uri=Catalog.Link(row.Key);
            if(!Confirm("从以下链接下载到本地？下载完成后不会自动执行。\n"+uri.AbsoluteUri))return;
            var dialog=new SaveFileDialog{FileName="download",Filter="文件|*.*",OverwritePrompt=true,AddExtension=false};
            string filename=Path.GetFileName(uri.LocalPath);
            if(filename.Length>0&&filename.IndexOfAny(Path.GetInvalidFileNameChars())<0)dialog.FileName=filename;
            if(dialog.ShowDialog(Win)!=true)return;
            var target=dialog.FileName;
            if(target.StartsWith(@"\\")||target.Substring(2).Contains(":")||!String.Equals(new DriveInfo(Path.GetPathRoot(target)).DriveFormat,"NTFS",StringComparison.OrdinalIgnoreCase))throw new IOException("请选择本机 NTFS 目录，以保留网络来源标记。");
            using(download=new CancellationTokenSource()){
                try{
                    Say("正在连接…");download.CancelAfter(TimeSpan.FromMinutes(90));
                    await Catalog.Fetch(uri,target,download.Token,msg=>Say("下载中   ·   "+msg));
                    Say("已下载   ·   "+target);
                    Toast("文件已下载："+Path.GetFileName(target));
                }catch(Exception){if(!download.IsCancellationRequested)throw;Say("下载已取消");}
                finally{download=null;}
            }
        }catch(Exception ex){Error(ex);}
    }
}
}