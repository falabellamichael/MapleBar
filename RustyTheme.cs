using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;
using Microsoft.Win32;

namespace MapleBar;

// The portable RustyFiles profile lives beside the replaceable current directory.
internal static class RustyTheme
{
    internal static readonly string Profile=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"Programs","RustyFiles","data");
    internal static readonly string Addons=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.ApplicationData),"rustyfiles");
    static readonly UTF8Encoding Utf8=new(false,true);
    internal static async Task Request(BarTheme theme,Func<bool> current)
    {
        try{
            using var options=Registry.CurrentUser.OpenSubKey(TaskbarPalette.RequestPath);
            if(!RustySupport.UsesRustyFiles(options,Path.GetDirectoryName(Profile)!))return;
            var paint=new Paint(theme);
            await Task.Run(()=>{
                for(int attempt=0;current();attempt++){
                    try{
                        if(Apply(Profile,paint,current,Addons))
                            Program.Note("RustyFiles appearance applied "+theme);
                        return;
                    }catch(IOException)when(attempt<3){Thread.Sleep(150*(attempt+1));}
                }
            });
        }catch(Exception ex){Program.Note("RustyFiles color sync failed: "+ex.Message);}
    }

    // RustyFiles stores alpha last. Keep both palette tables consistent even
    // when a window starts before Windows has announced the new app mode.
    static string Hex(Brush brush)
    {
        var c=((SolidColorBrush)brush).Color;
        return $"#{c.R:X2}{c.G:X2}{c.B:X2}"+(c.A==255?"":$"{c.A:X2}");
    }

    internal static string Colors(Paint p)
    {
        string accent=Hex(p.Accent);
        var palette=new Dictionary<string,string>{
            ["window_bg"]=Hex(p.Well),["titlebar_bg"]=Hex(p.Tint),["sidebar_bg"]=Hex(p.Well),
            ["content_bg"]=Hex(p.Panel),["card_bg"]=Hex(p.Well),["bar_bg"]=Hex(p.Well),
            ["tile_bg"]=Hex(p.Panel),["tile_hover"]=Hex(p.Tint),["border"]=Hex(p.Stroke),
            ["divider"]=Hex(p.Stroke)+"99",["text"]=Hex(p.Text),["text_secondary"]=Hex(p.Soft),
            ["text_tertiary"]=Hex(p.Soft),["accent"]=accent,["accent_text"]=p.Night?Hex(p.Panel):"#FFFFFF",
            ["hover"]=Hex(p.Hover),["pressed"]=accent+(p.Night?"32":"22"),["selection"]=Hex(p.Tint),
            ["selection_border"]=accent,["tab_active"]=Hex(p.Panel),["danger"]=Hex(p.Plot[1])
        };
        string entries=string.Join("\n",palette.Select(kv=>$"{kv.Key} = \"{kv.Value}\""));
        return $"# Maple Bar  |  {p.Name}\n\n[light]\n{entries}\n\n[dark]\n{entries}\n";
    }

    // Edit only the known root scalars in RustyFiles' generated settings.
    // Leave comments, spacing, nested tables and new settings byte-for-byte intact.
    internal static string UpdateSettings(string text,Paint p)
    {
        var values=new Dictionary<string,string>{
            ["theme"]=p.Night?"\"dark\"":"\"light\"",["theme_folder"]=$"\"{p.Name}\"",
            ["accent_color"]=$"\"{Hex(p.Accent)}\"",["dock_text_color"]="\"\"",
            ["dock_bar_app_theme"]="true",["dock_backdrop_always"]="true",
            ["dock_maximized_backdrop"]="\"solid\"",["dock_backdrop_hide_maximized"]="false"
        };
        // Automatic popup material uses the process's previous light/dark mode.
        // Solid popups paint the card colour from the selected theme instead.
        var lines=text.Split('\n');
        if(lines[0].StartsWith('\ufeff'))lines[0]=lines[0][1..];
        var seen=new HashSet<string>();
        int history=0;
        string quote="";
        for(int i=0;i<lines.Length;i++){
            string line=lines[i];
            string row=line.Trim();
            // Skip RustyFiles' undo tuples, including saved multiline settings.
            if(history>0){
                if(quote.Length>0){if(row==quote)quote="";}
                else if(row is "\"\"\"" or "'''")quote=row+",";
                else if(row=="[")history++;
                else if(row is "]" or "],")history--;
                else if(row.Contains("\"\"\"")||row.Contains("'''"))throw new InvalidDataException("Unknown history layout.");
                continue;
            }
            if(row.StartsWith('['))break;
            if(line.Contains("\"\"\"")||line.Contains("'''"))throw new InvalidDataException("Unexpected multiline TOML.");
            int eq=line.IndexOf('=');
            if(eq<1)continue;
            string key=line[..eq].Trim();
            if(key=="settings_recent"&&line[(eq+1)..].Trim()=="["){history=1;continue;}
            if(key=="menu_material")values[key]="\"solid\"";
            if(!values.TryGetValue(key,out var value))continue;
            var m=Regex.Match(line[(eq+1)..],"""^\s*("([^"\\]|\\.)*"|true|false)\s*(?:#.*)?$""");
            if(!m.Success || !seen.Add(key) || m.Groups[1].Value.StartsWith('"')!=value.StartsWith('"'))
                throw new InvalidDataException("Unexpected RustyFiles setting "+key);
            int start=eq+1+m.Groups[1].Index;
            lines[i]=line[..start]+value+line[(start+m.Groups[1].Length)..];
        }
        if(history!=0||seen.Count!=values.Count)throw new InvalidDataException("Unrecognized RustyFiles settings layout.");
        return (text.StartsWith('\ufeff')?"\ufeff":"")+string.Join('\n',lines);
    }

    // Use the same per-session save lock as RustyFiles settings_merge.rs.
    static string LockName(string path)
    {
        uint hash=2166136261;
        foreach(byte b in Utf8.GetBytes(path.ToLowerInvariant()))hash=unchecked((hash^b)*16777619);
        return $@"Local\rustyfiles-settings-{hash:x8}";
    }

    internal static bool Apply(string profile,Paint paint,Func<bool> current,string? addons=null)
    {
        string file=Path.Combine(profile,"settings.toml");
        using var gate=new Mutex(false,LockName(file));
        try{if(!gate.WaitOne(1000))throw new IOException("RustyFiles is saving settings.");}
        catch(AbandonedMutexException){/* Ownership was transferred to this thread. */}
        try{
            if(!current())return false;
            var original=File.ReadAllBytes(file);
            string text=Utf8.GetString(original);
            string updated=UpdateSettings(text,paint);
            string folder=Path.Combine(profile,"themes",paint.Name);
            Directory.CreateDirectory(folder);
            string colors=Path.Combine(folder,"theme.toml");
            bool missing=!File.Exists(colors);
            if(missing)WriteAtomic(colors,Colors(paint),null);
            if(!current())return false;
            bool changed=updated!=text;
            if(changed)WriteAtomic(file,updated,original);
            // A matching primary profile still needs to populate a missing add-on profile at startup.
            if(addons!=null && current())changed|=PublishAddons(addons,paint,updated);
            return changed||missing;
        }finally{gate.ReleaseMutex();}
    }

    // HyperTask and HyperSnip poll the standard profile even for a portable RustyFiles install.
    // Publish only the appearance. Never replace a separate installation's settings or palettes.
    const string AddonHeader="# Maple Bar | RustyFiles add-ons\n";
    static bool ManagedAddons(string prior)=>prior.StartsWith(AddonHeader,StringComparison.Ordinal) &&
        Regex.IsMatch(prior[AddonHeader.Length..],"""\Atheme = "(light|dark)"\ntheme_folder = "[^"\r\n]+"\naccent_color = "#[0-9A-F]{6}"\nbackdrop = "(mica|micaalt|acrylic|glass|solid)"\n\z""");

    static string AddonSettings(Paint p,string portable)
    {
        var material=Regex.Match(portable,"""(?m)^backdrop\s*=\s*"(mica|micaalt|acrylic|glass|solid)"\s*(?:#.*)?$""");
        string backdrop=material.Success?material.Groups[1].Value:"mica";
        return AddonHeader+$"theme = \"{(p.Night?"dark":"light")}\"\ntheme_folder = \"{p.Name}\"\n"+
            $"accent_color = \"{Hex(p.Accent)}\"\nbackdrop = \"{backdrop}\"\n";
    }

    // Check only what Apply owns. Custom palettes and independent profiles are intentional.
    internal static bool NeedsRepair(string profile,string addons,Paint p)
    {
        try{
            string text=Utf8.GetString(File.ReadAllBytes(Path.Combine(profile,"settings.toml")));
            if(UpdateSettings(text,p)!=text||!File.Exists(Path.Combine(profile,"themes",p.Name,"theme.toml")))return true;
            string file=Path.Combine(addons,"settings.toml");
            if(!File.Exists(file))return true;
            string prior=Utf8.GetString(File.ReadAllBytes(file));
            return ManagedAddons(prior)&&(prior!=AddonSettings(p,text)||!File.Exists(Path.Combine(addons,"themes",p.Name,"theme.toml")));
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or InvalidDataException or DecoderFallbackException){
            return true;
        }
    }

    static bool PublishAddons(string dir,Paint p,string portable)
    {
        string file=Path.Combine(dir,"settings.toml");
        using var gate=new Mutex(false,LockName(file));
        try{if(!gate.WaitOne(1000))throw new IOException("RustyFiles add-on profile is busy.");}
        catch(AbandonedMutexException){/* The previous writer exited. */}
        try{
            var old=File.Exists(file)?File.ReadAllBytes(file):null;
            string prior=old==null?"":Utf8.GetString(old);
            if(old!=null&&!ManagedAddons(prior)){
                Program.Note("RustyFiles add-on sync skipped to preserve independent settings.");
                return false;
            }
            string next=AddonSettings(p,portable);
            string folder=Path.Combine(dir,"themes",p.Name);
            Directory.CreateDirectory(folder);
            string colors=Path.Combine(folder,"theme.toml");
            bool missing=!File.Exists(colors);
            if(missing)WriteAtomic(colors,Colors(p),null);
            if(prior!=next)WriteAtomic(file,next,old);
            return missing || prior!=next;
        }finally{gate.ReleaseMutex();}
    }

    static void WriteAtomic(string path,string content,byte[]? original)
    {
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,content,Utf8);
            if(original==null)File.Move(tmp,path);
            else{
                // Windows can briefly hold the destination open after a save. Check
                // for a competing settings change again before each replacement.
                for(int attempt=0;;attempt++){
                    if(!original.AsSpan().SequenceEqual(File.ReadAllBytes(path)))throw new IOException("Settings changed during sync.");
                    try{File.Replace(tmp,path,null);break;}
                    catch(IOException e)when(attempt<3&&(e.HResult&0xffff) is 32 or 1175){Thread.Sleep(40*(attempt+1));}
                }
            }
        }finally{File.Delete(tmp);}
    }
}
