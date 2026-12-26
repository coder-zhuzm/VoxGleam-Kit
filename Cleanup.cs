using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Controls;
namespace Yuyin {
internal sealed class Inventory {
    internal const string Suffix=".voxgleam-hold";
    readonly Dictionary<string,string> places=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    void Add(string root,string vendor,params string[] names){
        if(String.IsNullOrEmpty(root))return;
        foreach(string name in names)places[Path.Combine(root,name)]=vendor;
    }
    internal Inventory(string pf,string x86,string data,string local,string roam,string docs,string shared){
        localOrRoam=path=>String.Equals(Path.GetDirectoryName(path),local,StringComparison.OrdinalIgnoreCase)||String.Equals(Path.GetDirectoryName(path),roam,StringComparison.OrdinalIgnoreCase);
        foreach(var folder in new[]{pf,x86}){
            Add(folder,"Waves","Waves","Waves Central",@"Common Files\VST3\Waves",@"Common Files\Avid\Audio\Plug-Ins\Waves",@"VSTPlugins\Waves",@"Common Files\WPAPI");
            Add(folder,"软件","FabFilter","Softube","iZotope","IK Multimedia","Lexicon","Baby Audio","Wave Alchemy","Spectral Plugins","Black Rooster Audio","Acon Digital","SoundeviceDigital","Plugin Alliance","Boz Digital Labs","Arturia",@"Common Files\Softube",@"Common Files\Native Instruments");
        }
        Add(data,"Waves","Waves Audio");
        Add(shared,"Waves","Waves Audio",@"Documents\Waves Audio");
        Add(local,"Waves","Waves Audio","COSMOS");
        Add(roam,"Waves","Waves Audio");
        Add(data,"共享配置","Eiosis","Accusonus","Klevgrand","HOFA","oeksound","UAD Plug-Ins","Valhalla DSP, LLC","Pulsar","Wave Arts","Overloud","ValhallaPlate","ValhallaVintageVerb","BBE Sound","ValhallaDelay","ValhallaUberMod","ValhallaRoom","Antares","ValhallaShimmer","LiquidSonics","Kuassa","Sonic Academy","Solid State Logic","Kush Audio","VST XMLs","Arturia","Softube","SIR Audio Tools","Slate Digital","Baby Audio","Nuro Audio","Denise Audio","Acon Digital","Relab Development","DeviousMachines");
        Add(local,"用户配置","iZotope");
        Add(roam,"用户配置","Tokyo Dawn Labs","ThreeBodyTech","Softube","FabFilter","NoiseAsh Audio","ValhallaDelay","Aurora DSP","Plugin Alliance","LiquidSonics","Lexicon PCM Native","Overloud","iZotope","Wavesfactory","IK Multimedia","Antares","Wave Alchemy","Kiive Audio","BBE Sound","DDMF","Venn Audio");
        Add(docs,"预设","IK Multimedia","Aurora DSP","Pulsar Modular","Kuassa","VST3 Presets","BBE Sound","FabFilter","ToneEmpire");
        Add(roam,"预设","VST3 Presets");Add(data,"预设","VST3 Presets");
    }
    internal static Inventory ForPC(Core c){
        return new Inventory(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),c.Local,c.Roam,Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Environment.GetEnvironmentVariable("PUBLIC"));
    }
    internal List<Item> Scan(){
        var rows=new List<Item>();
        foreach(var pair in places)foreach(var path in new[]{pair.Key,pair.Key+Suffix}){
            if(!Directory.Exists(path)||Core.IsLinked(path))continue;
            bool held=path!=pair.Key;
            rows.Add(new Item(Path.GetFileName(pair.Key),pair.Value,held?"已隔离":CanHold(pair.Key)?"可隔离":"仅查看",path,held?"held":"live"));
        }
        return rows.OrderBy(r=>r.Type).ThenBy(r=>r.Name).ToList();
    }
    bool CanHold(string path){
        string kind;
        return places.TryGetValue(path,out kind)&&(kind=="用户配置"||kind=="Waves"&&(Path.GetFileName(path)=="Waves Audio"||Path.GetFileName(path)=="COSMOS")&&
            localOrRoam(path));
    }
    Func<string,bool> localOrRoam;
    internal void Move(Item row){
        bool held=row.Key=="held";
        var original=held&&row.Location.EndsWith(Suffix)?row.Location.Substring(0,row.Location.Length-Suffix.Length):row.Location;
        if(!CanHold(original))throw new IOException("安装目录、共享数据及预设仅供检查。请通过对应卸载程序处理。");
        string dest=held?original:original+Suffix;
        if(Core.IsLinked(row.Location)||Core.IsLinked(dest)||File.Exists(dest)||Directory.Exists(dest))throw new IOException("遇到链接或同名项，未覆盖。");
        Directory.Move(row.Location,dest);
    }
}
internal partial class App {
    void CleanupPage(){
        var inv=Inventory.ForPC(C);
        var all=inv.Scan();
        var cols=((GridView)Rows.View).Columns;cols[0].Header="目录";cols[1].Header="来源";cols[2].Header="操作范围";
        Action<int> show=k=>{
            var items=all.Where(x=>k==0||k==1&&x.Type=="Waves"||k==2&&x.Key=="held"||k==3&&x.State=="可隔离").ToList();
            Fill(items,"此分类下未发现匹配目录。");
            Say(items.Count+" 个目录   ·   目录存在不代表可以删除。请先核对听感、预设和工程。");
        };
        Tool("全部目录",()=>show(0));Tool("Waves",()=>show(1));Tool("可隔离",()=>show(3));Tool("已隔离",()=>show(2));Tool("刷新",()=>Go(10));
        Do("打开目录",OpenFolder,true);
        Do("隔离 / 恢复配置",()=>{
            var item=Selected();
            if(item.State=="仅查看")throw new IOException("只允许处理标明可隔离的用户配置。");
            C.CheckClosed("cleanup");
            if(Core.Running(new[]{"WavesLocalServer","WavesPluginServer","Waves Central","COSMOS"}).Any()&&item.Type=="Waves")throw new IOException("请先退出 Waves 应用和服务。");
            if(!Confirm(item.Location+"\n\n"+(item.Key=="held"?"恢复原目录名称？":"当前用户的整个目录会被改名隔离，可能影响同厂商多个插件和预设。若原目录重新生成，恢复时不会覆盖。请确认已退出相关应用。")))return;
            inv.Move(item);Go(10);Say("目录已改名，未删除文件。");
        });
        Do("停用插件",()=>Go(1));Do("系统卸载",()=>ShellTool("ms-settings:appsfeatures"));
        Do("Waves 说明",()=>Visit("https://www.waves.com/support/how-to-uninstall-waves-products"));show(0);
    }
}
}