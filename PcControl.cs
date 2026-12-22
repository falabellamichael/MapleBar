using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;

namespace MapleBar;

internal static class PcControl
{
    internal static readonly ToolSpec[] Tools=[
        new("pc_powershell","command, directory","Run Windows PowerShell locally as the signed-in user. command is a PowerShell script, directory is optional. For PC tasks outside the dedicated tools.",true),
        new("pc_gpu","action, mhz, value","PC benchmark and Radeon tuning. For a user request to run a PC or GPU benchmark, use action benchmark. This measures GPU Vulkan FP32 and VRAM only. Never run it for a CPU test, a full system test or a request for previous scores. status shows readings and limits. last_benchmark reads the last score and metrics. compare_benchmarks reads recent averages and ranges by voltage. Neither runs a test. Use reset alone ONLY to restore all Radeon tuning to factory defaults. check_reset previews it. Use check_ or set_ plus min/max/vram (mhz), voltage (mV), power (%), timing (default/fast), zero (on/off), fan (C:% pairs separated by commas), preset (quiet/balanced) or auto (undervolt/gpu/vram). Pass the exact requested value. Check never applies.",true),
        new("pc_ram","action","System RAM. status reads modules and configured transfer rates. open launches Ryzen Master for manual DDR timing, voltage and fabric settings. No automatic BIOS edits.",true),
        new("pc_window","action, app, pid","Control a window. action list, focus, minimize, maximize, restore or close. Use app process name or numeric pid.",true),
        new("pc_audio","action, level, app","Windows default output or a single app by process name. action status, volume (integer level 0-100), mute or unmute. Supply app Spotify to control its Windows mixer.",true)
    ];
    public static string GpuPath=>Path.Combine(AppContext.BaseDirectory,"MapleGpu.exe");
    internal static ProcessStartInfo Setup(string path,params string[] args){
        var start=new ProcessStartInfo(path){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
            RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8,
            StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        foreach(var arg in args)start.ArgumentList.Add(arg);
        return start;
    }
    internal static void Stop(Process process){
        try{if(!process.HasExited)process.Kill(true);}
        catch(Exception e)when(e is InvalidOperationException or System.ComponentModel.Win32Exception){}
    }
    static async Task<string> Drain(StreamReader stream,CancellationToken token){
        const int limit=9000;
        var text=new StringBuilder();
        var buffer=new char[4096];
        bool clipped=false;
        while(await stream.ReadAsync(buffer.AsMemory(),token) is int read&&read!=0){
            int take=Math.Min(limit-text.Length,read);
            text.Append(buffer,0,take);
            if(take!=read)clipped=true;
        }
        return (clipped?"[first 9,000 characters]\n":"")+text.ToString().TrimEnd();
    }
    internal static async Task<string> Run(ProcessStartInfo start,string? input,CancellationToken token){
        token.ThrowIfCancellationRequested();
        using var child=Process.Start(start)??throw new PanelError("Could not start this PC tool.");
        using var cancel=token.Register(()=>Stop(child));
        try{
            var output=Drain(child.StandardOutput,token);
            var error=Drain(child.StandardError,token);
            if(input!=null)await child.StandardInput.WriteAsync(input.AsMemory(),token);
            child.StandardInput.Close();
            await child.WaitForExitAsync(token);
            string stdout=await output,stderr=await error;
            token.ThrowIfCancellationRequested();
            string combined=(stderr.Length>0?stderr+"\n":"")+stdout;
            if(child.ExitCode!=0)throw new PanelError($"PC tool exited with {child.ExitCode}. "+combined[..Math.Min(combined.Length,1600)]);
            return combined.Length>0?combined:"Command completed with exit code 0 and no output.";
        }finally{Stop(child);}
    }
    internal static Task<string> PowerShell(Proposal call,CancellationToken token){
        string command=call.Field("command");
        if(string.IsNullOrWhiteSpace(command)||command.Length>24000||command.Contains('\0'))
            throw new PanelError("Provide a PowerShell command of up to 24,000 characters.");
        // The user's script travels only on stdin, never via an interpolated
        // shell command, a temporary script file or an HTTP listener.
        const string wrapper="""
            [Console]::InputEncoding=[Text.UTF8Encoding]::new($false)
            [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
            $ErrorActionPreference='Stop'
            $ProgressPreference='SilentlyContinue'
            try {
                $script=[scriptblock]::Create([Console]::In.ReadToEnd())
                & $script | Out-String -Width 240 -Stream
                if($LASTEXITCODE){ exit $LASTEXITCODE }
            } catch {
                [Console]::Error.WriteLine($_.Exception.Message)
                exit 1
            }
            """;
        var ps=Setup(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile","-NonInteractive","-Command",wrapper);
        if(call.Field("directory") is {Length:>0} dir){
            string path=Path.GetFullPath(Environment.ExpandEnvironmentVariables(dir),ps.WorkingDirectory);
            if(!Directory.Exists(path))throw new PanelError("Working directory does not exist.");
            ps.WorkingDirectory=path;
        }
        return Run(ps,command,token);
    }
    internal static Task<string> Gpu(Proposal call,CancellationToken token){
        call=Tuning.NormalizeReset(call);
        string operation=call.Field("action");
        if(operation=="last_benchmark")return Task.FromResult(GpuBenchmark.Latest()?.Report??"No complete Maple GPU benchmark saved yet.");
        if(operation=="compare_benchmarks")return Task.FromResult(GpuBenchmark.Compare(GpuBenchmark.Recent()));
        if(operation=="benchmark")return GpuBenchmark.Run(token);
        if(!File.Exists(GpuPath))throw new PanelError("The Maple AMD helper is missing. Rebuild it using native/Build-Gpu.ps1.");
        if(operation is "" or "status")return Run(Setup(GpuPath,"status"),null,token);
        string value=Tuning.Value(call);
        if(!Tuning.IsSetting(operation)||value.Length is 0 or >160||value.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c is not (':' or ',' or '-')))
            throw new PanelError("Specify a Radeon setting and its value. Open PC tools → Hardware tuning to see the available ranges.");
        if(operation=="set_reset")return ResetGpu(token);
        return Run(Setup(GpuPath,operation,value),null,token);
    }
    static async Task<string> ResetGpu(CancellationToken token){
        // The helper prints the pre-write values. Read the result afresh so
        // the chat always displays the final settings after a reset.
        await Run(Setup(GpuPath,"set_reset","factory"),null,token);
        var after=await Run(Setup(GpuPath,"status"),null,token);
        if(!after.Split('\n',StringSplitOptions.TrimEntries).Contains("Factory tuning yes"))
            throw new PanelError("AMD did not confirm factory tuning. Read GPU status before retrying.");
        return "Radeon factory tuning verified.\n"+after;
    }
    internal static readonly string RyzenMaster=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        @"AMD\RyzenMaster\bin\AMD Ryzen Master.exe");
    internal static Task<string> Ram(Proposal call,CancellationToken token){
        token.ThrowIfCancellationRequested();
        if(call.Field("action")=="open"){
            if(!File.Exists(RyzenMaster))throw new PanelError("AMD Ryzen Master was not found.");
            using var process=Process.Start(new ProcessStartInfo(RyzenMaster){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(RyzenMaster)!});
            return Task.FromResult("Requested Ryzen Master. Select Tuning → Workspace → RAM to review and apply settings there. Maple made no RAM changes.");
        }
        if(call.Field("action") is not ("" or "status"))throw new PanelError("Use status or open. Apply system memory changes in Ryzen Master.");
        const string inspect="""
            $ram=@(Get-CimInstance -ClassName Win32_PhysicalMemory)
            if(!$ram.Count){throw 'Memory configuration is unavailable.'}
            $total=($ram | Measure-Object -Property Capacity -Sum).Sum / 1GB
            (Get-CimInstance Win32_Processor | Select-Object -First 1).Name.Trim()
            (Get-CimInstance Win32_BaseBoard | Select-Object -First 1).Product
            "$total GB across $($ram.Count) modules"
            foreach($m in $ram) {
                $type=switch($m.SMBIOSMemoryType){26{'DDR4'} 34{'DDR5'} default{'RAM'}}
                $rate=if($m.ConfiguredClockSpeed){"$($m.ConfiguredClockSpeed) MT/s"}else{'rate unavailable'}
                "$($m.DeviceLocator)  $($m.Capacity/1GB) GB $type  $rate"
                "$($m.PartNumber)".Trim()
            }
            """;
        return PowerShell(new("pc_powershell",new(){["command"]=inspect}),token);
    }
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint hwnd,int op);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool PostMessageW(nint hwnd,uint msg,nint w,nint l);
    internal static async Task<string> WindowAction(Proposal call,CancellationToken token){
        string app=call.Field("app");
        if(app.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))app=app[..^4];
        bool hasId=int.TryParse(call.Field("pid"),out int id);
        if(call.Field("pid")!=""&&!hasId)throw new PanelError("Invalid process ID.");
        var windows=new List<(string Name,int Id,nint Handle)>();
        foreach(var proc in Process.GetProcesses())using(proc){
            try{
                if((hasId&&proc.Id!=id)||(app!=""&&!proc.ProcessName.Equals(app,StringComparison.OrdinalIgnoreCase)))continue;
                if(proc.MainWindowHandle!=0)windows.Add((proc.ProcessName,proc.Id,proc.MainWindowHandle));
            }catch(Exception e)when(e is InvalidOperationException or System.ComponentModel.Win32Exception){}
        }
        string action=call.Field("action");
        if(action is "list" or "")return windows.Count==0?"No matching windows.":
            string.Join("\n",windows.OrderBy(w=>w.Name).Select(w=>$"{w.Name}  PID {w.Id}  {(IsIconic(w.Handle)?"minimized":IsZoomed(w.Handle)?"maximized":"normal")}"));
        if((app.Length==0&&!hasId)||windows.Count!=1)throw new PanelError("Specify one exact app or PID from pc_window list.");
        var window=windows.Single();var hwnd=window.Handle;
        token.ThrowIfCancellationRequested();
        switch(action){
            case "minimize": ShowWindowAsync(hwnd,6);break;
            case "maximize": ShowWindowAsync(hwnd,3);break;
            case "restore": ShowWindowAsync(hwnd,9);break;
            case "focus":
                if(IsIconic(hwnd)){ShowWindowAsync(hwnd,9);await Task.Delay(120,token);}
                SetForegroundWindow(hwnd);break;
            case "close":
                if(!PostMessageW(hwnd,0x0010,0,0))throw new PanelError("Windows did not accept the close request.");
                break;
            default:throw new PanelError("Unknown window action.");
        }
        for(int i=0;i<12;i++){
            await Task.Delay(80,token);
            bool open=IsWindow(hwnd);
            bool confirmed=action=="close"?!open:open&&(action switch{
                "minimize"=>IsIconic(hwnd),"maximize"=>IsZoomed(hwnd),"focus"=>GetForegroundWindow()==hwnd,
                _=>!IsIconic(hwnd)&&!IsZoomed(hwnd)});
            if(confirmed)return $"Verified {action} for {window.Name}, PID {window.Id}.";
        }
        throw new PanelError("Windows did not confirm the requested state. A save dialog or focus restriction may be active.");
    }
}
