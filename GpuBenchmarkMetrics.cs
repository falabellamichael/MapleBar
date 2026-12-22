using System.Globalization;
using System.Text;
using static System.FormattableString;

namespace MapleBar;

internal static partial class GpuBenchmark
{
    internal sealed record Metric(string Name,string Unit,Func<GpuMonitor.Reading,double?> Read,string? Missing=null){
        internal string? AverageAndPeak(GpuMonitor.Reading[] rows){
            var values=rows.Select(Read).OfType<double>().ToArray();
            return values.Length==0?Missing:Invariant($"{values.Average():0.#} / {values.Max():0.#} {Unit}");
        }
    }
    // Older saved runs may contain literal zeros. Filter them for both the chart
    // and the report without changing the raw files or valid zeros on other sensors.
    static readonly Metric memoryClock=new("VRAM clock","MHz",r=>r.VramMHz is >0?r.VramMHz:null,"Unavailable");
    internal static readonly Metric[] Metrics=[
        new("GPU load","%",r=>r.Load), new("Core","MHz",r=>r.CoreMHz),
        memoryClock, new("Live voltage","mV",r=>r.LiveMv),
        new("GPU power","W",r=>r.Watts), new("Board power","W",r=>r.BoardWatts),
        new("Fan","RPM",r=>r.FanRpm), new("VRAM used","MB",r=>r.VramMB),
        new("GPU temp","°C",r=>r.Temperature), new("Hotspot","°C",r=>r.Hotspot),
        new("Hotspot − GPU","°C",r=>r.Hotspot-r.Temperature)
    ];
    internal static string Details(Result result,bool includeTable=true){
        var text=new StringBuilder();
        if(result.Samples is {} s){
            text.AppendLine($"Voltage setting {s.Millivolts} mV  ·  {s.Count} samples");
            if(s.Profile is {MinMHz:{} min,MaxMHz:{} max,VramMHz:{} ram,PowerPercent:{} power} setup)
                text.AppendLine($"Core {min}–{max} MHz  ·  VRAM limit {ram} MHz {setup.Timing}  ·  Power limit {power:+0;-0;0}%");
            if(s.Readings is {Length:>0} rows){
                if(includeTable){
                    text.AppendLine().AppendLine("During run  ·  average / peak");
                    foreach(var metric in Metrics)
                        if(metric.AverageAndPeak(rows) is {} values)
                            text.AppendLine($"{metric.Name}  {values}");
                }
                int clocks=rows.Count(r=>memoryClock.Read(r)!=null);
                if(clocks==0)
                    text.AppendLine($"No usable VRAM clock readings in {rows.Length} samples. Bandwidth is measured separately.");
                else if(clocks<rows.Length)
                    text.AppendLine($"VRAM clock uses {clocks} of {rows.Length} samples. Missing readings were excluded.");

                // Do not mix the idle ramp with loaded clocks, or compare unrelated peaks.
                var loaded=rows.Where(r=>r.Load>=90).ToArray();
                if(loaded.Length>=3){
                    var means=new List<string>();
                    void Mean(string unit,Func<GpuMonitor.Reading,double?> select){
                        if(loaded.Average(select) is double n)means.Add(Invariant($"{n:0.#} {unit}"));
                    }
                    Mean("MHz core",r=>r.CoreMHz);
                    Mean("mV live",r=>r.LiveMv);
                    Mean("W GPU",r=>r.Watts);
                    if(means.Count>0)text.AppendLine().AppendLine($"At ≥90% load  ·  {loaded.Length} samples, averages")
                        .AppendLine(string.Join("  ·  ",means));
                }else if(rows.Any(r=>r.Load!=null))
                    text.AppendLine($"Only {loaded.Length} samples at ≥90% load. Too few for loaded averages.");
            }else{
                if(s.Count>0)text.AppendLine($"Sampled highs {s.Temperature:0.#} °C GPU, {s.Hotspot:0.#} °C hotspot");
                text.AppendLine("No detailed sensor trace saved for this run.");
            }
            text.AppendLine();
        }
        static string Series(Widths w,string unit){
            var duration=w.Seconds is double seconds?Invariant($"  ·  {seconds:0.00} s"):"";
            return Invariant($"{w.Scalar:0.00} / {w.Pair:0.00} / {w.Quad:0.00} {unit}{duration}");
        }
        return text.AppendLine("Vector width  ·  scalar / 2-wide / 4-wide")
            .AppendLine("FP32  "+Series(result.FP32,"TFLOPS"))
            .Append("VRAM  "+Series(result.Memory,"GB/s")).ToString();
    }

    internal static string Compare(IReadOnlyList<Result> recent){
        var runs=recent.Where(r=>r.Samples!=null).ToArray();
        if(runs.Length==0)return "No saved benchmark with a recorded voltage setting.";
        var text=new StringBuilder($"RX 6750 XT  ·  {runs.Length} saved run{(runs.Length==1?"":"s")} by voltage setting\n");
        static string Spread(IEnumerable<double> scores,string format){
            var list=scores.ToArray();
            string F(double n)=>n.ToString(format,CultureInfo.InvariantCulture);
            return list.Length==1?F(list[0]):$"{F(list.Average())} avg  ({F(list.Min())}–{F(list.Max())})";
        }
        foreach(var group in runs.GroupBy(r=>r.Samples!.Millivolts).OrderBy(g=>g.Key)){
            int count=group.Count();
            text.AppendLine().AppendLine($"{group.Key} mV  ·  {count} run{(count==1?"":"s")}")
                .AppendLine(Spread(group.Select(r=>r.Compute),"0.000")+" TFLOPS")
                .AppendLine(Spread(group.Select(r=>r.Bandwidth),"0.0")+" GB/s");
            var temps=group.Where(r=>r.Samples!.Count>0).Select(r=>r.Samples!.Hotspot).ToArray();
            if(temps.Length>0)text.AppendLine(Invariant($"Highest sampled hotspot {temps.Max():0.#} °C"));
        }
        if(runs.Any(r=>r.Samples!.Profile==null))
            text.AppendLine().AppendLine("Older runs lack full tuning settings. Other limits may differ.");
        else if(runs.Select(r=>r.Samples!.Profile! with{Millivolts=0}).Distinct().Count()>1)
            text.AppendLine().AppendLine("Other tuning settings also varied across these runs.");
        return text.Append("Short runs measure throughput. Sustained stability is untested.").ToString();
    }
}
