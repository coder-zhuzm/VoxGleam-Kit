using System;
using System.Diagnostics;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Yuyin {
internal static class Network {
    [DllImport("iphlpapi.dll")]
    static extern uint GetExtendedTcpTable(IntPtr table, ref int size,bool sort,int family,int kind,int reserved);
    internal static List<Item> Inspect(){
        var result=new List<Item>();
        var hosts=new Dictionary<int,string>();
        foreach(string name in new[]{"Studio One","Studio Pro","Fender Studio Pro"})
            foreach(var p in Process.GetProcessesByName(name))using(p)hosts[p.Id]=name;
        int bytes=0;
        GetExtendedTcpTable(IntPtr.Zero,ref bytes,false,2,5,0);
        for(int i=0;i<3;i++){
            IntPtr table=Marshal.AllocHGlobal(bytes);
            try{
                uint code=GetExtendedTcpTable(table,ref bytes,false,2,5,0);
                if(code==122)continue;
                if(code!=0)throw new System.ComponentModel.Win32Exception((int)code);
                int count=Marshal.ReadInt32(table);
                var active=new HashSet<int>();
                for(int n=0;n<count;n++){
                    int a=4+n*24;
                    int pid=Marshal.ReadInt32(table,a+20);
                    if(!hosts.ContainsKey(pid)||Marshal.ReadInt32(table,a)!=5)continue;
                    var remote=new IPAddress((uint)Marshal.ReadInt32(table,a+12));
                    int port=Marshal.ReadByte(table,a+16)*256+Marshal.ReadByte(table,a+17);
                    result.Add(new Item(hosts[pid],pid.ToString(),"已连接",remote+":"+port));active.Add(pid);
                }
                foreach(var pair in hosts)if(!active.Contains(pair.Key))result.Add(new Item(pair.Value,pair.Key.ToString(),"正在运行","暂无已建立的 IPv4 TCP 连接"));
                return result;
            }finally{Marshal.FreeHGlobal(table);}
        }
        throw new InvalidOperationException("连接列表正在变化，请重试。");
    }
}
}