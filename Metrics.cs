using Microsoft.Win32;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace MapleBar;

internal readonly record struct Sample(double Cpu,double Ram,double Gpu,double Disk,double Read,double Write,
    double Down,double Up,double UsedRam,double TotalRam,double VideoUsed,long Ticks);

internal sealed class Metrics : IDisposable
{
    const double NA=double.NaN;
    [StructLayout(LayoutKind.Sequential)]
    struct Memory {public uint Length,Load; public ulong Total,Avail,Page,FreePage,Virtual,FreeVirtual,Extended;}
    [DllImport("kernel32")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory data);
    [DllImport("pdh",CharSet=CharSet.Unicode)] static extern uint PdhOpenQuery(string? source,nuint data,out nint query);
    [DllImport("pdh",CharSet=CharSet.Unicode)] static extern uint PdhAddEnglishCounter(nint query,string path,nuint data,out nint counter);
    [DllImport("pdh")] static extern uint PdhCollectQueryData(nint query);
    [DllImport("pdh")] static extern uint PdhCloseQuery(nint query);
    [DllImport("pdh")] static extern uint PdhGetFormattedCounterValue(nint counter,uint format,nint type,out Value value);
    [DllImport("pdh",EntryPoint="PdhGetFormattedCounterArrayW")]
    static extern uint ReadMany(nint counter,uint format,ref uint size,out uint n,nint data);
    [StructLayout(LayoutKind.Sequential)] struct Value { public uint Status; public double Number; }
    [StructLayout(LayoutKind.Sequential)] struct NamedValue { public nint Name; public Value Val; }
    const uint Format=0x200|0x8000; // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100
    nint query, diskRead, diskWrite, idleTime, gpuLoad, videoRam;
    bool started;
    byte[] counterBuffer=[];
    readonly Dictionary<string,double> totals=new(StringComparer.OrdinalIgnoreCase);
    ulong idle0,total0;
    readonly Dictionary<string,(long down,long up)> last=new();
    NetworkInterface[] interfaces=[];
    long lastScan,lastTicks;
    public string Adapter {get;private set;}="Offline";
    public string CpuName {get;}=ReadCpu();
    public string GpuName {get;}
    public long Capacity {get;}

    static string ReadCpu()
    {
        using var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        return ((string?)key?.GetValue("ProcessorNameString"))?.Trim()??"Processor";
    }
    static (string,long) Video()
    {
        using var root=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        (string,long) best=("Graphics",0);
        if(root!=null)foreach(string key in root.GetSubKeyNames().Where(n=>int.TryParse(n,out _))){
            using var adapter=root.OpenSubKey(key);
            if(adapter?.GetValue("HardwareInformation.qwMemorySize") is long size && size>best.Item2 &&
               adapter.GetValue("DriverDesc") is string name)best=(name,size);
        }
        return best;
    }
    public Metrics()=>(GpuName,Capacity)=Video();
    void StartCounters()
    {
        started=true;
        if(PdhOpenQuery(null,0,out query)!=0)return;
        nint Add(string path)=>PdhAddEnglishCounter(query,path,0,out var counter)==0?counter:0;
        idleTime=Add(@"\PhysicalDisk(_Total)\% Idle Time");
        diskRead=Add(@"\PhysicalDisk(_Total)\Disk Read Bytes/sec");
        diskWrite=Add(@"\PhysicalDisk(_Total)\Disk Write Bytes/sec");
        gpuLoad=Add(@"\GPU Engine(*)\Utilization Percentage");
        videoRam=Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
    }
    static double Single(nint c)=>c!=0 && PdhGetFormattedCounterValue(c,Format,0,out var v)==0 && v.Status<=1?v.Number:NA;
    double Many(nint c,bool engine)
    {
        if(c==0)return NA;
        // PDH returns absolute name pointers into the same block. Pin once, grow on
        // PDH_MORE_DATA, and use bounded spans while the buffer is still in scope.
        for(int attempt=0;attempt<3;attempt++){
            uint bytes=(uint)counterBuffer.Length;
            nint ptr=bytes==0?0:Marshal.UnsafeAddrOfPinnedArrayElement(counterBuffer,0);
            var status=ReadMany(c,Format,ref bytes,out var count,ptr);
            if(status==0x800007D2 && bytes is >0 and <=16*1024*1024){
                int capacity=Math.Min(16*1024*1024,(int)bytes+8192);
                counterBuffer=GC.AllocateUninitializedArray<byte>(capacity,pinned:true);
                continue;
            }
            if(status!=0||ptr==0||bytes>counterBuffer.Length)return NA;
            var data=counterBuffer.AsSpan(0,(int)bytes);
            var items=MemoryMarshal.Cast<byte,NamedValue>(data);
            if(count>items.Length)return NA;
            double peak=NA;
            totals.Clear();
            var sums=totals.GetAlternateLookup<ReadOnlySpan<char>>();
            foreach(ref readonly var it in items[..(int)count]){
                if(it.Val.Status>1||!double.IsFinite(it.Val.Number))continue;
                if(double.IsNaN(peak))peak=0;
                double x=it.Val.Number;
                if(x<=0)continue;
                if(engine){
                    // Processes share a GPU engine. Sum within each engine, then use the busiest engine.
                    long offset=it.Name-ptr;
                    if(offset<0||offset>=bytes)continue;
                    ReadOnlySpan<char> name=MemoryMarshal.Cast<byte,char>(data[(int)offset..]);
                    int end=name.IndexOf('\0');
                    if(end<0)continue;
                    name=name[..end];
                    int idx=name.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);
                    if(idx<0)continue;
                    var id=name[idx..];
                    sums.TryGetValue(id,out var v);
                    sums[id]=x+=v;
                }
                peak=Math.Max(peak,x);
            }
            return engine?Math.Min(100,peak):peak;
        }
        return NA;
    }
    static bool Physical(NetworkInterface a)
    {
        if(a.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetFx or NetworkInterfaceType.FastEthernetT))return false;
        string s=a.Description.ToLowerInvariant();
        return !new[]{"virtual","wireguard","vpn","wan miniport","loopback","tailscale","wfp ","filter","packet scheduler","tap-windows","vmware","hyper-v"}.Any(s.Contains);
    }
    (double,double) Network(long ticks)
    {
        if(lastScan==0 || Stopwatch.GetElapsedTime(lastScan,ticks).TotalSeconds>=10){
            interfaces=NetworkInterface.GetAllNetworkInterfaces().Where(a=>a.OperationalStatus==OperationalStatus.Up && Physical(a)).ToArray();
            Adapter=interfaces.Length==0?"Offline":string.Join(" + ",interfaces.Select(a=>a.Name));
            var keys=interfaces.Select(a=>a.Id).ToHashSet();
            foreach(var id in last.Keys.Where(id=>!keys.Contains(id)).ToArray())last.Remove(id);
            lastScan=ticks;
        }
        long down=0,up=0;
        double dt=Stopwatch.GetElapsedTime(lastTicks,ticks).TotalSeconds;
        foreach(var a in interfaces){
            try{
                var s=a.GetIPStatistics();
                if(last.TryGetValue(a.Id,out var was)){
                    down+=Math.Max(0,s.BytesReceived-was.down);up+=Math.Max(0,s.BytesSent-was.up);
                }
                last[a.Id]=(s.BytesReceived,s.BytesSent);
            }catch(NetworkInformationException){lastScan=0;}
        }
        lastTicks=ticks;
        return dt>0?(down/dt,up/dt):(0,0);
    }
    public Sample Read()
    {
        if(!started)StartCounters(); // First read runs on the sampler thread, after the bar appears.
        long ticks=Stopwatch.GetTimestamp();
        var mem=new Memory{Length=(uint)Marshal.SizeOf<Memory>()};
        GlobalMemoryStatusEx(ref mem);
        double used=mem.Total-mem.Avail;
        double cpu=NA;
        if(GetSystemTimes(out var idle,out var kernel,out var user)){
            ulong total=kernel+user;
            if(total0!=0 && total>total0)cpu=Math.Clamp(100-100d*(idle-idle0)/(total-total0),0,100);
            idle0=idle;total0=total;
        }
        (double down,double up) net;
        try{net=Network(ticks);}catch(NetworkInformationException){net=(NA,NA);}
        bool ok=query!=0 && PdhCollectQueryData(query)==0;
        return new(cpu,mem.Total>0?100*used/mem.Total:NA,ok?Many(gpuLoad,true):NA,
            ok?Math.Clamp(100-Single(idleTime),0,100):NA,ok?Single(diskRead):NA,ok?Single(diskWrite):NA,
            net.down,net.up,used,mem.Total,ok?Many(videoRam,false):NA,ticks);
    }
    public void Dispose(){if(query!=0){PdhCloseQuery(query);query=0;}}
}
