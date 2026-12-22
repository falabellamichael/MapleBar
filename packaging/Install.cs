// Maple Bar per-user setup. Built with the .NET Framework compiler.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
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
}
