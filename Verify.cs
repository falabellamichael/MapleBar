using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;

namespace MapleBar;
internal static class Verify
{
    internal static void BlossomPreview(string path)
    {
        var pair=Ui.Row();
        foreach(bool dark in new[]{false,true}){
            var p=new Paint(dark?BarTheme.SakuraDark:BarTheme.SakuraLight);
            var bar=Ui.Row();
            bar.Children.Add(p.Badge(Emblem.Maple,23));
            bar.Children.Add(Ui.Text("  "+p.Name,p.Text,16,true));
            foreach(var key in new[]{Emblem.Assistant,Emblem.Calendar,Emblem.Notes}){
                var image=p.Badge(key,21);
                image.Margin=new Thickness(key==Emblem.Assistant?133:12,0,0,0);
                bar.Children.Add(image);
            }
            bar.Margin=new Thickness(1,0,0,13);
            var body=MapleControls.Group(bar,new ValleyArt(p){Width=390,Height=126});
            pair.Children.Add(new Border{Background=p.Panel,Padding=new Thickness(16),Child=body});
        }
        pair.Measure(new Size(1000,250));pair.Arrange(new Rect(pair.DesiredSize));pair.UpdateLayout();
        Export(pair,Path.Combine(path,"Japanese-Cherry-Blossom.png"));
    }
    internal static void ScenePreview(string path,params BarTheme[] themes)
    {
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        foreach(var key in themes){
            var p=new Paint(key);
            var title=Ui.Row();
            title.Children.Add(p.Badge(Emblem.Maple,28));
            title.Children.Add(Ui.Text("  "+p.Name,p.Text,19,true));
            var icons=Ui.Row();
            foreach(var icon in new[]{Emblem.Assistant,Emblem.Calendar,Emblem.Notes}){
                var badge=p.Badge(icon,25);
                badge.Margin=new Thickness(15,0,0,0);
                icons.Children.Add(badge);
            }
            var line=MapleControls.Line(title,icons);
            line.Margin=new Thickness(2,0,2,15);
            grid.Children.Add(new Border{Background=p.Panel,Padding=new Thickness(20),CornerRadius=new CornerRadius(16),
                Margin=new Thickness(6),Child=MapleControls.Group(line,new ValleyArt(p){Width=546,Height=176.4})});
        }
        var sheet=new Border{Background=Paint.Ink("#161821"),Padding=new Thickness(8),Child=grid};
        sheet.Measure(new Size(1400,800));sheet.Arrange(new Rect(sheet.DesiredSize));sheet.UpdateLayout();
        Export(sheet,path);
    }
    internal static void LogoPreview(string path)
    {
        var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        foreach(var theme in Enum.GetValues<BarTheme>()){
            var p=new Paint(theme);
            var heading=Ui.Row();
            heading.Children.Add(SimpleRagLogo.Icon(p));
            heading.Children.Add(Ui.Text("  Maple AI",p.Text,19,true));
            var label=Ui.Text(p.Name,p.Soft,12);
            label.Margin=new Thickness(1,10,0,0);
            var color=new Border{Background=p.PrimaryFill,Height=5,Width=26,CornerRadius=new CornerRadius(3),
                VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,5)};
            var content=MapleControls.Group(heading,MapleControls.Line(label,color));
            tiles.Children.Add(new Border{Background=p.Panel,Child=content,Width=218,Padding=new Thickness(18,14,18,13)});
        }
        tiles.Measure(new Size(900,600));tiles.Arrange(new Rect(tiles.DesiredSize));tiles.UpdateLayout();
        Export(tiles,Path.Combine(path,"Maple-AI-logos.png"));
    }
    public static void Export(FrameworkElement target,string path)
    {
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth),(int)Math.Ceiling(target.ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(target);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file=File.Create(path);encoder.Save(file);
    }
    public static int Run(string path)
    {
        Directory.CreateDirectory(path);
        using var report=new StreamWriter(Path.Combine(path,"test.log")){AutoFlush=true};
        try {
            var bar=new Strip(new Options(),true);
            bool pass=bar.VerifyControls(path,report);
            report.WriteLine(pass?"PASS":"FAIL");
            return pass?0:1;
        }catch(Exception ex){report.WriteLine(ex);return 2;}
    }
}

internal sealed partial class Strip
{
    // Run the actual reservation logic against a simulated Windows work area.
    // These checks never change the desktop, even when Maple is already open.
    static void VerifyRustyArea(Action<bool,string> test)
    {
        var original=new ShellEdge.Box{L=8,T=4,R=2520,B=1390};
        var desktop=original;
        int writes=0;
        bool Apply(ShellEdge.Box next){desktop=next;writes++;return true;}
        var area=new ShellEdge.RustyArea(true);
        ShellEdge.Box Fit(int top,int left,int right=0)=>area.Fit(desktop,top,left,right,Apply);
        test(Fit(24,0).Equals(original)&&desktop.T==28&&desktop.L==8,"RustyFiles top only");
        test(Fit(24,24).Equals(original)&&desktop.L==32&&desktop.T==28,"RustyFiles rail");
        test(Fit(24,521).Equals(original)&&desktop.L==529&&desktop.R==2520&&desktop.B==1390,"RustyFiles pinned width and dock");
        test(Fit(24,521).Equals(original)&&writes==3,"RustyFiles repeat notification does not grow the reservation");
        desktop.B=1360;
        test(Fit(24,624).B==1360&&desktop.L==632&&desktop.B==1360,"RustyFiles resize respects changed bottom edge");
        test(Fit(24,24).L==8&&desktop.L==32,"RustyFiles unpin releases only panel");
        Fit(24,0);
        Fit(0,0);
        original.B=1360;
        test(desktop.Equals(original),"RustyFiles quit restores both edges and keeps new dock");
        area=new(false);
        int previous=writes;
        test(Fit(24,521).Equals(original)&&desktop.Equals(original)&&writes==previous,"RustyFiles overlay leaves work area untouched");
        area=new(true);
        Fit(24,521);
        desktop=original;
        Fit(24,521);
        test(writes==previous+1&&!area.Reserve&&desktop.Equals(original),"RustyFiles conflicting host cannot cause resize loop");
        // Right rail: the same reservation on the opposite edge.
        desktop=original;writes=0;
        area=new ShellEdge.RustyArea(true);
        Fit(24,0,45);
        test(desktop.T==28&&desktop.R==2475&&desktop.L==8,"RustyFiles right rail reserves the right edge");
        Fit(24,0,490);
        test(desktop.R==2030&&desktop.L==8&&writes==2,"RustyFiles pinned right width");
        Fit(24,0,490);
        test(writes==2,"RustyFiles right repeat notification does not grow");
        desktop=original;
        Fit(24,0,45);
        desktop=original;
        Fit(24,0,45);
        test(!area.Reserve&&desktop.R==2520,"RustyFiles conflicting right host cannot cause resize loop");
        area=new ShellEdge.RustyArea(true);
        desktop=original;
        Fit(24,0,490);
        Fit(0,0,0);
        test(desktop.R==2520&&desktop.L==8,"RustyFiles right rail quit restores the right edge");
    }

    static void VerifyWindowsModes(string folder,Action<bool,string> test)
    {
        // Exercise the real DWORD writes without changing the user's colors.
        string path=@"Software\MapleBar-ColorCheck-"+Guid.NewGuid().ToString("N");
        using var key=Registry.CurrentUser.CreateSubKey(path,true,RegistryOptions.Volatile);
        try{
            key.SetValue("ColorPrevalence",1);
            string root=Path.Combine(folder,"Desktop-"+Guid.NewGuid().ToString("N"));
            key.SetValue("SyncRustyFiles",1);
            test(!RustySupport.UsesRustyFiles(key,root)&&TaskbarSync.WindowsEnabled(key),"Windows fallback without RustyFiles");
            Directory.CreateDirectory(Path.Combine(root,"current"));
            File.WriteAllText(Path.Combine(root,".portable"),"");
            test(!RustySupport.UsesRustyFiles(key,root),"Windows fallback with stale RustyFiles marker");
            File.WriteAllText(Path.Combine(root,"current","rustyfiles.exe"),"fixture");
            test(RustySupport.UsesRustyFiles(key,root),"RustyFiles repair for opted-in portable install");
            key.SetValue("SyncRustyFiles",0);
            test(!RustySupport.UsesRustyFiles(key,root),"Windows fallback when RustyFiles sync disabled");
            key.SetValue("SyncWindowsColors",0);
            key.SetValue("SyncWindhawk",0);
            test(TaskbarSync.NeedsHelper("EspressoDark","IcedCappLight",true)&&
                TaskbarSync.NeedsHelper(null,"IcedCappLight",false)&&
                !TaskbarSync.NeedsHelper(null,"IcedCappLight",true)&&
                !TaskbarSync.NeedsHelper("IcedCappLight","IcedCappLight",true),
                "rapid light-dark-light queues the final palette without reloading a settled match");
            test(!TaskbarSync.WindowsEnabled(key)&&!TaskbarSync.NeedsWindowsRepair(key,BarTheme.PepsiLight),
                "Windows repair honors disabled color and Windhawk sync");
            string profile=Path.Combine(root,"data"),addons=Path.Combine(root,"addons");
            var off=RustySupport.Check(0,null,BarTheme.PepsiLight,key,profile,addons);
            test(!off.Enabled&&!off.Mismatch,"all sync switches off suppress repair");
            key.SetValue("SyncRustyFiles",1);
            var dock=RustySupport.Check(0,null,BarTheme.PepsiLight,key,profile,addons);
            test(dock.Enabled&&dock.Mismatch&&dock.Issue!=null,"missing dock profile and missing live refresh both reported");
            Directory.CreateDirectory(profile);
            File.WriteAllText(Path.Combine(profile,"settings.toml"),
                "theme = \"dark\"\ntheme_folder = \"\"\naccent_color = \"\"\ndock_text_color = \"\"\n"+
                "dock_bar_app_theme = false\ndock_backdrop_always = false\ndock_maximized_backdrop = \"solid\"\ndock_backdrop_hide_maximized = false\n");
            key.SetValue("SyncWindowsColors",1);
            foreach(var choice in new[]{BarTheme.PepsiLight,BarTheme.CocaColaDark}){
                RustyTheme.Apply(profile,new Paint(choice),()=>true,addons);
                var both=RustySupport.Check(dock.Stamp,dock.Issue,choice,key,profile,addons);
                test(both.Enabled&&both.Issue==dock.Issue&&both.Mismatch==TaskbarSync.NeedsWindowsRepair(key,choice),
                    choice+" Windows color check remains active beside cached RustyFiles support");
            }
            key.SetValue("SyncRustyFiles",0);
            foreach(var theme in Enum.GetValues<BarTheme>()){
                var tray=WindhawkPalette.TaskbarValues(theme.ToString());
                var toast=WindhawkPalette.NotificationValues(theme.ToString());
                int light=Paint.IsNight(theme)?0:1;
                string mode=light==1?"RequestedTheme=1":"RequestedTheme=2";
                test(tray["controlStyles[14].styles[0]"]==mode &&
                    tray.GetValueOrDefault("controlStyles[15].styles[0]")?.Contains("MapleClock")==true &&
                    toast.GetValueOrDefault("controlStyles[10].styles[0]")==mode &&
                    toast.GetValueOrDefault("controlStyles[11].styles[0]")?.Contains("MapleShellInk")==true &&
                    toast.GetValueOrDefault("controlStyles[12].styles[0]")?.Contains("MapleShellInk")==true,
                    theme+" tray icons and notification contrast");
                key.SetValue("SystemUsesLightTheme",1-light);
                test(TaskbarSync.WindowsMismatch(key,theme)&&TaskbarSync.ApplyWindowsModes(key,theme) &&
                    !TaskbarSync.WindowsMismatch(key,theme)&&
                    key.GetValue("SystemUsesLightTheme") is int system && system==light && key.GetValue("AppsUseLightTheme") is int apps && apps==light &&
                    key.GetValue("ColorPrevalence") is 1 && !TaskbarSync.ApplyWindowsModes(key,theme),
                    theme+" Windows icons and apps "+(light==1?"light":"dark")+", repeat unchanged");
            }
        }finally{Registry.CurrentUser.DeleteSubKey(path);}
    }

    void VerifyRustyThemes(string path,Action<bool,string> test)
    {
        // A portable fixture. Never run the desktop sync or touch live settings in --check.
        // Start clean: a previous run may have left RustyFiles mirror files behind.
        var profile=Path.Combine(path,"RustyFiles","data");
        var addons=Path.Combine(path,"Roaming","rustyfiles");
        if(Directory.Exists(profile))Directory.Delete(profile,true);
        if(Directory.Exists(addons))Directory.Delete(addons,true);
        string mirror=Path.Combine(addons,"settings.toml");
        Directory.CreateDirectory(profile);
        string file=Path.Combine(profile,"settings.toml");
        const string sample="""
            accent_color = ""
            backdrop = "acrylic"
            background_image = "private.webp"
            dock_backdrop_always = false
            dock_backdrop_hide_maximized = false
            dock_bar_app_theme = true
            dock_maximized_backdrop = "solid"
            dock_text_color = "#FFFFFF" # user override
            dock_autohide = true
            dock_position = "bottom"
            menu_material = "automatic" # popup material
            session_tabs = [
                "A",
            ]
            theme = "black"
            theme_folder = "Sakura Dark"
            [other]
            theme = "original"
            """;
        string original="\ufeff"+sample.ReplaceLineEndings("\r\n");
        File.WriteAllText(file,original);
        test(!RustyTheme.Apply(profile,new Paint(BarTheme.MapleDusk),()=>false,addons) && !File.Exists(mirror),"stale RustyFiles request skipped");
        foreach(var choice in Enum.GetValues<BarTheme>()){
            var p=new Paint(choice);
            bool changed=RustyTheme.Apply(profile,p,()=>true);
            string actual=System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(file));
            string accent=((System.Windows.Media.SolidColorBrush)p.Accent).Color.ToString()[3..];
            string expected=original.Replace("accent_color = \"\"",$"accent_color = \"#{accent}\"")
                .Replace("dock_backdrop_always = false","dock_backdrop_always = true")
                .Replace("menu_material = \"automatic\"","menu_material = \"solid\"")
                .Replace("dock_text_color = \"#FFFFFF\"","dock_text_color = \"\"")
                .Replace("\"black\"",p.Night?"\"dark\"":"\"light\"").Replace("Sakura Dark",p.Name);
            test(changed && actual==expected && !RustyTheme.Apply(profile,p,()=>true),choice+" RustyFiles One bar and unrelated settings");
            test(RustyTheme.NeedsRepair(profile,addons,p),choice+" missing or stale add-on profile detected");
            string toml=File.ReadAllText(Path.Combine(profile,"themes",p.Name,"theme.toml"));
            test(toml.Split("accent = \"#"+accent+"\"").Length==3 && toml.Split("card_bg = ").Length==3,
                choice+" RustyFiles light and dark palettes");
            test(RustyTheme.Apply(profile,p,()=>true,addons) && !RustyTheme.Apply(profile,p,()=>true,addons)
                && !RustyTheme.NeedsRepair(profile,addons,p)
                && File.ReadAllText(Path.Combine(addons,"themes",p.Name,"theme.toml"))==toml,
                choice+" matching profile repairs add-on palette once");
            var lines=File.ReadAllLines(mirror);
            test(lines.Length==5 && lines[1]==$"theme = \"{(p.Night?"dark":"light")}\"" &&
                lines[2]==$"theme_folder = \"{p.Name}\"" && lines[3]==$"accent_color = \"#{accent}\"" &&
                lines[4]=="backdrop = \"acrylic\"" && !File.ReadAllText(mirror).Contains("private.webp"),
                choice+" add-ons get only the appearance");
        }
        var last=new Paint(BarTheme.PoisonDartFrog);
        File.Delete(Path.Combine(profile,"themes",last.Name,"theme.toml"));
        test(RustyTheme.NeedsRepair(profile,addons,last)&&RustyTheme.Apply(profile,last,()=>true,addons)&&
            !RustyTheme.NeedsRepair(profile,addons,last)&&!RustyTheme.Apply(profile,last,()=>true,addons),
            "reselecting the same theme restores a missing portable palette once");
        var custom=File.ReadAllText(mirror)+"language = \"en\"\n";
        File.WriteAllText(mirror,custom);
        RustyTheme.Apply(profile,new Paint(BarTheme.MapleDusk),()=>true,addons);
        test(File.ReadAllText(mirror)==custom&&!RustyTheme.NeedsRepair(profile,addons,new Paint(BarTheme.MapleDusk)),
            "never replace or flag independent add-on settings");
        File.WriteAllText(mirror,"theme = \"system\"\n");
        RustyTheme.Apply(profile,new Paint(BarTheme.SakuraDark),()=>true,addons);
        test(File.ReadAllText(mirror)=="theme = \"system\"\n","never take over a nonportable RustyFiles profile");
        bool refused=false;
        try{RustyTheme.UpdateSettings(original.Replace("theme_folder","unknown_key"),new Paint(BarTheme.SakuraLight));}
        catch(InvalidDataException){refused=true;}
        test(refused,"unknown RustyFiles layout left alone");
        themeRepairAvailable=true;
        RustyRepairVersion="fixture";
        var repairs=PanelFor("Maple");
        repairs.Measure(new Size(338,900));repairs.Arrange(new Rect(repairs.DesiredSize));repairs.UpdateLayout();
        var labels=Descendants(repairs).OfType<Button>().Select(AutomationProperties.GetName).ToArray();
        test(labels.Contains("Repair theme sync")&&labels.Contains("Repair RustyFiles themes"),
            "color repair and dock binary repair are independently available");
        themeRepairAvailable=false;
        RustyRepairVersion=null;
        foreach(var from in Enum.GetValues<BarTheme>()){
            var first=new Paint(from);
            string start=RustyTheme.UpdateSettings(original,first);
            foreach(var to in Enum.GetValues<BarTheme>()){
                var next=new Paint(to);
                string end=RustyTheme.UpdateSettings(start,next);
                test(end==RustyTheme.UpdateSettings(original,next)&&end.Contains("menu_material = \"solid\" # popup material")
                    &&end.Contains($"theme_folder = \"{next.Name}\"")&&end.Contains(next.Night?"theme = \"dark\"":"theme = \"light\"")
                    &&end.Contains("background_image = \"private.webp\"")&&end.Contains("theme = \"original\""),
                    $"RustyFiles transition {from} to {to}");
            }
        }
        string binary=Path.Combine(profile,"test.bin");
        File.WriteAllText(binary,"Previous dock icon patch");
        test(!RustySupport.HasLiveRefresh(binary),"RustyFiles update without live refresh needs repair");
        File.WriteAllText(binary,new string('x',65533)+"MapleLiveTheme-v2 refreshing windows for ");
        test(RustySupport.HasLiveRefresh(binary),"RustyFiles live refresh found across a read boundary");
        string launcher=RustySupport.ExtractKit(Path.Combine(path,"Repair test"));
        string kit=Path.GetDirectoryName(launcher)!;
        string script=File.ReadAllText(Path.Combine(kit,"Repair-MapleDock.ps1"));
        string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            File.ReadAllBytes(Path.Combine(kit,"RustyFiles-Maple-appearance.patch"))));
        test(File.ReadAllText(launcher).Contains("Repair-MapleDock.ps1")&&script.Contains(hash)&&
            File.Exists(Path.Combine(kit,"README.txt"))&&File.Exists(Path.Combine(kit,"RustyFiles-LICENSE.txt")),
            "RustyFiles repair embedded and patch checksum matches");
    }

    internal bool VerifyControls(string path,TextWriter report)
    {
        bool pass=true;
        void Test(bool ok,string note){
            if(!ok)pass=false;
            report.WriteLine((ok?"OK ":"FAIL ")+note);
        }
        var display=ShellEdge.Primary();
        report.WriteLine($"Screen {display.Screen} work {display.Work} scale {ShellEdge.GetDpiForSystem()}");
        var screen=new ShellEdge.Box{L=0,T=0,R=2560,B=1440};
        Test(ShellEdge.CoversScreen(screen,screen)&&
            ShellEdge.CoversScreen(new ShellEdge.Box{L=-2,T=0,R=2562,B=1440},screen)&&
            !ShellEdge.CoversScreen(new ShellEdge.Box{L=0,T=24,R=2560,B=1440},screen)&&
            !ShellEdge.CoversScreen(new ShellEdge.Box{L=-8,T=16,R=2088,B=1448},screen)&&
            !ShellEdge.CoversScreen(new ShellEdge.Box{L=0,T=0,R=2560,B=1439},screen)&&
            ShellEdge.IsShellOrDesktopClass("Progman")&&ShellEdge.IsShellOrDesktopClass("WorkerW")&&
            ShellEdge.IsShellOrDesktopClass("Shell_TrayWnd")&&!ShellEdge.IsShellOrDesktopClass("Chrome_WidgetWin_1"),
            "fullscreen screen-coverage and shell-class guards");
        VerifyRustyArea(Test);
        VerifyWindowsModes(path,Test);
        VerifyRustyThemes(path,Test);
        Test(new Typeface(Paint.Mono,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out var face)
             && face.FamilyNames.Values.Any(n=>n.StartsWith("Maple Mono")), "Maple Mono");
        for(int i=0;i<5;i++){
            var sample=sensors.Read();
            if(i>0)history.Append(sample);
            report.WriteLine(sample.ToString());
            if(i<4)Thread.Sleep(1000);
        }
        Test(Enum.GetValues<Channel>().All(ch=>double.IsFinite(history[ch,0])), "six live counters");
        foreach(string app in new[]{"Hermes","OpenCode","Visual Studio Code","Vivaldi"})Test(Shortcut(app)!=null,app);
        // Simulate the same rolling buffer at its oldest/newest boundary.
        var ring=new History();
        for(int i=0;i<65;i++)ring.Append(history.Latest with {Cpu=i});
        Test(ring.Length==60&&ring[Channel.CPU,0]==64&&ring[Channel.CPU,59]==5 && double.IsNaN(ring[Channel.CPU,60]),"minute rollover");
        Test(ring.Peak(Channel.CPU)==64,"ring peak");
        var today=DateTime.Today;
        var stamp=DateTime.SpecifyKind(today,DateTimeKind.Utc).ToFileTimeUtc()/10;
        Test(Vivaldi.Stamp(stamp,true)==today&&Vivaldi.Stamp(stamp,false)==DateTime.FromFileTimeUtc(stamp*10).ToLocalTime()
            &&Vivaldi.Stamp(long.MaxValue,false)==null,"floating date, UTC conversion and invalid time");
        var days=new Entry("Trip","",today.AddDays(-1),today.AddDays(1),true);
        Test(days.On(today)&&!days.On(today.AddDays(1))&&days.Upcoming(DateTime.Now),"exclusive midnight boundary");
        Test(Vivaldi.Read(Page.Events,today,Path.Combine(path,"missing-profile")).Error!=null,"missing Vivaldi data");
        var notes=new Snapshot([new("Maple colour study","Sunset, copper and deep plum.",today),
            new("Sketchbook","Mountain silhouettes",today.AddDays(-1)),new("Reading list","",today.AddDays(-3))]);
        var tasks=new Snapshot([new("Prepare the demo","",today.AddDays(1),AllDay:true),
            new("Check the icons","",today.AddDays(2).AddHours(9)),new("Archive drafts","",Done:true)]);
        var events=new Snapshot([new("Studio day","",today,today.AddDays(1),true),
            new("Design review","Bring the swatches",today.AddDays(1).AddHours(10),today.AddDays(1).AddHours(11),Place:"Workshop"),
            new("Lunch in the park","",today.AddDays(3).AddHours(12),today.AddDays(3).AddHours(13)),
            new("Train to Montréal","",today.AddDays(4).AddHours(7),today.AddDays(4).AddHours(8))]);
        Test(VisibleEntries(Page.Events,events,today,null,false,DateTime.Now).Count==4 &&
            VisibleEntries(Page.Events,events,today,today.AddDays(1),false,DateTime.Now).Count==1,"agenda and day filtering");
        Test(VisibleEntries(Page.Tasks,tasks,today,null,true,DateTime.Now).Count==1&&
            VisibleEntries(Page.Tasks,tasks,today,null,false,DateTime.Now).Count==2,"completed and open tasks");
        Verify.BlossomPreview(path);
        Verify.ScenePreview(Path.Combine(path,"Maple-Drinks.png"),BarTheme.CocaColaDark,BarTheme.PepsiLight,BarTheme.IcedCappLight,BarTheme.EspressoDark);
        Verify.ScenePreview(Path.Combine(path,"Nature-Pack.png"),BarTheme.LemonadeLight,BarTheme.PoisonDartFrog);
        Verify.LogoPreview(path);
        Content=null;
        foreach(int width in new[]{2560,3840,1920,1800,1700,1536,1500,1440,1366,1280,1230,1180,1080,1024,980,900,800}){
            foreach(var theme in Enum.GetValues<BarTheme>()){
                options.Theme=theme;
                bool alt=options.Seconds=options.Dusk||options.TokyoNight;
                Rebuild(width);root.Width=width;root.Height=24;
                if(alt)clock.Text=(mode>=2?"Wed 28 May   ":"")+"11:59:59 PM";
                root.Measure(new Size(width,24));root.Arrange(new Rect(0,0,width,24));root.UpdateLayout();Gaps();
                double gapLeft=horizon.MidLeft-horizon.LeftEnd, gapRight=horizon.RightStart-horizon.MidRight;
                var first=middle.TranslatePoint(new Point(0,0),root);
                var right=end.TranslatePoint(new Point(0,0),root);
                Test(gapLeft>0 && gapRight>0 && root.ActualHeight==24 && first.X>start.ActualWidth+start.Margin.Left &&
                    first.X+middle.ActualWidth<right.X && right.X+end.ActualWidth<=width,$"{width} {paint.Name} gaps {gapLeft} {gapRight}");
                var left=start.Children.OfType<Button>().ToArray();
                Test(left.Length==6 && left.All(b=>b.Content is Image && b.ToolTip is string t &&
                    t==AutomationProperties.GetName(b)&&b.ActualWidth>=24&&b.ActualHeight>=21)
                    && end.Children.OfType<Button>().Count(b=>AutomationProperties.GetName(b)=="Calendar")==1,
                    "six named icon buttons and one right calendar");
                string prefix=paint.Scenic?paint.Theme+"-":paint.Tokyo?"tokyo-":paint.Sakura?"sakura-":"";
                if(width is 2560 or 1920 or 1366 or 1024)Verify.Export(root,Path.Combine(path,$"bar-{width}-{prefix}{(alt?"dark":"light")}.png"));
            }
        }
        foreach(var theme in Enum.GetValues<BarTheme>()){
            options.Theme=theme;Rebuild(2560);
            var taskbar=TaskbarPalette.Values(options.Theme.ToString());
            Test(taskbar.Count==18 && taskbar["controlStyles[14].styles[0]"]==(paint.Night?"RequestedTheme=2":"RequestedTheme=1") &&
                Enumerable.Range(0,8).All(i=>taskbar[$"themeResourceVariables[{2*i}]"].Replace("@Light","@Dark")==
                    taskbar[$"themeResourceVariables[{2*i+1}]"]),paint.Name+" taskbar resource pairs and tray contrast");
            var suffix=PreviewSuffix;
            if(paint.Tokyo||paint.Scenic||theme==BarTheme.MapleSunset){
                var scene=new ValleyArt(paint){Width=780,Height=252};
                scene.Measure(new Size(780,252));scene.Arrange(new Rect(scene.DesiredSize));scene.UpdateLayout();
                Verify.Export(scene,Path.Combine(path,paint.Name.Replace(" ","-")+".png"));
            }
            if(theme==BarTheme.IcedCappLight||paint.Nature){
                static double Light(Brush brush){
                    var c=((SolidColorBrush)brush).Color;
                    return .2126*c.ScR+.7152*c.ScG+.0722*c.ScB+.05;
                }
                static double Contrast(Brush a,Brush b)=>Math.Max(Light(a),Light(b))/Math.Min(Light(a),Light(b));
                var stops=((LinearGradientBrush)new DrinkArt(paint).Background(0)).GradientStops;
                if(!paint.Nature)Test(((SolidColorBrush)paint.Panel).Color==Colors.White&&stops[1].Color==Colors.White
                     &&stops[^2].Color==Colors.White&&taskbar["themeResourceVariables[2]"].EndsWith("=#FFFFFFFF"),
                     "Iced Capp white panel and white bar centers");
                Test(new[]{paint.Panel,paint.Well,paint.Tint}.All(bg=>
                     new[]{paint.Text,paint.Soft,paint.Accent}.All(fg=>Contrast(bg,fg)>=4.5)),
                     paint.Name+" text contrast on panels, cards and highlights");
                Test(Contrast(paint.PrimaryFill,paint.PrimaryText)>=4.5
                     &&Contrast(paint.PrimaryHover,paint.PrimaryText)>=4.5&&Contrast(paint.Panel,paint.Plot[1])>=4.5,
                     paint.Name+" readable primary actions and Stop");
                if(paint.Nature)Test(stops.All(stop=>paint.Plot.All(line=>Contrast(line,new SolidColorBrush(stop.Color))>=3)),
                    paint.Name+" graph contrast across the bar");
            }else Test(paint.PrimaryFill==paint.Accent&&paint.PrimaryText==paint.Panel&&paint.PrimaryHover==paint.Soft,
                       paint.Name+" original button colors");
            if(paint.Sakura){
                bool night=paint.Night;
                Color ColorOf(Brush b)=>((SolidColorBrush)b).Color;
                Test(night?ColorOf(paint.Panel)==Color.FromRgb(7,7,7)&&ColorOf(paint.Accent)==Colors.White:
                    ColorOf(paint.Panel)==Colors.White&&ColorOf(paint.Accent).R>ColorOf(paint.Accent).G,
                    paint.Name+" panel and accent");
                if(night)Test(paint.Plot.Concat(new[]{paint.Accent,paint.Well,paint.Soft,paint.Text,paint.Tint,paint.Hover,paint.Stroke})
                    .Select(ColorOf).All(c=>c.R==c.G&&c.G==c.B),"monochrome palette and graphs");
            }
            CheckDesk(path,Test,events);
            var art=Ui.Row();
            foreach(var icon in Enum.GetValues<Emblem>().Where(k=>k!=Emblem.Mail)){
                var image=paint.Badge(icon,68);
                image.Margin=new Thickness(13,12,13,12);art.Children.Add(image);
            }
            var sheet=new Border{Child=art,Background=paint.Panel,Padding=new Thickness(8,3,8,3)};
            sheet.Measure(new Size(800,128));sheet.Arrange(new Rect(sheet.DesiredSize));sheet.UpdateLayout();
            Verify.Export(sheet,Path.Combine(path,"icons"+suffix+".png"));
            foreach(string menuName in new[]{"Maple","Themes","Apps","CPU","RAM","GPU","Disk","Download","Upload","Calendar","Vivaldi Notes","Vivaldi Tasks"}){
                var sample=menuName switch{"Calendar"=>events,"Vivaldi Notes"=>notes,"Vivaldi Tasks"=>tasks,_=>null};
                var box=PanelFor(menuName,sample);
                box.Measure(new Size(338,900));box.Arrange(new Rect(box.DesiredSize));box.UpdateLayout();
                Test(box.ActualHeight>110&&box.ActualHeight<630,$"{menuName} {box.ActualWidth}x{box.ActualHeight}");
                Verify.Export(box,Path.Combine(path,menuName+suffix+".png"));
                if(sample!=null)Test(CheckPersonal(box,menuName),menuName+" click paths");
            }
        }
        void PressMenu(string menu,string title){
            var picker=PanelFor(menu);
            picker.Measure(new Size(338,900));picker.Arrange(new Rect(picker.DesiredSize));picker.UpdateLayout();
            var b=Descendants(picker).OfType<Button>().Single(x=>AutomationProperties.GetName(x)==title);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        foreach(string title in new[]{"Sakura Light","Tokyo Night","Maple Dusk","Sakura Dark","Coca-Cola Dark","Pepsi Light","Espresso Dark","Iced Capp Light","Lemonade Light","Poison Dart Frog","Maple Sunset"}){
            PressMenu("Themes",title);
            var saved=System.Text.Json.JsonSerializer.Deserialize<Options>(System.Text.Json.JsonSerializer.Serialize(options));
            Test(paint.Name==title&&saved!=null&&paint.Matches(saved),title+" picker and serialized preference");
            if(paint.Tokyo)continue;
            var original=paint;
            PressMenu("Maple","Dark mode");
            Test(!paint.Tokyo&&paint.Sakura==original.Sakura&&paint.Soda==original.Soda&&paint.Coffee==original.Coffee&&
                paint.Nature==original.Nature&&paint.Night!=original.Night,title+" switches within its pair");
            PressMenu("Maple","Dark mode");
            Test(paint.Name==title,title+" switches back");
            if(!paint.Scenic)continue;
            PressMenu("Maple","Scenic artwork");Gaps();
            Test(!options.Artwork&&horizon.MidLeft==horizon.LeftEnd&&horizon.MidRight==horizon.RightStart,title+" hides scenery");
            PressMenu("Maple","Scenic artwork");Gaps();
            Test(options.Artwork&&horizon.MidLeft>horizon.LeftEnd&&horizon.MidRight<horizon.RightStart,title+" restores scenery");
        }
        Test(System.Text.Json.JsonSerializer.Deserialize<Options>("""{"Dusk":true}""") is { Dusk:true, CherryBlossom:false },
            "existing Maple Dusk preferences keep their theme");
        options.Sidebar=false;Rebuild(2560);
        PressMenu("Maple","Refit Maple");
        Test(!options.Sidebar&&side==null&&assistant==null,"refit keeps a hidden sidebar closed");
        Test(start.Children.OfType<Button>().Count()==6&&!buttons.Any(b=>AutomationProperties.GetName(b)=="Maple AI"),"sidebar disabled");
        DeskTests.Storage(path,Test);
        sensors.Dispose();
        return pass;
    }
    internal static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
            var child=VisualTreeHelper.GetChild(parent,i);
            yield return child;
            foreach(var nested in Descendants(child))yield return nested;
        }
    }
    static bool CheckPersonal(Border box,string name)
    {
        bool Press(string label){
            var b=Descendants(box).OfType<Button>().FirstOrDefault(b=>AutomationProperties.GetName(b)==label);
            if(b==null||!b.IsEnabled)return false;
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            box.Measure(new Size(338,900));box.Arrange(new Rect(box.DesiredSize));box.UpdateLayout();
            return true;
        }
        if(name=="Vivaldi Tasks")return Press("Show completed  (1)")&&Press("Archive drafts")&&Press("Back")&&Press("Show open tasks  (2)");
        if(name=="Vivaldi Notes")return Press("Maple colour study")&&Press("Back")&&Press("Refresh");
        if(!Press("Next page")||!Press("Train to Montréal")||!Press("Back")||!Press("Previous page"))return false;
        var grid=Descendants(box).OfType<MonthGrid>().Single();
        var first=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1);
        grid.Choose(((int)first.DayOfWeek+6)%7+DateTime.Today.Day-1);
        box.UpdateLayout();
        return Press("Studio day")&&Press("Back")&&Press("Next  ›")&&Press("‹  Prev")&&Press("Today");
    }
}
