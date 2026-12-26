using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Controls;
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
    void AudioPage(){
        var c=((GridView)Rows.View).Columns;
        c[0].Header="设备";c[1].Header="通道";c[2].Header="主音量";c[3].Header="默认用途";
        endpoints.Clear();
        var errors=new List<string>();
        for(int f=0;f<2;f++)for(int r=0;r<3;r++){
            try{
                var e=Endpoint.Access(f,r);
                var row=new Item(e.Name,f==0?"播放":"录音",e.Status,new[]{"系统","多媒体","通信"}[r]+"  ·  "+e.Id);
                endpoints.Add(row,e);
            }catch(Exception ex){errors.Add(ex.Message);}
        }
        Tool("刷新",()=>Go(9));Tool("声音设置",()=>ShellTool("mmsys.cpl"));Tool("应用音量",()=>ShellTool("ms-settings:apps-volume"));
        Fill(endpoints.Keys.ToList(),"未读取到默认音频设备。请检查声卡和音频服务。");
        Do("备份所选通道",()=>EndpointAction(false),true);Do("还原所选通道",()=>EndpointAction(true));
        Do("查看快照目录",()=>{if(!Directory.Exists(AudioDir))throw new IOException("还没有通道快照。");Explore(AudioDir);});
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
            Say("已保存   ·   "+e.Name+"   ·   "+current.Status);return;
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
        Go(9);Say("已还原选定设备的音量和静音状态");
    }
}
}