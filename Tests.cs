using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls;
namespace Yuyin {
internal class Tests {
    sealed class FakeServer:System.Net.Http.HttpMessageHandler{
        readonly int mode;
        internal FakeServer(int m){mode=m;}
        protected override System.Threading.Tasks.Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage req,CancellationToken token){
            var reply=new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK);
            if(mode==1){
                reply.StatusCode=System.Net.HttpStatusCode.Redirect;
                reply.Headers.Location=new Uri("http://example.org/unsafe");
            }else if(mode==2)reply.Content=new System.Net.Http.StringContent("html",System.Text.Encoding.UTF8,"text/html");
            else{
                reply.Content=new System.Net.Http.ByteArrayContent(new byte[]{1,2,3,4});
                if(mode==3)reply.Content.Headers.ContentLength=23;
            }
            return System.Threading.Tasks.Task.FromResult(reply);
        }
    }
    static int n;
    static void Check(bool x,string label){if(!x)throw new Exception("FAIL: "+label);Console.WriteLine("PASS "+(++n)+" "+label);}
    static void Put(string path,string s){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,s);}
    static void Throws(Action a,string label){
        bool stopped=false;
        try{a();}catch(IOException){stopped=true;}catch(InvalidDataException){stopped=true;}
        Check(stopped,label);
    }
    static int CountButtons(DependencyObject node){
        if(node==null)return 0;
        int count=node is Button?1:0;
        foreach(object child in LogicalTreeHelper.GetChildren(node)){
            var dep=child as DependencyObject;
            if(dep!=null)count+=CountButtons(dep);
        }
        return count;
    }
    static void Render(Window w,string file,int width=1400,int height=900){
        string dir=Path.GetDirectoryName(file);
        if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
        foreach(string viewName in new[]{"HomeScroll","UtilityScroll","CustomScroll","Detail"}){
            var el=w.FindName(viewName) as UIElement;
            if(el!=null)Motion.FadeSlideIn(el,1.0,0,0);
        }
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Loaded,new Action(()=>{}));
        var grid=(FrameworkElement)w.Content;
        grid.InvalidateMeasure();
        grid.Measure(new Size(width,height));grid.Arrange(new Rect(0,0,width,height));grid.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Render,new Action(()=>{}));
        grid.Measure(new Size(width,height));grid.Arrange(new Rect(0,0,width,height));grid.UpdateLayout();
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(grid);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var s=File.Create(file))encoder.Save(s);
    }
    [STAThread] public static int Main(){
      try{
        string root=Path.Combine(Path.GetTempPath(),"VoxKit-test-"+Guid.NewGuid().ToString("N"));
        var core=new Core(Path.Combine(root,"Roaming"),Path.Combine(root,"Local"),Path.Combine(root,"system","hosts"),Path.Combine(root,"pf"),Path.Combine(root,"x86"));
        string profile=core.Profile("S6");
        string scan=Path.Combine(profile,"Plugins-zh.settings");
        string vst=Path.Combine(profile,"Vstplugins.settings");
        string block=Path.Combine(profile,"PluginBlacklist.settings");
        Put(scan,"sample");Put(vst,"keep");Put(block,"original");Put(Path.Combine(profile,"AudioEngine.settings"),"keep");
        Put(Path.Combine(core.Profile("S7"),"Plugins-en.settings"),"other");
        var row=core.Profiles().Single(x=>x.Key=="S6");
        Check(row.Paths.Length==2,"scan allowlist");
        core.Reset(row);
        Check(!File.Exists(scan)&&!File.Exists(block)&&File.ReadAllText(vst)=="keep","cache reset with paths preserved");
        Check(File.ReadAllText(Path.Combine(core.Profile("S7"),"Plugins-en.settings"))=="other","version isolation");
        var saved=core.History().Single();Put(scan,"rebuilt");core.Restore(saved);
        Check(File.ReadAllText(scan)=="sample"&&File.ReadAllText(block)=="original","cache restored");
        Check(core.History().Any(x=>x.Paths.Any(s=>File.ReadAllText(s)=="rebuilt")),"restore safety copy");
        foreach(var p in core.Players){
            foreach(string f in p.Value)Put(f,"settings");
            var folder=core.Save(p.Key,p.Value);
            foreach(string f in p.Value)Put(f,"new settings");
            core.Restore(core.History().Single(x=>x.Location==folder));
            Check(p.Value.All(x=>File.ReadAllText(x)=="settings"),p.Key+" roundtrip");
        }
        Put(core.Hosts,"127.0.0.1 localhost");
        byte[] before=Core.Read(core.Hosts);
        core.SaveHosts(before,System.Text.Encoding.UTF8.GetBytes("127.0.0.1 example.test"));
        Throws(()=>core.SaveHosts(before,before),"hosts stale edit rejected");
        core.Restore(core.History().Single(r=>r.Key=="Hosts"));
        Check(Core.Read(core.Hosts).SequenceEqual(before),"hosts roundtrip");
        Throws(()=>core.Save("Hosts",new[]{vst}),"prevent unrelated files");
        Put(saved.Paths[0],"damaged");
        Throws(()=>core.Restore(saved),"reject corrupted data");
        Put(Path.Combine(saved.Location,"unrelated.txt"),"bad");
        Throws(()=>core.Restore(saved),"reject unexpected snapshot content");
        int missed;
        string wav=Path.Combine(core.Roots[0],"Waves","WaveShell-Test.vst3");
        Put(wav,"demo");Put(Path.Combine(core.Roots[0],"Bundle.vst3","Contents","x.dll"),"demo");
        Put(Path.Combine(core.Roots[1],"Synth.dll"),"demo");
        Put(Path.Combine(core.Roots[2],"Sample.clap"),"demo");
        var plugs=core.Plugins(null,out missed);
        Check(plugs.Count==4&&missed==0,"VST3 CLAP DLL and bundle detection");
        var wave=plugs.Single(x=>x.Location==wav);
        core.Toggle(wave);Check(File.Exists(wav+Core.Off)&&!File.Exists(wav),"disabled");
        var off=core.Plugins(null,out missed).Single(x=>x.Key=="off");
        core.Toggle(off);Check(File.ReadAllText(wav)=="demo","enabled");
        var bundle=plugs.Single(i=>i.Name=="Bundle.vst3");
        core.Toggle(bundle,wave);
        var both=core.Plugins(null,out missed).Where(x=>x.Key=="off").ToArray();
        Check(both.Length==2,"batch disable");
        core.Toggle(both);
        Check(File.Exists(wav)&&Directory.Exists(bundle.Location),"batch restore including directory");
        Throws(()=>core.Toggle(wave,plugs.Single(x=>x.Name=="Synth.dll")),"skip shared DLL in batch");
        Put(wav+Core.Off,"old");
        Throws(()=>core.Toggle(bundle,wave),"preflight conflict");
        Check(Directory.Exists(bundle.Location),"batch conflict preserved original");
        Throws(()=>core.Toggle(wave),"rename collision");
        Check(File.ReadAllText(wav+Core.Off)=="old","no overwrite");
        var other=Path.Combine(root,"unrelated","sample.dll");Put(other,"other");
        Throws(()=>core.Toggle(new Item("sample.dll","dll","",other,"on")),"custom folder read only");
        Put(Path.Combine(core.Profile("S3x86"),"Plugins-zh.settings"),"old");
        Check(core.Profiles().Any(r=>r.Type=="x86"),"Studio One x86");
        foreach(var key in new[]{"C13","C14","C15"}){
            var here=core.Profile(key);
            foreach(string name in new[]{"VstPlugInfo","Vst2xBlacklist","Vst2xPlugins","Defaults","Port Setup"})Put(Path.Combine(here,name+".xml"),name);
            var host=core.Profiles().Single(r=>r.Key==key);
            Check(host.Paths.Length==3,key+" known caches");
            core.Reset(host);
            Check(File.Exists(Path.Combine(here,"Port Setup.xml"))&&File.Exists(Path.Combine(here,"Defaults.xml")),key+" preferences preserved");
            core.Restore(core.History().Single(r=>r.Key==key));
            Check(File.ReadAllText(Path.Combine(here,"VstPlugInfo.xml"))=="VstPlugInfo",key+" restored");
        }
        var entries=Catalog.Parse(Catalog.Defaults);
        Check(entries.Count==24&&entries.Select(x=>x.Type).Distinct().Count()==6,"6 categories 24 links");
        Check(Catalog.Parse(Catalog.Defaults.Concat(Catalog.Defaults)).Count==entries.Count,"catalog duplicate suppression");
        Throws(()=>Catalog.Link("file:///bad"),"reject local URI");
        Throws(()=>Catalog.Link("https://localhost/example"),"reject localhost");
        Throws(()=>Catalog.Link("https://test:pwd@example.org"),"reject user info");
        Throws(()=>Catalog.Parse(new[]{"错误分类|abc|https://example.org"}),"reject bad category");
        Check(Catalog.Parse(new[]{"更多功能|abc|https://example.org|https://example.org/x.zip"})[0].Key.EndsWith("x.zip"),"direct link parsing");
        var level=Endpoint.Parse("sample|0.7|1");Check(level.Mute&&level.Level==0.7f&&level.Line=="sample|0.7|1","audio snapshot roundtrip");
        Throws(()=>Endpoint.Parse("sample|2|1"),"invalid volume");
        Throws(()=>Endpoint.Parse("sample|NaN|0"),"invalid floating point");
        var inv=new Inventory(Path.Combine(root,"pf"),Path.Combine(root,"x86"),Path.Combine(root,"data"),core.Local,core.Roam,Path.Combine(root,"docs"),Path.Combine(root,"public"));
        var dir=Path.Combine(core.Roam,"Waves Audio");
        Put(Path.Combine(dir,"sample.bin"),"mine");
        Put(Path.Combine(core.Roam,"VST3 Presets","test.bin"),"keep");
        var wr=inv.Scan().Single(r=>r.Location==dir);
        inv.Move(wr);
        Check(Directory.Exists(dir+Inventory.Suffix),"quarantine configuration");
        var hold=inv.Scan().Single(r=>r.Key=="held");
        Directory.CreateDirectory(dir);
        Throws(()=>inv.Move(hold),"reject overwrite restoring folder");
        Directory.Move(dir,dir+".conflict");
        inv.Move(hold);
        Check(File.ReadAllText(Path.Combine(dir,"sample.bin"))=="mine","restore quarantined settings");
        Throws(()=>inv.Move(inv.Scan().Single(r=>r.Name=="VST3 Presets")),"protect presets");
        string output=Path.Combine(root,"download.bin");
        Action<int> fetch=mode=>Catalog.Fetch(new Uri("https://example.org/sample"),output,CancellationToken.None,msg=>{},new FakeServer(mode)).GetAwaiter().GetResult();
        Throws(()=>fetch(1),"reject downgrade redirect");
        Throws(()=>fetch(2),"reject html content");
        Throws(()=>fetch(3),"reject incomplete data");
        Check(!File.Exists(output)&&Directory.GetFiles(root,"*.part").Length==0,"no partial artifact");
        fetch(0);
        Check(File.ReadAllBytes(output).SequenceEqual(new byte[]{1,2,3,4}),"mock download roundtrip");
        Throws(()=>fetch(0),"no overwrite download");
        Check(new[]{"regedit.exe","notepad.exe","WF.msc","sndvol.exe","mmsys.cpl","firewall.cpl","ncpa.cpl","UserAccountControlSettings.exe","taskmgr.exe","control.exe","powercfg.cpl","devmgmt.msc","resmon.exe"}.All(tool=>File.Exists(App.ToolPath(tool))),"Windows shortcut paths");
        Check(App.CurrentPlan()!=Guid.Empty,"read power plan");
        string example="127.0.0.1 localhost # test\0end\r\n::1 localhost";
        var utf=new System.Text.UTF8Encoding(false,true);
        var exampleBytes=utf.GetBytes(example);
        var doc=new HostText(exampleBytes);
        Check(doc.Count==1&&doc.Line==1&&doc.Display.Contains("␀"),"isolated NUL shown");
        Check(doc.Encode(doc.Display).SequenceEqual(exampleBytes),"NUL exact roundtrip");
        Check(utf.GetString(doc.Encode(doc.Display+" # new"))==example+" # new","NUL kept when editing elsewhere");
        Check(utf.GetString(doc.Encode(doc.Display.Replace("␀"," ")))==example.Replace('\0',' '),"explicit repair");
        Throws(()=>doc.Encode(doc.Display+"␀"),"reject injected NUL");
        var ambiguous=new HostText(utf.GetBytes("127.0.0.1 test\0abc # other"));
        Throws(()=>ambiguous.Encode(ambiguous.Display+" ok"),"invalid active rule blocked");
        var literal=new HostText(utf.GetBytes("# ␀\0"));
        Check(literal.Marker!="␀"&&utf.GetString(literal.Encode(literal.Display+"!"))=="# ␀\0!","literal glyph preserved");
        foreach(var enc in new System.Text.Encoding[]{new System.Text.UTF8Encoding(true),new System.Text.UnicodeEncoding(false,true),new System.Text.UnicodeEncoding(true,true),new System.Text.UTF32Encoding(false,true)}){
            var input=enc.GetPreamble().Concat(enc.GetBytes("# 中文\n::1 localhost")).ToArray();
            var test=new HostText(input);
            Check(test.Count==0&&test.Encode(test.Display+" # new").SequenceEqual(enc.GetPreamble().Concat(enc.GetBytes("# 中文\n::1 localhost # new"))),"BOM "+enc.WebName);
        }
        Throws(()=>new HostText(new byte[300]),"binary rejected");
        Throws(()=>new HostText(new byte[HostText.Limit+1]),"size cap");
        Throws(()=>new HostText(new byte[]{255,254,1}),"invalid UTF16");
        Check(new HostText(new byte[0]).Display=="","empty readable");
        File.WriteAllBytes(core.Hosts,exampleBytes);
        core.SaveHosts(exampleBytes,doc.Encode(doc.Display.Replace("␀"," ")));
        var exact=core.History().First(x=>x.Key=="Hosts"&&Core.Read(x.Paths[0]).SequenceEqual(exampleBytes));
        core.Restore(exact);
        Check(Core.Read(core.Hosts).SequenceEqual(exampleBytes),"NUL backup restore");
        var app=new Application();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var ui=new App(core);
        var verLabel=(TextBlock)ui.Win.FindName("VersionLabel");
        Check(verLabel.Text.StartsWith("v",StringComparison.Ordinal)&&verLabel.Text.Contains(ui.VersionText)&&!verLabel.Text.Contains("0.2.1"),"dynamic version label");
        ui.Win.Width=1400;ui.Win.Height=900;ui.UpdateResponsiveLayout();
        Render(ui.Win,"Home.png",1400,900);
        string profileFile=Path.Combine(ui.DataDir,"resources.txt");
        Put(profileFile,"# 公告=test");
        Check(ui.Branding("# 公告=","default")=="test","local announcement");
        File.Move(profileFile,profileFile+".test");
        for(int i=1;i<=10;i++){
            ui.Go(i);
            var nav=((Panel)ui.Win.FindName("Nav")).Children.OfType<Button>().Single(b=>(int)b.Tag==i);
            Check(nav.Background.ToString().EndsWith("28534A"),"active navigation "+i);
            if(i==1){
                for(int k=0;k<200&&ui.Rows.Items.Count==0;k++){
                    Thread.Sleep(10);
                    Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                }
                Check(ui.Rows.Items.Count==5,"async plugin list");
                ui.search.Text="WaveShell";
                ui.SetTheme(true,false);
                Check(ui.IsDark&&ui.PageIndex==1&&ui.search.Text=="WaveShell","dark switch preserves plugins page and search");
                Check(ui.Win.FindResource("AppBackground").ToString().EndsWith("141A1B")&&nav.Background.ToString().EndsWith("28443C"),"dark theme brushes active");
                Check(Theme.LoadPreference(ui.DataDir),"dark theme preference persisted");
                ui.SetTheme(false,false);
                Check(!ui.IsDark&&ui.PageIndex==1&&ui.search.Text=="WaveShell","light switch preserves plugins search");
                Check(ui.Win.FindResource("AppBackground").ToString().EndsWith("F7F8F4")&&nav.Background.ToString().EndsWith("28534A"),"light theme brushes restored");
                Check(!Theme.LoadPreference(ui.DataDir),"light theme preference persisted");
                ui.search.Text="";
            }
            if(ui.Rows.Items.Count>0)ui.Rows.SelectedIndex=0;
            if(i==5){
                var editor=(TextBox)ui.Win.FindName("Editor");
                Check(editor.Text.Contains("␀")&&editor.SelectedText=="␀","host page marker selected");
                Check(((TextBlock)ui.Win.FindName("Info")).Text.Contains("空字符"),"host warning visible");
                bool locked=editor.IsReadOnly;editor.IsReadOnly=false;
                ui.ReplaceMarker();
                Check(editor.Text.Contains("test end")&&Core.Read(core.Hosts).SequenceEqual(exampleBytes),"repair in editor only");
                string editedHosts=editor.Text;
                Check(ui.dirty,"hosts dirty state set");
                ui.SetTheme(true,false);
                Check(ui.IsDark&&ui.PageIndex==5&&editor.Text==editedHosts&&ui.dirty,"dark switch preserves hosts editor and dirty state");
                ui.SetTheme(false,false);
                Check(!ui.IsDark&&ui.PageIndex==5&&editor.Text==editedHosts&&ui.dirty,"light switch preserves hosts editor and dirty state");
                editor.IsReadOnly=locked;
                typeof(App).GetField("dirty",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(ui,false);
            }
            if(i==7){
                var utility=(StackPanel)ui.Win.FindName("Utility");
                Check(utility.Children.Count==4,"system tool groups");
                Check(CountButtons(utility)==28,"system tool 28 items");
            }
            if(i==8)Check(ui.Rows.Items.Count==24,"catalog rendered");
            if(i==9)Console.WriteLine("Endpoints: "+ui.Rows.Items.Count);
            ui.Win.Width=1400;ui.Win.Height=900;ui.UpdateResponsiveLayout();
            Render(ui.Win,"Page"+i+".png",1400,900);
            Check(((TextBlock)ui.Win.FindName("Heading")).Text.Length>0,"render "+i);
        }
        string[] pageSlugs={
            "00-home","01-plugins","02-scan-reset","03-players","04-backups",
            "05-hosts","06-network","07-system","08-resources","09-audio","10-cleanup"
        };
        var shotFiles=new System.Collections.Generic.List<string>();
        string shotsRoot="ci-shots";
        Directory.CreateDirectory(Path.Combine(shotsRoot,"light"));
        Directory.CreateDirectory(Path.Combine(shotsRoot,"dark"));
        var toastHost=ui.Win.FindName("ToastHost") as UIElement;
        if(toastHost!=null)toastHost.Visibility=Visibility.Collapsed;
        for(int p=0;p<pageSlugs.Length;p++){
            ui.SetTheme(false,false);
            ui.Go(p);
            if(p==1){
                for(int k=0;k<200&&ui.Rows.Items.Count==0;k++){
                    Thread.Sleep(10);
                    Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                }
            }
            if(ui.Rows.Items.Count>0)ui.Rows.SelectedIndex=0;
            ui.Win.Width=1400;ui.Win.Height=900;ui.UpdateResponsiveLayout();
            string lightPath=Path.Combine(shotsRoot,"light",pageSlugs[p]+".png");
            Render(ui.Win,lightPath,1400,900);
            shotFiles.Add(lightPath);
            ui.SetTheme(true,false);
            var darkNav=((Panel)ui.Win.FindName("Nav")).Children.OfType<Button>().Single(b=>(int)b.Tag==p);
            Check(darkNav.Background.ToString().EndsWith("28443C"),"dark active navigation "+p);
            ui.Win.Width=1400;ui.Win.Height=900;ui.UpdateResponsiveLayout();
            string darkPath=Path.Combine(shotsRoot,"dark",pageSlugs[p]+".png");
            Render(ui.Win,darkPath,1400,900);
            shotFiles.Add(darkPath);
        }
        ui.SetTheme(false,false);
        ui.Go(0);
        ui.Win.Width=900;ui.Win.Height=596;ui.UpdateResponsiveLayout();
        string narrowHome=Path.Combine(shotsRoot,"narrow-home.png");
        Render(ui.Win,narrowHome,900,596);
        shotFiles.Add(narrowHome);
        ui.Go(1);
        for(int k=0;k<200&&ui.Rows.Items.Count==0;k++){
            Thread.Sleep(10);
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        }
        if(ui.Rows.Items.Count>0)ui.Rows.SelectedIndex=0;
        ui.Win.Width=900;ui.Win.Height=596;ui.UpdateResponsiveLayout();
        string narrowPlugins=Path.Combine(shotsRoot,"narrow-plugins.png");
        Render(ui.Win,narrowPlugins,900,596);
        shotFiles.Add(narrowPlugins);
        Check(shotFiles.Count==24&&shotFiles.All(f=>File.Exists(f)&&new FileInfo(f).Length>1000),"24 WPF screenshots captured");
        ui.Win.Close();
        Console.WriteLine("OK "+n);
        return 0;
      }catch(Exception ex){for(var err=ex;err!=null;err=err.InnerException)Console.Error.WriteLine(err.GetType().Name+" "+err.Message);return 1;}
    }
}
}