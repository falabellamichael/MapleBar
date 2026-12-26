using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MapleBar;

// A portable update replaces current\ while the palette folders and repair kit
// stay outside it. Inspect the executable only when it changes, never at each tick.
internal static class RustySupport
{
    // Keep the exact repair scripts in the verified app payload. Never execute an
    // old copy left by a previous Maple installation or a hand-edited kit.
    internal static string ExtractKit(string parent)
    {
        const string launcher="Repair Maple Dock.cmd";
        var dir=Path.Combine(parent,Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        foreach(string file in new[]{launcher,"Repair-MapleDock.ps1","RustyFiles-Maple-appearance.patch","RustyFiles-LICENSE.txt","README.txt"}){
            using var source=typeof(RustySupport).Assembly.GetManifestResourceStream("MapleBar.Repair."+file)
                ??throw new IOException("Missing repair file "+file+". Reinstall Maple Bar.");
            using var output=new FileStream(Path.Combine(dir,file),FileMode.CreateNew,FileAccess.Write,FileShare.None);
            source.CopyTo(output);
        }
        return Path.Combine(dir,launcher);
    }

    internal static bool HasLiveRefresh(string file)
    {
        ReadOnlySpan<byte> marker="MapleLiveTheme-v2"u8;
        using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        byte[] bytes=new byte[65536];
        int retained=0;
        while(true){
            int count=stream.Read(bytes,retained,bytes.Length-retained);
            if(count==0)return false;
            var chunk=bytes.AsSpan(0,retained+count);
            if(chunk.IndexOf(marker)>=0)return true;
            retained=Math.Min(marker.Length-1,chunk.Length);
            chunk[^retained..].CopyTo(bytes);
        }
    }

    internal static bool UsesRustyFiles(RegistryKey? key,string root)=>
        key?.GetValue("SyncRustyFiles") is 1&&File.Exists(Path.Combine(root,".portable"))&&
        File.Exists(Path.Combine(root,"current","rustyfiles.exe"));

    internal static (long Stamp,string? Issue,bool Enabled,bool Mismatch) Check(long previous,string? issue,BarTheme theme)
    {
        using var key=Registry.CurrentUser.OpenSubKey(TaskbarPalette.RequestPath);
        return Check(previous,issue,theme,key,RustyTheme.Profile,RustyTheme.Addons);
    }

    internal static (long Stamp,string? Issue,bool Enabled,bool Mismatch) Check(long previous,string? issue,
        BarTheme theme,RegistryKey? key,string profile,string addons)
    {
        // Explorer, Windhawk and the portable dock can all run at the same time.
        bool windows=TaskbarSync.WindowsEnabled(key);
        bool mismatch=windows&&TaskbarSync.NeedsWindowsRepair(key,theme);
        var root=Path.GetDirectoryName(profile)!;
        if(!UsesRustyFiles(key,root))return (0,null,windows,mismatch);
        mismatch|=RustyTheme.NeedsRepair(profile,addons,new Paint(theme));
        var exe=new FileInfo(Path.Combine(root,"current","rustyfiles.exe"));
        if(!exe.Exists)return (0,issue,true,mismatch);
        long stamp=exe.LastWriteTimeUtc.Ticks^exe.CreationTimeUtc.Ticks^exe.Length;
        if(previous!=0&&previous==stamp)return (stamp,issue,true,mismatch);
        var version=FileVersionInfo.GetVersionInfo(exe.FullName).ProductVersion;
        return (stamp,HasLiveRefresh(exe.FullName)?null:version??"unknown",true,mismatch);
    }
}

internal sealed partial class Strip
{
    internal string? RustyRepairVersion {get;private set;}
    internal bool ThemeRepairNeeded {get;private set;}
    bool themeRepairAvailable;
    async void MonitorRustyFiles()
    {
        long stamp=0;
        while(!closing){
            try{
                var pending=TaskbarSync.Pending;
                await pending;
                if(closing)return;
                string? prior=RustyRepairVersion;
                var theme=options.Theme;
                var result=await Task.Run(()=>RustySupport.Check(stamp,prior,theme));
                if(closing)return;
                if(pending!=TaskbarSync.Pending)continue;
                stamp=result.Stamp;
                themeRepairAvailable=result.Enabled;
                if(result.Issue!=prior||result.Mismatch!=ThemeRepairNeeded){
                    RustyRepairVersion=result.Issue;
                    ThemeRepairNeeded=result.Mismatch;
                    assistant?.UpdateRustyNotice();
                    if(result.Issue!=prior)Program.Note(result.Issue==null?"RustyFiles repair notice cleared.":
                        "RustyFiles "+result.Issue+" lacks Maple live refresh. Repair available in the Maple menu.");
                }
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception){
                // During an update the whole current directory can be exchanged.
                stamp=0;
            }
            await Task.Delay(TimeSpan.FromSeconds(20));
        }
    }
    internal async void OfferThemeRepair()
    {
        if(check||!themeRepairAvailable)return;
        CloseMenu();
        if(MessageBox.Show("Reapply "+paint.Name+" to enabled Windows, Windhawk and RustyFiles settings and refit the desktop? "+
            "Disabled sync options stay off. Your apps stay open.","Repair theme sync",MessageBoxButton.YesNo,
            MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{
            var theme=options.Theme;
            TaskbarSync.Request(theme,refresh:true);
            var pending=TaskbarSync.Pending;
            await pending;
            if(closing||pending!=TaskbarSync.Pending)return;
            Refit();
            var result=await Task.Run(()=>RustySupport.Check(0,null,theme));
            if(closing||pending!=TaskbarSync.Pending)return;
            ThemeRepairNeeded=result.Mismatch;
            assistant?.UpdateRustyNotice();
            MessageBox.Show(ThemeRepairNeeded?"Some settings still differ. Check Maple’s session.log and the affected profiles.":
                "Enabled color settings match Maple. The desktop layout was refreshed.","Repair theme sync");
        }catch(Exception ex){Program.Note("Theme repair failed: "+ex.Message);}
    }
    internal void OfferRustyRepair()
    {
        if(check||RustyRepairVersion==null)return;
        CloseMenu();
        string prompt="RustyFiles "+RustyRepairVersion+" is missing Maple’s live theme refresh. Saved palettes are still available.\n\n"+
            "Check for a matching repair? For portable 1.3.4 on Windows x64, Maple can check for a matching build from MapleBar on GitHub. Other versions may require a local build. Incompatible versions are left alone.\n\n"+
            "Use this only when RustyFiles runs beside Windows Explorer. Finish file operations first. You’ll be asked before RustyFiles restarts. Automatic updates stay enabled.";
        if(MessageBox.Show(prompt,"Repair RustyFiles themes",MessageBoxButton.YesNo,MessageBoxImage.Question,
            MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{
            Program.Open(RustySupport.ExtractKit(Path.Combine(Program.State,"DockRepair","Tools")));
        }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
            MessageBox.Show("Maple couldn’t prepare the repair.\n"+ex.Message,"RustyFiles theme sync",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
}

internal sealed partial class MapleDesk
{
    readonly Border repairNotice=new();
    internal void UpdateRustyNotice(){
        repairNotice.Child=preview?null:bar.ThemeRepairNeeded?
            MapleControls.Tap(p,"Repair theme sync",bar.OfferThemeRepair,
                hint:"Reapply enabled color settings and refit the desktop",icon:Lucide.Wrench):
            bar.RustyRepairVersion==null?null:
            MapleControls.Tap(p,"Repair RustyFiles theme sync",bar.OfferRustyRepair,
                hint:"RustyFiles "+bar.RustyRepairVersion+" needs live theme refresh",icon:Lucide.Wrench);
    }
}
