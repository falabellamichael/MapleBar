using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace MapleBar;

internal sealed class Options
{
    public bool Dusk {get;set;}
    public bool CherryBlossom {get;set;}
    public bool TokyoNight {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [System.Text.Json.Serialization.JsonPropertyName("DrinkFamily")] // Preserve existing saved pairs.
    public string? ThemeFamily {get;set;}
    // Keep the saved Maple and Sakura settings compatible with earlier releases.
    internal BarTheme Theme
    {
        get=>TokyoNight?BarTheme.TokyoNight:ThemeFamily switch{
            "Nature"=>Dusk?BarTheme.PoisonDartFrog:BarTheme.LemonadeLight,
            "Soda"=>Dusk?BarTheme.CocaColaDark:BarTheme.PepsiLight,
            "Coffee"=>Dusk?BarTheme.EspressoDark:BarTheme.IcedCappLight,
            _=>CherryBlossom?(Dusk?BarTheme.SakuraDark:BarTheme.SakuraLight):Dusk?BarTheme.MapleDusk:BarTheme.MapleSunset
        };
        set{
            ThemeFamily=value switch{
                BarTheme.PoisonDartFrog or BarTheme.LemonadeLight=>"Nature",
                BarTheme.CocaColaDark or BarTheme.PepsiLight=>"Soda",
                BarTheme.EspressoDark or BarTheme.IcedCappLight=>"Coffee",
                _=>null
            };
            TokyoNight=value==BarTheme.TokyoNight;
            if(TokyoNight)return;
            CherryBlossom=value is BarTheme.SakuraDark or BarTheme.SakuraLight;
            Dusk=value is BarTheme.MapleDusk or BarTheme.SakuraDark or BarTheme.CocaColaDark or BarTheme.EspressoDark or BarTheme.PoisonDartFrog;
        }
    }
    public bool Graphs {get;set;}=true;
    public bool Seconds {get;set;}
    public bool Clock24 {get;set;}
    public bool Bits {get;set;}=true;
    public bool ShowDate {get;set;}=true;
    public bool Artwork {get;set;}=true;
    public bool Sidebar {get;set;}=true;
    public bool SidebarRight {get;set;}
    public bool Pinned {get;set;}
    public int SidePanelWidth {get;set;}=MapleDesk.DefaultPanelWidth;
    public bool YoloMode {get;set;}
    public bool DiscordReplies {get;set;}
    public string DiscordOwnerId {get;set;}="";
    public string DiscordBotId {get;set;}="";
    public Provider LastProvider {get;set;}=Provider.REACH;
    public Dictionary<Provider,string> Models {get;set;}=[];
    static string FileName=>Path.Combine(Program.State,"preferences.json");
    public static Options Read(){
        if(!File.Exists(FileName))return new(){LastProvider=Provider.Cohere};
        try{return JsonSerializer.Deserialize<Options>(File.ReadAllText(FileName))??new();}
        catch(Exception e)when(e is JsonException or IOException or UnauthorizedAccessException){return new();}
    }
    public void Save()=>Program.AtomicWrite(FileName,JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));
}
internal static class Program
{
    public static readonly string State=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MapleBar");
    const string StopName=@"Local\MapleBar.Exit.Desktop.V1";
    internal static string? ProofFolder { get; private set; }
    public static void AtomicWrite(string path,string data)
    {
        string part=path+"."+Environment.ProcessId+".tmp";
        File.WriteAllText(part,data);
        File.Move(part,path,true);
    }
    public static void Note(string text)
    {
        try{File.AppendAllText(Path.Combine(State,"session.log"),$"{DateTime.Now:O} {text}\n");}catch(IOException){}
    }
    public static void Open(string target)
    {
        try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
        catch(Exception ex){Note("Launch failed "+ex.Message);MessageBox.Show("Windows couldn't open this item.\n"+ex.Message,"Maple Bar");}
    }
    [STAThread]
    public static int Main(string[] args)
    {
        Directory.CreateDirectory(State);
        if(args is ["--exit"]){
            if(!EventWaitHandle.TryOpenExisting(StopName,out var stop))return 1;
            using(stop)stop.Set();
            return 0;
        }
        bool check=args is ["--check",_];
        using var mutex=new Mutex(true,check?null:@"Local\MapleBar.Desktop.V1",out bool fresh);
        if(!check&&!fresh)return 0;
        try{
            // A 24-pixel strip repaints once a second. Avoid a persistent GPU device for this window.
            System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
            CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("en-CA");
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            if(check)return Verify.Run(args[1]);
            if(args is ["--verify-live",var folder,..] && Directory.Exists(folder))ProofFolder=folder;
            using var quit=new EventWaitHandle(false,EventResetMode.ManualReset,StopName);
            var bar=new Strip(Options.Read(),false);
            if(ProofFolder!=null&&args is [_,_,"--pinned"])bar.Loaded+=(_,_)=>bar.RestorePinned();
            var handle=ThreadPool.RegisterWaitForSingleObject(quit,(_,_)=>app.Dispatcher.BeginInvoke(bar.Close),null,-1,true);
            try{return app.Run(bar);}finally{handle.Unregister(null);}
        }catch(Exception ex){Note(ex.ToString());return 2;}
    }
}
