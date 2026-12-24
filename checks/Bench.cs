using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Globalization;

namespace MapleBar;

internal static class PerfEntry
{
    [STAThread] static void Main(string[] args)
    {
#if MAPLE_DESK
        if(args is ["--nemotron"]){Environment.ExitCode=NemotronChecks.Run().GetAwaiter().GetResult();return;}
#endif
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("en-CA");
        var sw=Stopwatch.StartNew();
#if VIVALDI
        RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
#endif
        _=new Application();
        var strip=new Strip(new Options{CherryBlossom=args.Contains("--sakura"),Dusk=args.Contains("--dark"),TokyoNight=args.Contains("--tokyo")},true);
        args=args.Where(arg=>arg is not ("--sakura" or "--dark" or "--tokyo")).ToArray();
#if MAPLE_SLASH
        if(args is ["--slash" or "--slash-catalog" or "--slash-live",_]){
            strip.ProbeCommands(args[0],args[1]);return;
        }
#endif
#if VIVALDI
        if(args is ["--profile"]){strip.CheckProfile();return;}
#if MAPLE_DESK
        if(args is ["--nemotron-live"]){strip.ProbeNemotron();return;}
        if(args is ["--nemotron-inbox"]){strip.ProbeNemotron(true);return;}
        if(args is ["--tool-catalog"] or ["--tool-live"] or ["--tool-live",_]){
            strip.ProbeNemotron(mode:args[0],comparison:args.ElementAtOrDefault(1));return;
        }
#if MAPLE_DISCORD
        if(args is ["--discord-check"] or ["--discord-read"]){
            Environment.ExitCode=DiscordProbe.Run(args[0]=="--discord-read").GetAwaiter().GetResult();return;
        }
#endif
        if(args is ["--pc"] or ["--spotify-mixer"] or ["--pc-model"] or ["--test-pc-spotify-one-point"] or ["--benchmark-replay"] or ["--reset-check"] or ["--thinking"]) {strip.ProbeControls(args[0]);return;}
        if(args is ["--yolo"]){strip.ProbeYolo();return;}
        if(args is ["--yolo-live"]){strip.ProbeYolo(true);return;}
        if(args is ["--chat-usage"]){Environment.ExitCode=DeskProbe.Usage().GetAwaiter().GetResult();return;}
        if(args is ["--desktop"]){Environment.ExitCode=DeskProbe.Live().GetAwaiter().GetResult();return;}
        if(args is ["--desk-window"]){strip.ProbeWindow();return;}
        if(args is ["--pin-window"] or ["--pin-window-right"]){strip.ProbePin(args[0]=="--pin-window-right");return;}
        if(args is ["--resize-preview"]){strip.ProbeResizeWindow();return;}
        if(args is ["--connect-browser"]){Environment.ExitCode=DeskProbe.Browser().GetAwaiter().GetResult();return;}
#endif
#endif
        strip.RunBench(sw);
    }
}
internal sealed partial class Strip
{
    internal void RunBench(Stopwatch start)
    {
        const int width=2560;
        const int height=24;
        Content=null;
        Rebuild(width);root.Width=width;root.Height=height;
        root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();Gaps();
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(root);
        Console.WriteLine($"First offscreen frame {start.Elapsed.TotalMilliseconds:F2}ms");
        var sample=sensors.Read();
        for(int i=0;i<60;i++) history.Append(sample with { Cpu=i, Ram=34, Gpu=50, Disk=i/4, Up=i*155, Down=i*9999 });
        void Measure(string label,int n,Action<int> work){
            for(int i=0;i<4;i++)work(i);
            var ms=new double[n];var bytes=new long[n];
            for(int i=0;i<n;i++){
                var before=GC.GetAllocatedBytesForCurrentThread();
                var t=Stopwatch.GetTimestamp();
                work(i);
                ms[i]=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                bytes[i]=GC.GetAllocatedBytesForCurrentThread()-before;
            }
            Array.Sort(ms);
            Console.WriteLine($"{label,-16} p50={ms[n/2]:F3}ms  p95={ms[(int)(.95*n)]:F3}ms  alloc={bytes.Average():F0} B");
        }
        Measure("sample",20,i=>{sample=sensors.Read();});
        Measure("tick+layout",120,i=>{
            history.Append(sample with {Cpu=i%100,Up=361000+i*2500,Down=10753+i*3121});
            SetClock();UpdateNumbers();root.UpdateLayout();
        });
        Measure("render",36,i=>{UpdateNumbers();root.UpdateLayout();bitmap.Render(root);});
        foreach(string panel in new[]{"Maple","CPU","Calendar","Apps"}){
            Measure(panel+" layout",28,i=>{
                var box=PanelFor(panel);
                box.Measure(new Size(338,900));box.Arrange(new Rect(box.DesiredSize));box.UpdateLayout();
            });
        }
        sensors.Dispose();
    }
}
