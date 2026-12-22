using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MapleBar;

// Keep a single read-only ADLX session open for the short clpeak workload.
internal sealed class GpuMonitor : IAsyncDisposable
{
    internal sealed record Profile(int Millivolts,int? MinMHz,int? MaxMHz,int? VramMHz,int? PowerPercent,string? Timing);
    internal sealed record Reading(long Ms,double Temperature,double Hotspot,double? Load,double? CoreMHz,
        double? VramMHz,double? LiveMv,double? Watts,double? BoardWatts,double? FanRpm,double? VramMB);

    readonly Process helper;
    double lastStamp;
    public GpuMonitor(){
        if(!File.Exists(PcControl.GpuPath))throw new PanelError("The Maple AMD helper is missing.");
        helper=Process.Start(PcControl.Setup(PcControl.GpuPath,"monitor"))??throw new PanelError("Cannot start the AMD monitor.");
    }
    async Task<string> Frame(CancellationToken token){
        var data=new StringBuilder();
        while(data.Length<8192&&await helper.StandardOutput.ReadLineAsync(token) is string line){
            if(line==".")return data.ToString();
            data.Append(line).Append('\n');
        }
        throw new PanelError("AMD sensor connection ended. The previous benchmark is unchanged.");
    }

    static Dictionary<string,double> Fields(string frame){
        var values=new Dictionary<string,double>();
        foreach(Match m in Regex.Matches(frame,@"(?m)^([A-Za-z ]+?) (-?\d+(?:\.\d+)?)(?= |%|$)")){
            if(double.TryParse(m.Groups[2].Value,CultureInfo.InvariantCulture,out double n)&&double.IsFinite(n))
                values[m.Groups[1].Value]=n;
        }
        return values;
    }
    internal static Reading Parse(Dictionary<string,double> values,long ms){
        double? Metric(string name)=>values.TryGetValue(name,out double n)&&n>=0?n:null;
        if(Metric("Hotspot") is not double hot||Metric("Temperature") is not double temp)
            throw new PanelError("AMD temperature reading unavailable.");
        if(hot>=90)throw new PanelError("Benchmark stopped at the 90 °C hotspot limit.");
        return new(ms,temp,hot,Metric("Load"),Metric("Live core clock"),Metric("Live VRAM clock"),
            Metric("Live core voltage"),Metric("GPU power"),Metric("Board power"),Metric("Fan"),Metric("VRAM used"));
    }
    public async Task<Profile> Start(CancellationToken token){
        var data=await Frame(token);
        var values=Fields(data);
        Parse(values,0); // Check before launch, excluding this idle sample from the result.
        int? Setting(string key)=>values.TryGetValue(key,out double n)?(int)n:null;
        if(!data.StartsWith("GPU AMD Radeon RX 6750 XT\n",StringComparison.Ordinal)||Setting("Voltage setting") is not >0)
            throw new PanelError("Cannot confirm RX 6750 XT tuning settings.");
        lastStamp=values.GetValueOrDefault("Sample time");
        var timing=Regex.Match(data,@"(?m)^VRAM timing (default|fast)\b");
        return new((int)values["Voltage setting"],Setting("Minimum setting"),Setting("Maximum setting"),
            Setting("Maximum VRAM"),Setting("Power limit"),timing.Success?timing.Groups[1].Value:null);
    }
    public async Task<Reading?> Next(Stopwatch elapsed,CancellationToken token){
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(1));
        try{
            await helper.StandardInput.WriteAsync("s".AsMemory(),timeout.Token);
            await helper.StandardInput.FlushAsync(timeout.Token);
            var fields=Fields(await Frame(timeout.Token));
            var reading=Parse(fields,elapsed.ElapsedMilliseconds);
            double stamp=fields.GetValueOrDefault("Sample time");
            if(stamp>0&&stamp==lastStamp)return null;
            lastStamp=stamp;
            return reading;
        }catch(OperationCanceledException)when(!token.IsCancellationRequested){
            throw new PanelError("Benchmark stopped because AMD sensor readings timed out.");
        }
    }
    public async ValueTask DisposeAsync(){
        try{
            helper.StandardInput.Close();
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await helper.WaitForExitAsync(timeout.Token);
        }catch(Exception e)when(e is IOException or OperationCanceledException){
            PcControl.Stop(helper);
        }finally{helper.Dispose();}
    }
}
