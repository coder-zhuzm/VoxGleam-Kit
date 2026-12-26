using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Net;

namespace Yuyin {
internal class Item {
    public string Name { get;set; }
    public string Type { get;set; }
    public string State { get;set; }
    public string Location { get;set; }
    internal string Key;
    internal string[] Paths;
    internal Item(string name,string type,string state,string where,string key=null,string[] paths=null){
        Name=name;Type=type;State=state;Location=where;Key=key;Paths=paths;
    }
}

internal sealed class Core {
    internal readonly string Roam,Local,Store,Hosts;
    internal readonly string[] Roots;
    internal const string Off=".yuyin-off";
    internal readonly Dictionary<string,string[]> Players;
    internal readonly Dictionary<string,string> Labels=new Dictionary<string,string>{
        {"QQMusic","QQ 音乐"},{"cloudmusic","网易云音乐"},{"KuGou","酷狗音乐"},{"WeSing","全民 K 歌"},{"Hosts","Hosts"}
    };
    internal static readonly string[] Daws={"Studio One","Studio Pro","Fender Studio Pro","PlugInScanner","Plug-in Scanner","REAPER","Ableton Live","Cubase","FL64","VSTScanner","vstscannermaster","VST3PluginTestHost"};
    static string Folder(Environment.SpecialFolder id){return Environment.GetFolderPath(id);}
    internal Core():this(Folder(Environment.SpecialFolder.ApplicationData),Folder(Environment.SpecialFolder.LocalApplicationData),
        Path.Combine(Environment.SystemDirectory,@"drivers\etc\hosts"),Folder(Environment.SpecialFolder.ProgramFiles),Folder(Environment.SpecialFolder.ProgramFilesX86)){}
    internal Core(string roam,string local,string hosts,string pf,string x86){
        Roam=roam;Local=local;Hosts=hosts;Store=Path.Combine(local,@"YuyinAudioKit\Snapshots");
        Players=new Dictionary<string,string[]> {
            {"QQMusic",new[]{Path.Combine(roam,@"Tencent\QQMusic\ConfigInfoXML1.dat")}},
            {"cloudmusic",new[]{Path.Combine(local,@"Netease\CloudMusic\localdata")}},
            {"KuGou",new[]{Path.Combine(roam,@"KuGou8\KuGou.ini"),Path.Combine(roam,@"KuGou8\KuGou.ini.bak")}},
            {"WeSing",new[]{Path.Combine(roam,@"Tencent\WeSing\User Data\ConfigInfo2.dat"),Path.Combine(roam,@"Tencent\WeSing\User Data\KSongsDataInfo.dat")}}
        };
        Roots=new[]{pf,x86}.Where(s=>!String.IsNullOrEmpty(s)).SelectMany(s=>new[]{@"Common Files\VST3",@"Common Files\VST2",@"Common Files\CLAP","VstPlugins",@"Steinberg\VstPlugins"}.Select(t=>Path.Combine(s,t)))
            .Concat(new[]{Path.Combine(local,@"Programs\Common\VST3"),Path.Combine(local,@"Programs\Common\CLAP")}).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        for(int i=3;i<=7;i++) Labels.Add("S"+i,"Studio One "+i);
        Labels.Add("S3x86","Studio One 3 · 32 位");
        Labels.Add("S4x86","Studio One 4 · 32 位");
        for(int i=13;i<=15;i++)Labels.Add("C"+i,"Cubase "+i);
        Labels.Add("F8","Fender Studio Pro 8");
        Labels.Add("Scan","PreSonus 共享扫描器");
    }
    internal static bool IsLinked(string path){
        for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p)){
            try{if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return true;}
            catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
        }
        return false;
    }
    static void Guard(string path){
        if(IsLinked(path))throw new IOException("为保护原文件，已跳过符号链接或联接点。\n"+path);
    }
    internal string Profile(string key){
        if(Regex.IsMatch(key,@"^C1[345]$"))return Path.Combine(Roam,@"Steinberg\Cubase "+key.Substring(1)+"_64");
        if(key=="S3x86"||key=="S4x86")return Path.Combine(Roam,@"PreSonus\Studio One "+key[1]+@"\x86");
        if(key=="Scan")return Path.Combine(Roam,@"PreSonus\Plug-in Scanner\x64");
        if(key=="F8")return Path.Combine(Roam,@"Fender\Studio Pro 8\x64");
        if(!Regex.IsMatch(key,@"^S[3-7]$"))throw new InvalidDataException();
        return Path.Combine(Roam,@"PreSonus\Studio One "+key.Substring(1)+@"\x64");
    }
    internal static bool Cache(string key,string name){
        if(key.StartsWith("C",StringComparison.Ordinal))
            return Regex.IsMatch(name,@"^(Vst2xBlacklist|Vst2xPlugins|VstPlugInfo|Vst[23]x?Plugin (Infos|Blacklist)( Cubase)?)( VST[23])?\.xml\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return Regex.IsMatch(name,@"^(PluginBlacklist|Plugins(-[a-z]{2,3}(-[a-z]{2,4})?)?)\.settings\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    internal List<Item> Profiles(){
        var rows=new List<Item>();
        foreach(var k in Labels.Keys.Where(k=>k=="Scan"||k=="F8"||Regex.IsMatch(k,@"^(S\d(x86)?|C1[345])$"))){
            var dir=Profile(k);
            if(!Directory.Exists(dir)||IsLinked(dir))continue;
            var files=Directory.GetFiles(dir).Where(f=>Cache(k,Path.GetFileName(f))&&!IsLinked(f)).ToArray();
            rows.Add(new Item(Labels[k],k.EndsWith("x86")?"x86":"x64",files.Length+" 个文件",dir,k,files));
        }
        return rows;
    }
    internal List<Item> Music(){
        return Players.Select(pair=>{
            var paths=pair.Value.Where(f=>File.Exists(f)&&!IsLinked(f)).ToArray();
            return new Item(Labels[pair.Key],"配置",paths.Length>0?paths.Length+" 个文件":"未找到",Path.GetDirectoryName(pair.Value[0]),pair.Key,paths);
        }).ToList();
    }
    internal static List<string> Running(IEnumerable<string> names){
        var result=new List<string>();
        foreach(var proc in Process.GetProcesses())using(proc){
            try{
                string n=proc.ProcessName;
                if(names.Any(k=>String.Equals(k,n,StringComparison.OrdinalIgnoreCase)||((k=="Cubase"||k=="Ableton Live")&&n.StartsWith(k,StringComparison.OrdinalIgnoreCase))))result.Add(n);
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
        return result.Distinct().ToList();
    }
    internal void CheckClosed(string key){
        if(key=="Hosts")return;
        var running=Running(Players.ContainsKey(key)?new[]{key}:Daws);
        if(running.Count>0)throw new IOException("请保存工作并退出以下程序，再重试。\n"+String.Join("、",running));
    }
    internal List<Item> Plugins(string custom,out int missed){
        var r=new List<Item>(); missed=0;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var todo=new Stack<string>(Roots.Where(Directory.Exists));
        if(!String.IsNullOrEmpty(custom))todo.Push(custom);
        while(todo.Count>0){
            string dir=todo.Pop();
            if(!seen.Add(dir))continue;
            try{
                if(IsLinked(dir)){missed++;continue;}
                foreach(var f in Directory.EnumerateFileSystemEntries(dir)){
                    var flags=File.GetAttributes(f);
                    if((flags & FileAttributes.ReparsePoint)!=0){missed++;continue;}
                    bool folder=(flags & FileAttributes.Directory)!=0;
                    bool off=f.EndsWith(Off,StringComparison.OrdinalIgnoreCase);
                    string file=off?f.Substring(0,f.Length-Off.Length):f;
                    string ext=Path.GetExtension(file).ToLowerInvariant();
                    if(ext==".vst3"||ext==".clap"||(!folder&&ext==".dll")){
                        string name=Path.GetFileName(file);
                        string fmt=ext==".dll"?"DLL 候选":ext.Substring(1).ToUpperInvariant();
                        r.Add(new Item(name,fmt,off?"已停用":(folder?"目录包":"已发现"),f,off?"off":"on"));
                    }else if(folder&&!off)todo.Push(f);
                }
            }catch(IOException){missed++;}catch(UnauthorizedAccessException){missed++;}
        }
        return r.OrderBy(x=>x.Name).ToList();
    }
    string Destination(Item row){
        string path=Path.GetFullPath(row.Location);
        Guard(path);
        string orig=row.Key=="off"&&path.EndsWith(Off,StringComparison.OrdinalIgnoreCase)?path.Substring(0,path.Length-Off.Length):path;
        if(!Roots.Any(root=>orig.StartsWith(root+@"\",StringComparison.OrdinalIgnoreCase))||
            !Regex.IsMatch(orig,@"\.(vst3|clap|dll)\z",RegexOptions.IgnoreCase)||row.Name!=Path.GetFileName(orig))
            throw new IOException("仅允许切换默认插件目录内的候选项。自选目录仅供查看。");
        string dest=path==orig?path+Off:orig;
        Guard(dest);
        if(File.Exists(dest)||Directory.Exists(dest))throw new IOException("目标已存在，未覆盖。\n"+dest);
        if(!Directory.Exists(path)&&!File.Exists(path))throw new IOException("找不到原文件，请刷新。");
        return dest;
    }
    static void Rename(string from,string to){
        Guard(from);Guard(to);
        if(Directory.Exists(from))Directory.Move(from,to);else File.Move(from,to);
    }
    internal void Toggle(params Item[] items){
        CheckClosed("plugins");
        if(items.Length==0||items.Select(r=>r.Key).Distinct().Count()!=1)throw new IOException("请分别选择要停用或恢复的插件。");
        if(items.Length>1&&items[0].Key=="on"&&items.Any(x=>x.Name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)&&!x.Name.StartsWith("WaveShell",StringComparison.OrdinalIgnoreCase)))
            throw new IOException("DLL 可能是共享组件。请筛选 VST3、CLAP 或 Waves，其他 DLL 仅允许单独处理。");
        string[] destinations=items.Select(Destination).ToArray();
        int done=0;
        try{
            for(;done<items.Length;done++)Rename(items[done].Location,destinations[done]);
        }catch{
            var failed=new List<string>();
            for(int i=done-1;i>=0;i--){
                try{Rename(destinations[i],items[i].Location);}catch{failed.Add(destinations[i]);}
            }
            if(failed.Count>0)throw new IOException("部分项目回退失败，请重新扫描并检查下列路径。\n"+String.Join("\n",failed.Take(8)));
            throw;
        }
    }
    string Resolve(string key,string name){
        if(!Labels.ContainsKey(key)||String.IsNullOrWhiteSpace(name)||name!=Path.GetFileName(name))throw new InvalidDataException();
        if(key=="Hosts"&&name=="hosts")return Hosts;
        if(Players.ContainsKey(key)){
            foreach(string f in Players[key])if(Path.GetFileName(f)==name)return f;
        }else if(key!="Hosts"&&Cache(key,name))return Path.Combine(Profile(key),name);
        throw new InvalidDataException("无法识别的备份内容。");
    }
    internal const int Limit=64*1024*1024;
    internal static byte[] Read(string file){
        Guard(file);
        using(var s=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(s.Length>Limit)throw new IOException("单文件超过 64 MiB，已跳过。");
            using(var br=new BinaryReader(s))return br.ReadBytes((int)s.Length);
        }
    }
    static void NewFile(string path,byte[] data){
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(data,0,data.Length);f.Flush(true);}
    }
    static void Write(string target,byte[] bytes){
        Guard(target);
        if(!Directory.Exists(Path.GetDirectoryName(target)))throw new DirectoryNotFoundException("请先启动一次目标应用，以生成配置目录。");
        string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        NewFile(tmp,bytes);
        try{
            if(File.Exists(target))File.Replace(tmp,target,null);
            else File.Move(tmp,target);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static byte[] IndexOfFiles(IEnumerable<string> files){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            var lines=files.OrderBy(f=>f,StringComparer.Ordinal).Select(f=>Path.GetFileName(f)+" "+BitConverter.ToString(sha.ComputeHash(Read(f))));
            return System.Text.Encoding.UTF8.GetBytes(String.Join("\n",lines));
        }
    }
    internal string Save(string key,IEnumerable<string> files){
        string[] list=files.ToArray();
        if(list.Length==0)throw new IOException("未找到可备份的文件。");
        string folder=Path.Combine(Store,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"_"+key+"_"+Guid.NewGuid().ToString("N").Substring(0,8));
        Guard(folder);
        Directory.CreateDirectory(folder);
        foreach(string path in list){
            string name=Path.GetFileName(path);
            if(Resolve(key,name)!=path)throw new InvalidDataException("文件不在允许的配置清单中。");
            byte[] data=Read(path);
            string dst=Path.Combine(folder,name);
            NewFile(dst,data);
            if(!Read(dst).SequenceEqual(data))throw new IOException("校验失败，未修改原文件。");
        }
        NewFile(Path.Combine(folder,"complete"),IndexOfFiles(Directory.GetFiles(folder)));
        return folder;
    }
    internal List<Item> History(){
        var result=new List<Item>();
        if(!Directory.Exists(Store))return result;
        Guard(Store);
        foreach(string dir in Directory.GetDirectories(Store).OrderByDescending(x=>x)){
            string name=Path.GetFileName(dir);
            if(!Regex.IsMatch(name,@"^\d{8}-\d{6}_[a-zA-Z0-9]+_[a-f0-9]{8}\z")||IsLinked(dir)||!File.Exists(Path.Combine(dir,"complete")))continue;
            string key=name.Split('_')[1];
            if(!Labels.ContainsKey(key))continue;
            var paths=Directory.GetFiles(dir).Where(s=>Path.GetFileName(s)!="complete").ToArray();
            if(paths.Length==0||paths.Any(IsLinked))continue;
            try{foreach(string s in paths)Resolve(key,Path.GetFileName(s));}catch(InvalidDataException){continue;}
            result.Add(new Item(Labels[key],name.Substring(4,2)+"/"+name.Substring(6,2),name.Substring(9,2)+":"+name.Substring(11,2)+":"+name.Substring(13,2),dir,key,paths));
        }
        return result;
    }
    internal void Reset(Item row){
        CheckClosed(row.Key);
        string folder=Save(row.Key,row.Paths);
        var moved=new List<string>();
        string staging=Path.Combine(folder,"originals");
        Directory.CreateDirectory(staging);
        try{
            foreach(var path in row.Paths){
                if(!Read(path).SequenceEqual(Read(Path.Combine(folder,Path.GetFileName(path)))))throw new IOException("文件已变化，请刷新。");
                File.Move(path,Path.Combine(staging,Path.GetFileName(path)));
                moved.Add(path);
            }
        }catch{
            foreach(var path in moved.AsEnumerable().Reverse())File.Move(Path.Combine(staging,Path.GetFileName(path)),path);
            throw;
        }
        // Retain original files as well as the verified copy.
    }
    internal void Restore(Item row){
        CheckClosed(row.Key);
        if(!History().Any(r=>r.Location==row.Location&&r.Key==row.Key&&r.Paths.OrderBy(x=>x).SequenceEqual(row.Paths.OrderBy(x=>x))))throw new IOException("备份内容已改变，请刷新。");
        if(!Read(Path.Combine(row.Location,"complete")).SequenceEqual(IndexOfFiles(row.Paths)))throw new InvalidDataException("快照校验不通过，已取消恢复。");
        var targets=row.Paths.Select(path=>Resolve(row.Key,Path.GetFileName(path))).ToArray();
        var bytes=row.Paths.Select(Read).ToArray();
        foreach(var t in targets)Guard(t);
        var existing=targets.Where(File.Exists).ToArray();
        string safety=existing.Length>0?Save(row.Key,existing):null;
        int n=0;
        try{for(;n<targets.Length;n++)Write(targets[n],bytes[n]);}
        catch{
            for(int j=n-1;j>=0;j--){
                if(existing.Contains(targets[j]))Write(targets[j],Read(Path.Combine(safety,Path.GetFileName(targets[j]))));
                else if(Read(targets[j]).SequenceEqual(bytes[j]))File.Delete(targets[j]);
            }
            throw;
        }
    }
    internal void SaveHosts(byte[] before,byte[] after){
        if(after.Length==0||after.Length>HostText.Limit)throw new IOException("Hosts 不能为空或超过 1 MiB。");
        if(!Read(Hosts).SequenceEqual(before))throw new IOException("Hosts 已在外部修改，请重新载入。");
        Save("Hosts",new[]{Hosts});
        if(!Read(Hosts).SequenceEqual(before))throw new IOException("检测到外部改动，已取消。");
        Write(Hosts,after);
    }
}
}