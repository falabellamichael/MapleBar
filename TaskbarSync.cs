using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MapleBar;

internal static class TaskbarSync
{
    static int revision;
    static string? submittedPalette;
    const string Personalize=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const uint SettingChange=0x001A, AbortIfHung=0x0002;

    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint window,uint message,nuint param,string section,
        uint flags,uint timeout,out nuint result);

    internal static bool ApplyWindowsModes(RegistryKey settings,BarTheme theme)
    {
        bool changed=false;
        void SetMode(string name,int value){
            if(settings.GetValue(name) is int current && current==value)return;
            settings.SetValue(name,value,RegistryValueKind.DWord);
            changed=true;
        }
        int mode=Paint.IsNight(theme)?0:1;
        SetMode("SystemUsesLightTheme",mode);
        SetMode("AppsUseLightTheme",mode);
        return changed;
    }

    internal static bool WindowsMismatch(RegistryKey? settings,BarTheme theme)=>
        settings?.GetValue("SystemUsesLightTheme") is not int mode || mode!=(Paint.IsNight(theme)?0:1) ||
        settings.GetValue("AppsUseLightTheme") is not int apps || apps!=mode;

    static bool WindhawkEnabled(RegistryKey? options)
    {
        if(options?.GetValue("SyncWindhawk") is 0||!File.Exists(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"MapleBarTaskbar","MapleTaskbar.exe")))return false;
        using var mod=Registry.LocalMachine.OpenSubKey(TaskbarPalette.ModPath);
        using var settings=mod?.OpenSubKey("Settings");
        return mod?.GetValue("Disabled") is 0&&settings?.GetValue("theme") as string=="Blob";
    }

    internal static bool WindowsEnabled(RegistryKey? options)=>
        options?.GetValue("SyncWindowsColors") is not 0||WindhawkEnabled(options);

    internal static bool NeedsWindowsRepair(RegistryKey? options,BarTheme theme)
    {
        if(options?.GetValue("SyncWindowsColors") is not 0){
            using var settings=Registry.CurrentUser.OpenSubKey(Personalize);
            if(WindowsMismatch(settings,theme))return true;
        }
        return WindhawkEnabled(options)&&(options?.GetValue(TaskbarPalette.Selector) as string!=theme.ToString()||
            !WindhawkPalette.AllMatches(theme.ToString()));
    }

    static async Task SyncWindowsModes(BarTheme theme,bool refresh)
    {
        try{
            using(var settings=Registry.CurrentUser.CreateSubKey(Personalize)){
                if(!ApplyWindowsModes(settings,theme)&&!refresh)return;
            }
            // The timeout is per window. Keep slow apps off the strip's UI thread.
            await Task.Run(()=>SendMessageTimeout(0xffff,SettingChange,0,"ImmersiveColorSet",AbortIfHung,250,out _));
        }catch(Exception ex){Program.Note("Windows color sync failed: "+ex.Message);}
    }

    // Called on the UI thread after loading or saving the active theme.
    // Coalesce rapid clicks and never block the strip waiting for Task Scheduler.
    internal static Task Pending {get;private set;}=Task.CompletedTask;
    internal static void Request(BarTheme theme,bool refresh=false)=>Pending=Apply(theme,refresh);
    static async Task Apply(BarTheme theme,bool refresh)
    {
        int ticket=Interlocked.Increment(ref revision);
        bool Current()=>ticket==Volatile.Read(ref revision);
        try{
            await Task.Delay(350);
            if(!Current())return;
            using var options=Registry.CurrentUser.OpenSubKey(TaskbarPalette.RequestPath);
            // A slow Windows broadcast must not postpone the dock or shell palette.
            var modes=options?.GetValue("SyncWindowsColors") is 0?Task.CompletedTask:SyncWindowsModes(theme,refresh);
            await Task.WhenAll(modes,RustyTheme.Request(theme,Current),SyncWindhawk(options,theme,Current));
        }catch(Exception ex){Program.Note("Theme sync failed: "+ex.Message);}
    }

    static async Task SyncWindhawk(RegistryKey? options,BarTheme theme,Func<bool> current)
    {
        try{
            if(!WindhawkEnabled(options))return;
            var name=theme.ToString();
            using(var request=Registry.CurrentUser.CreateSubKey(TaskbarPalette.RequestPath)){
                if(request.GetValue(TaskbarPalette.Selector) as string!=name)
                    request.SetValue(TaskbarPalette.Selector,name,RegistryValueKind.String);
            }
            // A → B → A may still show A while a helper that read B is finishing.
            // Queue A behind it. Only the newest request may acknowledge completion.
            if(!NeedsHelper(submittedPalette,name,WindhawkPalette.AllMatches(name)))return;
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"schtasks.exe"),
                @"/Run /TN \MapleBar-TaskbarTheme"){UseShellExecute=false,CreateNoWindow=true};
            using var task=Process.Start(start)??throw new InvalidOperationException("Cannot start task.");
            submittedPalette=name;
            await task.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(8));
            if(task.ExitCode!=0)throw new InvalidOperationException("Task Scheduler returned "+task.ExitCode);
            for(int i=0;i<40;i++){
                await Task.Delay(150);
                if(!current())return;
                if(WindhawkPalette.AllMatches(name)){
                    submittedPalette=null;
                    Program.Note("Windhawk colors applied for "+name);
                    return;
                }
            }
            if(WindhawkPalette.FirstMismatch(Registry.LocalMachine,name) is string mod)
                Program.Note(mod+" did not match "+name+". Check MapleBar-TaskbarTheme and the mod profile.");
        }catch(Exception ex){Program.Note("Taskbar sync failed: "+ex.Message);}
    }

    internal static bool NeedsHelper(string? submitted,string name,bool matches)=>
        !matches||(submitted!=null&&submitted!=name);
}
