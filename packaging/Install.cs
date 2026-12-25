// Maple Bar per-user setup. Built with the .NET Framework compiler.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class MapleInstall
{
    readonly string source, folder, menu, startup;
    readonly Dictionary<string,string> files=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    internal string App {get {return Path.Combine(folder,"MapleBar.exe");}}
    internal bool Present {get {return File.Exists(App);}}
    internal static string Special(Environment.SpecialFolder name){return Environment.GetFolderPath(name);}
    internal static MapleInstall Current(){
        return new MapleInstall(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files"),
            Path.Combine(Special(Environment.SpecialFolder.LocalApplicationData),"Programs"),
            Special(Environment.SpecialFolder.Programs),Special(Environment.SpecialFolder.Startup));
    }
    internal MapleInstall(string payload,string programs,string startMenu,string login){
        foreach(string path in new[]{payload,programs,startMenu,login})
            if(!Path.IsPathRooted(path))throw new IOException("Windows could not locate your personal folders.");
        source=payload;
        folder=Path.Combine(programs,"MapleBar");
        menu=Path.Combine(startMenu,"Maple Bar.lnk");
        startup=Path.Combine(login,"Maple Bar.lnk");
        using(var reader=new StreamReader(typeof(MapleInstall).Assembly.GetManifestResourceStream("payload.sha256"))){
            string line;
            while((line=reader.ReadLine())!=null){
                string name=line.Substring(66);
                if(Path.GetFileName(name)!=name||name.Contains(":")||name.Contains(".."))throw new IOException("Invalid file name.");
                files.Add(name,line.Substring(0,64));
            }
        }
        if(!files.ContainsKey("MapleBar.exe"))throw new IOException("Missing app manifest.");
    }
    internal static void CheckRuntime(){
#if COMPACT
        string dotnet=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64","InstallLocation",null) as string;
        if(String.IsNullOrEmpty(dotnet))dotnet=Path.Combine(Special(Environment.SpecialFolder.ProgramFiles),"dotnet");
        string desktop=Path.Combine(dotnet,"shared","Microsoft.WindowsDesktop.App");
        if(Directory.Exists(desktop))
            foreach(string dir in Directory.GetDirectories(desktop,"10.0.*")){
                Version version;
                if(Version.TryParse(Path.GetFileName(dir),out version)&&File.Exists(Path.Combine(dir,"PresentationFramework.dll")))return;
            }
        throw new InvalidOperationException("The Compact edition needs Microsoft .NET Desktop Runtime 10 (x64). Use the Offline ZIP for a setup that already includes it.");
#endif
    }
    static void CheckPath(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Setup will leave linked files or folders alone. Check "+path);
    }
    internal void Verify(string dir){
        if(!Directory.Exists(dir))throw new IOException("Extract the whole ZIP first. The Files folder needs to be next to Install Maple Bar.exe.");
        CheckPath(dir);
        foreach(var item in files){
            string path=Path.Combine(dir,item.Key);
            if(!File.Exists(path))throw new IOException("Missing "+item.Key+". Extract the original ZIP again.");
            CheckPath(path);
            using(var file=File.OpenRead(path))
            using(var hash=SHA256.Create()){
                if(BitConverter.ToString(hash.ComputeHash(file)).Replace("-","")!=item.Value)
                    throw new IOException(item.Key+" is different from this build. No existing installation will be overwritten.");
            }
        }
    }
    internal void VerifySource(){Verify(source);}
    bool Shortcut(string file,bool create){
        if(!File.Exists(file)&&!create)return false;
        if(File.Exists(file))CheckPath(file);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=null;
        try{
            link=shell.CreateShortcut(file);
            if(File.Exists(file))
                return String.Equals((string)link.TargetPath,App,StringComparison.OrdinalIgnoreCase)&&String.IsNullOrEmpty((string)link.Arguments);
            if(!create)return false;
            link.TargetPath=App;
            link.WorkingDirectory=folder;
            link.IconLocation=App+",0";
            link.Description="Open Maple Bar";
            link.Save();
            return true;
        }finally{
            if(link!=null)Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
        }
    }
    internal void CheckInstalled(){
        Verify(folder);
        if(!Shortcut(menu,false))throw new IOException("The Start menu shortcut is missing or belongs to another installation.");
    }
    internal bool Running(){
        foreach(var proc in Process.GetProcessesByName("MapleBar"))
            using(proc){
                try{
                    if(proc.SessionId==Process.GetCurrentProcess().SessionId &&
                       String.Equals(proc.MainModule.FileName,App,StringComparison.OrdinalIgnoreCase))return true;
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
        return false;
    }
    void CheckLinks(bool login){
        if(File.Exists(menu)&&!Shortcut(menu,false)||login&&File.Exists(startup)&&!Shortcut(startup,false))
            throw new IOException("An existing Maple Bar shortcut points somewhere else. It has been left alone.");
    }
    void RemoveKnownFiles(string dir){
        CheckPath(dir);
        foreach(string name in files.Keys){
            string path=Path.Combine(dir,name);
            if(File.Exists(path)){CheckPath(path);File.Delete(path);}
        }
        if(Directory.GetFileSystemEntries(dir).Length==0)Directory.Delete(dir,false);
    }
    internal void Install(bool login){
        CheckRuntime();
        VerifySource();
        CheckLinks(login);
        if(Directory.Exists(folder)){
            // Allow an identical installation to be opened again. Never replace other builds.
            Verify(folder);
        }else{
            string parent=Directory.CreateDirectory(Path.GetDirectoryName(folder)).FullName;
            CheckPath(parent);
            string stage=Path.Combine(parent,"MapleBar-setup-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try{
                foreach(string name in files.Keys)File.Copy(Path.Combine(source,name),Path.Combine(stage,name),false);
                Verify(stage);
                Directory.Move(stage,folder);
            }finally{if(Directory.Exists(stage))RemoveKnownFiles(stage);}
        }
        Directory.CreateDirectory(Path.GetDirectoryName(menu));
        if(!Shortcut(menu,true))throw new IOException("Could not create the Start menu shortcut.");
        if(login){
            Directory.CreateDirectory(Path.GetDirectoryName(startup));
            if(!Shortcut(startup,true))throw new IOException("Could not create the sign-in shortcut.");
        }
        CheckInstalled();
    }
    internal void Launch(){
        if(Running())return;
        using(var p=Process.Start(new ProcessStartInfo(App){WorkingDirectory=folder,UseShellExecute=true})){
            if(p==null||p.WaitForExit(3200))throw new IOException("Maple Bar could not stay open. Quit any other copy and reopen Maple Bar from Start.");
        }
    }
    internal void Remove(){
        if(Running())throw new IOException("Save anything you need, then choose Quit Maple Bar from the top-left menu first.");
        Verify(folder);
        foreach(string path in new[]{menu,startup})if(Shortcut(path,false))File.Delete(path);
        RemoveKnownFiles(folder);
    }
    internal bool HasTaskbarHelper {get {return files.ContainsKey("MapleTaskbar.exe");}}
    internal static bool WindhawkInstalled(){
        using(var mods=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Windhawk\Engine\Mods"))
            return mods!=null;
    }
    internal static bool TaskbarSyncInstalled(){
        return File.Exists(Path.Combine(Special(Environment.SpecialFolder.ProgramFiles),"MapleBarTaskbar","MapleTaskbar.exe"));
    }
    internal void EnableUserSyncPreferences(){
        using(var key=Registry.CurrentUser.CreateSubKey(@"Software\MapleBar")){
            key.SetValue("SyncWindowsColors",1,RegistryValueKind.DWord);
            key.SetValue("SyncWindhawk",1,RegistryValueKind.DWord);
        }
    }
    internal void InstallTaskbarSyncElevated(){
        if(!HasTaskbarHelper)return;
        EnableUserSyncPreferences();
        string sid=WindowsIdentity.GetCurrent().User.Value;
        var psi=new ProcessStartInfo(Application.ExecutablePath,"--install-taskbar-sync "+sid){
            UseShellExecute=true,Verb="runas",WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory
        };
        try{
            using(var proc=Process.Start(psi)){
                if(proc==null)throw new IOException("Could not start elevated taskbar sync installer.");
                proc.WaitForExit();
                if(proc.ExitCode!=0)throw new IOException("Taskbar sync setup returned code "+proc.ExitCode+".");
            }
        }catch(System.ComponentModel.Win32Exception ex){
            if(ex.NativeErrorCode==1223)
                throw new InvalidOperationException("Administrator approval was canceled. Maple Bar is installed, without Windows taskbar sync.");
            throw;
        }
    }
    internal void ApplyTaskbarSyncAdmin(string userSid){
        VerifySource();
        if(!HasTaskbarHelper)throw new IOException("This package does not contain MapleTaskbar.exe.");
        var me=WindowsIdentity.GetCurrent();
        if(!new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidOperationException("Administrator approval is required to install taskbar sync.");
        string helperSrc=Path.Combine(source,"MapleTaskbar.exe");
        string dir=Path.Combine(Special(Environment.SpecialFolder.ProgramFiles),"MapleBarTaskbar");
        string dest=Path.Combine(dir,"MapleTaskbar.exe");
        var security=new DirectorySecurity();
        security.SetSecurityDescriptorSddlForm("O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;0x1200a9;;;BU)");
        if(!Directory.Exists(dir)){
            Directory.CreateDirectory(dir,security);
        }else{
            CheckPath(dir);
            Directory.SetAccessControl(dir,security);
        }
        string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
        try{
            File.Copy(helperSrc,tmp,false);
            if(File.Exists(dest)){
                CheckPath(dest);
                File.Replace(tmp,dest,null);
            }else{
                File.Move(tmp,dest);
            }
        }finally{
            if(File.Exists(tmp))File.Delete(tmp);
        }
        RegisterTaskbarTask(dest,dir,userSid);
        ImportWindhawkProfiles();
    }
    static void RegisterTaskbarTask(string dest,string dir,string userSid){
        dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        try{
            scheduler.Connect();
            dynamic root=scheduler.GetFolder(@"\");
            dynamic def=scheduler.NewTask(0);
            def.RegistrationInfo.Description="Apply the selected Maple Bar palette to the Windhawk Blob taskbar. No automatic triggers.";
            def.Principal.UserId=userSid;
            def.Principal.LogonType=3;
            def.Principal.RunLevel=1;
            def.Settings.AllowDemandStart=true;
            def.Settings.DisallowStartIfOnBatteries=false;
            def.Settings.StopIfGoingOnBatteries=false;
            def.Settings.ExecutionTimeLimit="PT30S";
            def.Settings.MultipleInstances=1;
            dynamic act=def.Actions.Create(0);
            act.Path=dest;
            act.WorkingDirectory=dir;
            string sddl="O:BAG:BAD:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;GRGX;;;"+userSid+")";
            // TASK_CREATE_OR_UPDATE (6) | TASK_DONT_ADD_PRINCIPAL_ACE (0x10) = 0x16
            root.RegisterTaskDefinition("MapleBar-TaskbarTheme",def,0x16,userSid,null,3,sddl);
        }finally{
            Marshal.FinalReleaseComObject(scheduler);
        }
    }
    static void ImportWindhawkProfiles(){
        string windhawkDir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guide","themes","Windhawk");
        if(!Directory.Exists(windhawkDir))return;
        string[] mods={
            "windows-11-taskbar-styler",
            "windows-11-start-menu-styler",
            "windows-11-notification-center-styler",
            "windows-11-file-explorer-styler"
        };
        var serializer=new JavaScriptSerializer();
        foreach(string modName in mods){
            string jsonPath=Path.Combine(windhawkDir,modName+".json");
            if(!File.Exists(jsonPath))continue;
            using(var mod=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Windhawk\Engine\Mods\"+modName,true)){
                if(mod==null)continue;
                var map=serializer.Deserialize<Dictionary<string,object>>(File.ReadAllText(jsonPath,Encoding.UTF8));
                if(map==null)continue;
                using(var settings=mod.CreateSubKey("Settings")){
                    foreach(var kv in map){
                        if(kv.Value is int)settings.SetValue(kv.Key,(int)kv.Value,RegistryValueKind.DWord);
                        else if(kv.Value is bool)settings.SetValue(kv.Key,(bool)kv.Value?1:0,RegistryValueKind.DWord);
                        else if(kv.Value!=null)settings.SetValue(kv.Key,kv.Value.ToString(),RegistryValueKind.String);
                    }
                }
                int stamp=(int)((long)(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds&0x7fffffff);
                object prev=mod.GetValue("SettingsChangeTime");
                if(prev is int && (int)prev==stamp)stamp^=1;
                mod.SetValue("SettingsChangeTime",stamp,RegistryValueKind.DWord);
            }
        }
    }
}
