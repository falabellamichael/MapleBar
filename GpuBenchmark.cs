using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MapleBar;

// A single fixed clpeak workload. No user-supplied flags, loops or tuning writes.
internal static partial class GpuBenchmark
{
    const string Hash="963C9C8F3E97DF63D2BBB24D658E1B910D86E595EF09A0AB3219BEDB8CE85700";
    static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Binary=Path.Combine(Local,"Programs","MapleBar","Benchmark","clpeak.exe");
    internal static readonly string Folder=Path.Combine(Local,"MapleBar","Benchmarks");
    static readonly SemaphoreSlim gate=new(1,1);
    // The four original fields keep older sidecars readable.
    internal sealed record Sensors(int Millivolts,double Hotspot,double Temperature,int Count,
        GpuMonitor.Profile? Profile=null,GpuMonitor.Reading[]? Readings=null);
    internal sealed record Widths(double Scalar,double Pair,double Quad,double? Seconds){
        public double Best=>Math.Max(Scalar,Math.Max(Pair,Quad));
    }
    internal sealed record Result(DateTimeOffset When,double Seconds,Widths FP32,Widths Memory,Sensors? Samples){
        public double Compute=>FP32.Best;
        public double Bandwidth=>Memory.Best;
        public string Score=>FormattableString.Invariant($"{Compute:0.00} TFLOPS   ·   {Bandwidth:0.0} GB/s");
        public string Duration=>FormattableString.Invariant($"{Seconds:0.00} s");
        public string Report=>$"RX 6750 XT  ·  Vulkan  ·  {When.ToLocalTime():MMM d, h:mm:ss tt}\n"+
            $"GPU benchmark only  ·  FP32 and VRAM read  ·  {Duration}\n{Score}\n"+
            Details(this)+"\n"+
            "Short performance check only. Stability under prolonged load is untested.";
    }
    static string Sidecar(string file)=>Path.ChangeExtension(file,"sensors.json");
    internal static Result Read(string file){
        if(new FileInfo(file).Length is <=0 or >131072)throw new InvalidDataException();
        using var doc=JsonDocument.Parse(File.ReadAllBytes(file));
        var root=doc.RootElement;
        var devices=root.GetProperty("devices");
        if(root.GetProperty("schema").GetString()!="clpeak/run"||root.GetProperty("format_version").GetInt32()!=3||
           root.GetProperty("clpeak_version").GetString()!="3.1.1"||devices.GetArrayLength()!=1||
           devices[0].GetProperty("backend").GetString()!="Vulkan"||devices[0].GetProperty("name").GetString()!="AMD Radeon RX 6750 XT"||
           root.GetProperty("log").EnumerateArray().Any(l=>l.GetProperty("level").GetString() is "error" or "fatal"))
            throw new InvalidDataException();
        static double Number(JsonElement value){
            double n=value.GetDouble();
            return double.IsFinite(n)&&n>0?n:throw new InvalidDataException();
        }
        Widths Breakdown(string id,string unit,double scale){
            var test=devices[0].GetProperty("tests").EnumerateArray().Single(t=>t.GetProperty("id").GetString()==id);
            if(test.GetProperty("unit").GetString()!=unit)throw new InvalidDataException();
            var metrics=test.GetProperty("metrics").EnumerateArray().ToArray();
            double Value(string width)=>Number(metrics.Single(m=>m.GetProperty("id").GetString()==width).GetProperty("value"))/scale;
            return new(Value("float"),Value("float2"),Value("float4"),
                test.TryGetProperty("duration_s",out var duration)?Number(duration):null);
        }
        Sensors? sensors=null;
        var extra=new FileInfo(Sidecar(file));
        if(extra.Exists&&extra.Length<131072){
            try{
                var s=JsonSerializer.Deserialize<Sensors>(File.ReadAllBytes(extra.FullName));
                if(s is {Millivolts:>0,Count:>=0 and <=320}&&(s.Readings==null||
                    (s.Readings.Length==s.Count&&s.Readings.All(r=>r!=null))))sensors=s;
            }catch(Exception e)when(BadRecord(e)){/* The clpeak data is still usable. */}
        }
        return new(root.GetProperty("generated_at").GetDateTimeOffset(),Number(root.GetProperty("duration_s")),
            Breakdown("single_precision_compute","FLOPS",1e12),Breakdown("global_memory_bandwidth","B/s",1e9),sensors);
    }
    static bool BadRecord(Exception e)=>e is IOException or InvalidDataException or JsonException or
        KeyNotFoundException or InvalidOperationException or FormatException or UnauthorizedAccessException;
    internal static Result? Latest(string? folder=null)=>Recent(folder,1).FirstOrDefault();
    internal static List<Result> Recent(string? folder=null,int limit=24){
        var results=new List<Result>();
        try{
            foreach(string file in Directory.EnumerateFiles(folder??Folder,"RX6750XT-????????-??????-???.json")
                .Where(x=>Regex.IsMatch(Path.GetFileName(x),@"^RX6750XT-\d{8}-\d{6}-\d{3}\.json$"))
                .OrderDescending(StringComparer.Ordinal).Take(36)){
                try{
                    results.Add(Read(file));
                    if(results.Count==limit)break;
                }catch(Exception e)when(BadRecord(e)){}
            }
        }catch(Exception e)when(BadRecord(e)){}
        return results;
    }
    static async Task<string> Device(CancellationToken token){
        if(!File.Exists(Binary))throw new PanelError("Install the clpeak 3.1.1 command-line benchmark using Install-Benchmark.ps1.");
        using(var stream=File.OpenRead(Binary)){
            if(Convert.ToHexString(await SHA256.HashDataAsync(stream,token))!=Hash)
                throw new PanelError("The installed clpeak executable differs from the verified release.");
        }
        var start=PcControl.Setup(Binary,"--list-devices","--vulkan");
        start.WorkingDirectory=Path.GetDirectoryName(Binary)!;
        var devices=await PcControl.Run(start,null,token);
        var pick=Regex.Matches(devices,@"(?m)^[ \t]*(vulkan:[0-9]+)[ \t]+AMD Radeon RX 6750 XT[ \t]+\[Discrete GPU\]");
        return pick.Count==1?pick[0].Groups[1].Value:throw new PanelError("Could not identify one RX 6750 XT Vulkan device.");
    }
    internal static async Task<string> Run(CancellationToken token,
        Func<ProcessStartInfo,CancellationToken,Task>? execute=null,string? folder=null){
        if(!gate.Wait(0))throw new PanelError("A GPU benchmark is already running.");
        try{
            using var stop=CancellationTokenSource.CreateLinkedTokenSource(token);
            stop.CancelAfter(TimeSpan.FromSeconds(30));
            var device=await Device(stop.Token);
            await using var monitor=new GpuMonitor();
            var profile=await monitor.Start(stop.Token);
            string path=Path.Combine(Directory.CreateDirectory(folder??Folder).FullName,
                "RX6750XT-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+".json");
            string temp=Path.ChangeExtension(path,"running.json");
            var job=PcControl.Setup(Binary,"--devices",device,"--single-precision-compute","--global-memory-bandwidth",
                "--max-time-gpu","150","--warmup","1","--output",temp);
            job.WorkingDirectory=Path.GetDirectoryName(Binary)!;
            var readings=new List<GpuMonitor.Reading>();
            var elapsed=Stopwatch.StartNew();
            Task process=execute==null?PcControl.Run(job,null,stop.Token):execute(job,stop.Token);
            try{
                while(!process.IsCompleted){
                    await Task.WhenAny(process,Task.Delay(100,stop.Token));
                    stop.Token.ThrowIfCancellationRequested();
                    if(process.IsCompleted)break;
                    var reading=await monitor.Next(elapsed,stop.Token);
                    if(reading!=null&&!process.IsCompleted)readings.Add(reading);
                }
                await process;
                stop.Token.ThrowIfCancellationRequested();
            }catch{
                stop.Cancel();
                try{await process;}catch{/* Preserve the original cancellation, timeout or sensor error. */}
                throw;
            }
            var sensors=new Sensors(profile.Millivolts,readings.Count>0?readings.Max(x=>x.Hotspot):0,
                readings.Count>0?readings.Max(x=>x.Temperature):0,readings.Count,profile,readings.ToArray());
            Result result;
            try{result=Read(temp) with{Samples=sensors};}
            catch(Exception e)when(BadRecord(e)){throw new PanelError("clpeak did not return complete FP32 and memory scores. The previous result is unchanged.");}
            await File.WriteAllTextAsync(Sidecar(path),JsonSerializer.Serialize(sensors),stop.Token);
            stop.Token.ThrowIfCancellationRequested();
            File.Move(temp,path);
            return result.Report;
        }catch(OperationCanceledException)when(!token.IsCancellationRequested){
            throw new PanelError("The 30-second GPU benchmark time limit expired.");
        }finally{gate.Release();}
    }
}
