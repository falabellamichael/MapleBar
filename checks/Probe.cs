using MapleBar;
var display=ShellEdge.Primary();
Console.WriteLine($"Screen {display.Screen} Work {display.Work} DPI {ShellEdge.GetDpiForSystem()}");
if(args.Contains("--screen"))return;
using var sensor=new Metrics();
Console.WriteLine($"{sensor.CpuName} | {sensor.GpuName} {sensor.Capacity}");
for(int i=0;i<4;i++){
    var s=sensor.Read();
    Console.WriteLine($"CPU {s.Cpu:F1} RAM {s.Ram:F1} GPU {s.Gpu:F1} VRAM {s.VideoUsed:F0} Disk {s.Disk:F1} R/W {s.Read:F0}/{s.Write:F0} NIC {sensor.Adapter} down/up {s.Down:F0}/{s.Up:F0}");
    if(i<3)Thread.Sleep(1000);
}

// The console probe links only geometry and counters. It never syncs desktop colors.
namespace MapleBar
{
    internal static class RustyTheme
    {
        internal static void OnTaskbarCreated() { }
    }
}
