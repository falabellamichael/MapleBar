using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MapleBar;

internal static class TaskbarSync
{
    static int revision;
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
        SetMode("SystemUsesLightTheme",0);
        SetMode("AppsUseLightTheme",Paint.IsNight(theme)?0:1);
        return changed;
    }

    static async Task SyncWindowsModes(BarTheme theme)
    {
        try{
            using(var settings=Registry.CurrentUser.CreateSubKey(Personalize)){
                if(!ApplyWindowsModes(settings,theme))return;
            }
            // The timeout is per window. Keep slow apps off the strip's UI thread.
            await Task.Run(()=>SendMessageTimeout(0xffff,SettingChange,0,"ImmersiveColorSet",AbortIfHung,250,out _));
        }catch(Exception ex){Program.Note("Windows color sync failed: "+ex.Message);}
    }

    // Called on the UI thread after loading or saving the active theme.
    // Coalesce rapid clicks and never block the strip waiting for Task Scheduler.
    internal static async void Request(BarTheme theme)
    {
        int ticket=++revision;
        try{
            await Task.Delay(350);
            if(ticket!=revision)return;
            using var options=Registry.CurrentUser.OpenSubKey(TaskbarPalette.RequestPath);
            if(options?.GetValue("SyncWindowsColors") is not 0)_=SyncWindowsModes(theme);
            RustyTheme.Request(theme);
            if(options?.GetValue("SyncWindhawk") is 0)return;
            if(!File.Exists(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"MapleBarTaskbar","MapleTaskbar.exe")))return;
            var name=theme.ToString();
            var desired=TaskbarPalette.Values(name);
            using var mod=Registry.LocalMachine.OpenSubKey(TaskbarPalette.ModPath);
            using var settings=mod?.OpenSubKey("Settings");
            if(settings==null || mod?.GetValue("Disabled") is not 0 || settings.GetValue("theme") as string!="Blob")return;
            using(var request=Registry.CurrentUser.CreateSubKey(TaskbarPalette.RequestPath)){
                if(request.GetValue(TaskbarPalette.Selector) as string!=name)
                    request.SetValue(TaskbarPalette.Selector,name,RegistryValueKind.String);
            }
            if(WindhawkPalette.AllMatches(name))return;
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"schtasks.exe"),
                @"/Run /TN \MapleBar-TaskbarTheme"){UseShellExecute=false,CreateNoWindow=true};
            using var task=Process.Start(start)??throw new InvalidOperationException("Cannot start task.");
            await task.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(8));
            if(task.ExitCode!=0)throw new InvalidOperationException("Task Scheduler returned "+task.ExitCode);
            for(int i=0;i<40 && ticket==revision;i++){
                await Task.Delay(150);
                if(WindhawkPalette.AllMatches(name)){
                    Program.Note("Windhawk colors applied for "+name);
                    return;
                }
            }
            if(ticket==revision){
                if(TaskbarPalette.Matches(settings,desired))
                    Program.Note("Taskbar matched "+name+" but another Windhawk mod did not. Check MapleBar-TaskbarTheme helper version and mod profiles.");
                else
                    Program.Note("Taskbar did not match "+name+". Check MapleBar-TaskbarTheme and the Windhawk Blob settings.");
            }
        }catch(Exception ex){Program.Note("Taskbar sync failed: "+ex.Message);}
    }
}
