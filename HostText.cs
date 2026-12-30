using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
namespace Yuyin {
internal sealed class HostText {
    internal const int Limit=1024*1024;
    internal readonly byte[] Original;
    internal readonly string Display,Marker,Format;
    internal readonly int Count,Line;
    readonly string newline;
    readonly Encoding enc;
    readonly byte[] prefix;
    static string Normalize(string s){return s.Replace("\r\n","\n").Replace('\r','\n');}
    internal HostText(byte[] bytes){
        if(bytes.Length>Limit)throw new IOException("Hosts 大小为 "+bytes.Length+" 字节，超过 1 MiB 编辑上限。");
        Original=bytes;
        Encoding[] known={new UTF32Encoding(false,true,true),new UTF32Encoding(true,true,true),
            new UnicodeEncoding(false,true,true),new UnicodeEncoding(true,true,true),new UTF8Encoding(true,true)};
        enc=known.FirstOrDefault(e=>bytes.Take(e.GetPreamble().Length).SequenceEqual(e.GetPreamble()));
        prefix=enc==null?new byte[0]:enc.GetPreamble();
        if(enc==null)enc=new UTF8Encoding(false,true);
        string text;
        try{text=enc.GetString(bytes,prefix.Length,bytes.Length-prefix.Length);}
        catch(DecoderFallbackException){
            if(prefix.Length!=0)throw new IOException("Hosts 编码与文件头不匹配，已停止编辑。");
            enc=Encoding.GetEncoding(Encoding.Default.CodePage,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
            try{text=enc.GetString(bytes);}catch(DecoderFallbackException){throw new IOException("无法识别 Hosts 文本编码，未更改原文件。");}
        }
        if(!enc.GetBytes(text).SequenceEqual(bytes.Skip(prefix.Length)))throw new IOException("无法无损读取 Hosts 编码。");
        Count=text.Count(c=>c=='\0');
        if(text.Any(c=>char.IsControl(c)&&c!='\0'&&c!='\t'&&c!='\r'&&c!='\n')||
           Count>256||Count>3&&Count*8>text.Length)
            throw new IOException("检测到大量空字节或其他控制字符。请检查是否为二进制或无文件头的 UTF-16 文本。");
        Format=enc.WebName+(prefix.Length>0?" BOM":"");
        newline=text.Contains("\r\n")?"\r\n":text.Contains('\r')?"\r":"\n";
        Marker="␀";
        for(int i=1;text.Contains(Marker);i++)Marker="[NUL-"+i+"]";
        var normalized=Normalize(text);
        Line=Count==0?0:normalized.Substring(0,normalized.IndexOf('\0')).Count(c=>c=='\n')+1;
        Display=normalized.Replace("\n","\r\n").Replace("\0",Marker);
    }
    internal int Number(string text){return (text.Length-text.Replace(Marker,"").Length)/Marker.Length;}
    internal byte[] Encode(string editor){
        var data=Normalize(editor);
        if(data==Normalize(Display))return Original;
        if(data.IndexOf('\0')>=0||Number(data)>Count)throw new IOException("不能添加新的空字符标记。");
        if(Count>0)data=data.Replace(Marker,"\0");
        int index=0;
        foreach(string line in data.Split('\n')){
            index++;string part=line.Split('#')[0].Trim();
            if(part.Length==0)continue;
            if(part.IndexOf('\0')>=0)throw new IOException("第 "+index+" 行的有效记录包含空字符。请先手动检查并修正。");
            string[] fields=Regex.Split(part,@"\s+");IPAddress ip;
            if(fields.Length<2||!IPAddress.TryParse(fields[0],out ip))throw new IOException("第 "+index+" 行缺少 IP 地址或主机名。");
        }
        try{
            byte[] result=prefix.Concat(enc.GetBytes(data.Replace("\n",newline))).ToArray();
            if(data.Length==0||result.Length>Limit)throw new IOException("Hosts 不能为空或超过 1 MiB。");
            return result;
        }catch(EncoderFallbackException){throw new IOException("原文件编码不支持输入的字符，请修改后重试。");}
    }
}
internal partial class App {
    HostText host;
    void HostsPage(){
        SetMainCardChrome(true);
        SetBanner("保存前自动创建快照并检查外部修改。请只添加可信记录，不内置屏蔽名单。",true);
        SetSideVisible(true);
        Get<UIElement>("EditorHost").Visibility=Visibility.Visible;
        Rows.Visibility=Visibility.Collapsed;
        Get<UIElement>("TableFoot").Visibility=Visibility.Collapsed;

        Tool("重新加载",()=>Go(5),false,"\uE72C");

        Edit.IsReadOnly=true;host=null;loading=true;
        try{
            Edit.Clear();
            if(new FileInfo(C.Hosts).Length>HostText.Limit)throw new IOException("Hosts 超过 1 MiB 编辑上限。");
            host=new HostText(Core.Read(C.Hosts));
            Edit.Text=host.Display;
            Edit.IsReadOnly=!admin;
            UpdateLineNumbers();
        }finally{loading=false;}

        PanelOf("ToolbarRight").Children.Add(Badge(host.Format.ToUpperInvariant()+" · "+host.Original.Length+" B","SurfaceSubtle","TextSecondary",false));

        var ep=Txt("EditorPath");if(ep!=null)ep.Text=C.Hosts;
        var em=Txt("EditorMeta");if(em!=null)em.Text=admin?"管理员模式 · 可编辑":"普通权限 · 只读预览";
        var efl=Txt("EditorFootLeft");if(efl!=null)efl.Text="文本编辑器 · "+host.Format;
        var efr=Txt("EditorFootRight");if(efr!=null)efr.Text=admin?"已同步原编码":"只读模式";

        var kv=new List<KeyValuePair<string,string>>{
            new KeyValuePair<string,string>("编码",host.Format),
            new KeyValuePair<string,string>("大小",host.Original.Length+" 字节"),
            new KeyValuePair<string,string>("权限",admin?"管理员":"普通权限（只读）"),
            new KeyValuePair<string,string>("备份","保存前自动创建")
        };
        if(host.Count>0){
            kv.Add(new KeyValuePair<string,string>("空字符","第 "+host.Line+" 行起共 "+host.Count+" 处"));
        }
        UIElement[] sideBtns=admin
            ? new UIElement[]{Btn("查看备份",()=>Go(4),false,"\uE81C")}
            : new UIElement[]{
                Btn("提升权限",()=>{
                    var elevateBtn=Get<Button>("Elevate");
                    if(elevateBtn!=null&&elevateBtn.IsEnabled){
                        elevateBtn.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    }
                },false,"\uEA18"),
                Btn("查看备份",()=>Go(4),false,"\uE81C")
            };
        SetSideCard("文件状态","hosts",C.Hosts,"\uE70F",kv,null,sideBtns);

        var info=Txt("Info");
        info.Text=C.Hosts+"    ·    "+host.Format+"    ·    "+host.Original.Length+" 字节";
        if(host.Count>0){
            Tool("定位空字符",FindMarker,false,"\uE721");
            var tbRep=Btn("将所选空字符改为空格",ReplaceMarker,false,"\uE8FD");
            tbRep.IsEnabled=admin;
            PanelOf("Toolbar").Children.Add(tbRep);
            info.Text+="\n第 "+host.Line+" 行起发现 "+host.Count+" 个空字符，显示为 "+host.Marker+" 。未修改的标记会原样保留。";
        }
        info.Visibility=Visibility.Visible;

        Do("备份并保存",SaveHosts,true,"\uE74E");
        PanelOf("Actions").Children[0].IsEnabled=admin;
        if(host.Count>0){
            Do("将所选空字符改为空格",ReplaceMarker,false,"\uE8FD");
            PanelOf("Actions").Children[1].IsEnabled=admin;
            Edit.Select(Edit.Text.IndexOf(host.Marker,StringComparison.Ordinal),host.Marker.Length);
            if(Edit.LineCount>=host.Line)Edit.ScrollToLine(host.Line-1);
        }
        SetActionHint(admin?"保存前将自动创建快照":"需管理员权限 · 保存前确认",!admin);
        Say(admin?"检查记录后再保存。定位和编辑不会自动改写系统文件。":"只读模式   ·   请用右上角的管理员按钮重开后编辑");
    }
    void FindMarker(){
        var mark=host.Marker;
        int start=Edit.SelectionStart+Edit.SelectionLength;
        int i=Edit.Text.IndexOf(mark,start,StringComparison.Ordinal);
        if(i<0)i=Edit.Text.IndexOf(mark,StringComparison.Ordinal);
        if(i<0){Say("当前文本中已没有空字符标记");return;}
        Edit.Focus();Edit.Select(i,mark.Length);if(Edit.LineCount>0)Edit.ScrollToLine(Edit.GetLineIndexFromCharacterIndex(i));
        Say("已定位到第 "+(Edit.GetLineIndexFromCharacterIndex(i)+1)+" 行。请核对该处是否需要空格或换行。");
    }
    internal void ReplaceMarker(){
        if(Edit.IsReadOnly||host==null)return;
        if(Edit.SelectedText!=host.Marker){FindMarker();return;}
        Edit.SelectedText=" ";Edit.Focus();Say("已在编辑区替换为一个空格，尚未写入系统文件。");Toast("已在编辑区将空字符改为空格");
    }
    void SaveHosts(){
        if(!admin||host==null)return;
        if(!dirty){Say("没有需要保存的改动");return;}
        var bytes=host.Encode(Edit.Text);
        if(host.Original.SequenceEqual(bytes)){dirty=false;Say("内容没有变化");return;}
        string note=host.Count>0?"\n原文件含 "+host.Count+" 个空字符，本次将保留 "+host.Number(Edit.Text)+" 个。":"";
        if(!Confirm("将先备份再更新系统 Hosts。请核对域名和 IP 地址。"+note+"\n确定保存？"))return;
        C.SaveHosts(host.Original,bytes);dirty=false;Go(5);Say("Hosts 已保存，可从备份记录恢复。");Toast("Hosts 已备份并保存");
    }
}
}