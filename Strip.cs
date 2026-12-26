using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class Strip : Window
{
    internal const string PaletteUrl="x-cmdpal://commands/com.microsoft.cmdpal.builtin.core/com.microsoft.cmdpal.home";
    internal const string PackagesUrl="x-cmdpal://commands/WinGet/com.microsoft.cmdpal.winget";
    internal const string NotificationUrl="ms-actioncenter:";
    readonly bool check;
    readonly Options options;
    internal DiscordLink Discord {get;}
    Paint paint;
    readonly DispatcherTimer tick=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly Grid root=new(){ClipToBounds=true,UseLayoutRounding=true,SnapsToDevicePixels=true};
    readonly List<Button> buttons=[];
    readonly List<Graph> graphs=[];
    readonly Dictionary<Channel,TextBlock> values=[];
    TextBlock clock=null!;
    LauncherArt.Badge calendarBadge=null!;
    long lastClockTick=-1;
    string clockFormat="";
    Panorama horizon=null!;
    StackPanel start=null!,middle=null!,end=null!;
    readonly History history=new();
    readonly Metrics sensors=new();
    ShellEdge? edge;
    SideBar? side;
    MapleDesk? assistant;
    readonly Chats chats=new();
    bool sampling,closing;
    int mode=-1,samples;
    internal Strip(Options settings,bool check)
    {
        this.check=check; options=settings;paint=new(settings.Theme);
        Discord=new(settings);
        Title="Maple Bar";ShowInTaskbar=false;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        ShowActivated=false;Topmost=!check;
        Left=0;Top=0;Height=ShellEdge.ThicknessDip;Width=SystemParameters.PrimaryScreenWidth;
        Background=paint.Panel;Content=root;
        TextOptions.SetTextFormattingMode(root,TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(root,TextRenderingMode.ClearType);
        if(!check){
            SourceInitialized+=(_,_)=>{
                edge=new ShellEdge(this,Jump);
                // Only the strip listens. The rail receives the same shell broadcast.
                edge.TaskbarCreated+=()=>TaskbarSync.Request(options.Theme);
                edge.ZOrderChanged+=behind=>ShellEdge.SyncWindowZOrder(assistant,behind,force:true);
            };
            Loaded+=(_,_)=>{Rebuild(ActualWidth);UpdateLayout();SampleOnce();tick.Start();TaskbarSync.Request(options.Theme);};
            Loaded+=(_,_)=>{
                if(Program.ProofFolder!=null||!options.Pinned||side==null)return;
                // A pinned panel also owns space when RustyFiles runs beside Explorer.
                if(edge!.Waiting)edge.Attached+=RestorePinned;
                else RestorePinned();
            };
            Loaded+=(_,_)=>Discord.Sync();
            Loaded+=(_,_)=>{if(Program.ProofFolder==null)MonitorRustyFiles();};
            SizeChanged+=(_,e)=>{if(IsLoaded && e.WidthChanged){CloseMenu();Rebuild(e.NewSize.Width);}};
            tick.Tick+=(_,_)=>{SetClock();SampleOnce();SyncZOrder();};
            PreviewKeyDown+=Keys;
            MouseRightButtonUp+=(_,e)=>{e.Handled=true;ShowMenu("Maple",buttons[0]);};
            Closing+=(_,e)=>{
                if(!MapleDesk.CanQuitEditor(chats.AllThreads)){e.Cancel=true;return;}
                closing=true;Discord.Stop();tick.Stop();CloseMenu();assistant?.Close();side?.Close();edge?.Dispose();
            };
            Closed+=(_,_)=>{if(!sampling)sensors.Dispose();Program.Note("Exited and released desktop edges.");};
        }
    }
    void Jump()
    {
        if(closing||buttons.Count==0)return;
        Activate();
        int index=buttons.FindIndex(b=>b.IsKeyboardFocusWithin);
        buttons[(index+1)%buttons.Count].Focus();
    }
    void Keys(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Down&&side!=null&&menu==null){side.FocusFirst();e.Handled=true;return;}
        if(e.Key==Key.Escape){CloseMenu();Keyboard.ClearFocus();e.Handled=true;return;}
        if((e.Key!=Key.Left && e.Key!=Key.Right)||buttons.Count==0)return;
        int index=buttons.FindIndex(b=>b.IsKeyboardFocusWithin);
        buttons[(index+(e.Key==Key.Left?-1:1)+buttons.Count)%buttons.Count].Focus();
        e.Handled=true;
    }
    async void SampleOnce()
    {
        if(sampling||closing)return;
        sampling=true;
        try{
            var s=await Task.Run(sensors.Read);
            if(closing)return;
            history.Append(s);UpdateNumbers();
            if(++samples is 4 or 65){
                UpdateLayout();
                SaveReport();
            }
        }catch(Exception e){if(samples++<6) Program.Note("Sampler "+e.Message);}
        finally{sampling=false;if(closing)sensors.Dispose();}
    }
    void SetClock()
    {
        var now=DateTime.Now;
        long key=now.Ticks/(options.Seconds?TimeSpan.TicksPerSecond:TimeSpan.TicksPerMinute);
        if(key==lastClockTick)return;
        lastClockTick=key;
        clock.Text=now.ToString(clockFormat,CultureInfo.InvariantCulture);
        calendarBadge.Refresh();
        side?.RefreshDay();
    }
    void UpdateNumbers()
    {
        foreach(var (key,val) in values){
            double n=history[key,0];
            string next=key<Channel.Download?Paint.Percent(n):Paint.Speed(n,options.Bits);
            if(val.Text!=next)val.Text=next;
        }
        foreach(var g in graphs)g.InvalidateVisual();
        updateFlyout?.Invoke();
    }
    void SaveReport()
    {
        var s=history.Latest;var bounds=edge!.Bounds; var display=ShellEdge.Primary();
        Program.Note($"Ready pid {Environment.ProcessId} bar {bounds} screen {display.Screen} work {display.Work} hotkey {edge.HasHotkey} controls {buttons.Count} gaps {horizon.MidLeft-horizon.LeftEnd:F0}/{horizon.RightStart-horizon.MidRight:F0} " +
            $"CPU {s.Cpu:F1} RAM {s.Ram:F1} GPU {s.Gpu:F1} Disk {s.Disk:F1} Up {s.Up:F0} Down {s.Down:F0}");
        if(side!=null)Program.Note($"Sidebar {side.Bounds} theme {paint.Name} mode {edge.DockMode} panel {assistant?.ActualWidth??0}");
        if(assistant?.IsVisible==true)Program.Note($"Panel bounds {ShellEdge.WindowBounds(new WindowInteropHelper(assistant).Handle)}");
        if(Program.ProofFolder!=null){
            Verify.Export(root,Path.Combine(Program.ProofFolder,$"live-{samples}.png"));
            if(side!=null)Verify.Export(side.Face,Path.Combine(Program.ProofFolder,$"rail-{samples}.png"));
        }
    }
    void Rebuild(double width)
    {
        bool restore=assistant!=null&&options.Sidebar&&!paint.Matches(options);
        var previous=assistant?.PageKind;
        if(!options.Sidebar||restore)assistant?.Close();
        if(restore&&previous.HasValue)Dispatcher.BeginInvoke(()=>{if(!closing&&assistant==null)OpenSide(previous.Value,activate:false);});
        mode=width>=1800?4:width>=1500?3:width>=1230?2:width>=980?1:0;
        if(!paint.Matches(options))paint=new Paint(options.Theme);
        if(!check)BuildSide(restore);
        Background=paint.Panel;
        root.Children.Clear();buttons.Clear();values.Clear();graphs.Clear();
        horizon=new Panorama(paint){IsHitTestVisible=false};
        root.Children.Add(horizon);
        StackPanel Group(HorizontalAlignment alignment){
            var panel=Row();panel.HorizontalAlignment=alignment;
            panel.Margin=new Thickness(mode>=2?9:3,0,mode>=2?9:3,0);
            root.Children.Add(panel);panel.SizeChanged+=(_,_)=>Gaps();
            return panel;
        }
        start=Group(HorizontalAlignment.Left);
        middle=Group(HorizontalAlignment.Center);
        end=Group(HorizontalAlignment.Right);
        void Divider(StackPanel parent){
            if(mode<1)return;
            parent.Children.Add(new Border{Width=1,Height=12,Background=paint.Stroke,Margin=new Thickness(mode>=3?5:2,0,mode>=3?5:2,0)});
        }
        void Launcher(Emblem kind,string name,string? url=null)=>
            Pin(start,paint.Badge(kind,mode>0?20:18),name,url);
        Launcher(Emblem.Maple,"Maple");
        Divider(start);
        Launcher(Emblem.Palette,"Command Palette",PaletteUrl);
        Launcher(Emblem.Packages,"WinGet packages",PackagesUrl);
        Launcher(Emblem.Apps,"Apps");
        Divider(start);
        Launcher(Emblem.Notes,"Vivaldi Notes");
        Launcher(Emblem.Tasks,"Vivaldi Tasks");
        foreach(Channel c in new[]{Channel.CPU,Channel.RAM,Channel.GPU})Metric(middle,c);
        if(mode>=4){Divider(middle);Metric(middle,Channel.Disk);}
        if(mode<4 && mode>=2)Metric(end,Channel.Disk);
        if(mode>=1){
            Metric(end,Channel.Upload);Metric(end,Channel.Download);Divider(end);
        }
        Pin(end,Icon("Bell",paint.Text),"Notification center",NotificationUrl);
        var time=Row();
        calendarBadge=paint.Badge(Emblem.Calendar,18);
        calendarBadge.Margin=new Thickness(0,0,6,0);
        if(mode>=1)time.Children.Add(calendarBadge);
        clockFormat=(mode>=2&&options.ShowDate?"ddd d MMM   ":"")+(options.Clock24?"HH:mm":"h:mm")+(options.Seconds?":ss":"")+(options.Clock24?"":" tt");
        lastClockTick=-1;
        clock=Text("",paint.Text,12,true);
        time.Children.Add(clock);
        Pin(end,time,"Calendar");
        // Keep the same controls reachable on narrower displays without overlapping the clock.
        SetClock();UpdateNumbers();
        root.SizeChanged-=Layout;root.SizeChanged+=Layout;
        Gaps();
    }
    void Layout(object sender,SizeChangedEventArgs e)=>Gaps();
    void Gaps()
    {
        double width=root.ActualWidth;
        horizon.LeftEnd=start.ActualWidth+start.Margin.Left;
        horizon.RightStart=width-end.ActualWidth-end.Margin.Right;
        // Center on the display while it fits. On smaller screens borrow space
        // from the left valley before the clock can touch the system meters.
        double ideal=(width-middle.ActualWidth)/2;
        double remaining=horizon.RightStart-horizon.LeftEnd-middle.ActualWidth;
        double clear=Math.Clamp(remaining/2,0,130);
        double lo=horizon.LeftEnd+clear;
        double hi=horizon.RightStart-middle.ActualWidth-clear;
        int shift=(int)Math.Round(Math.Clamp(ideal,lo,Math.Max(lo,hi))-ideal);
        middle.RenderTransform=new TranslateTransform(shift,0);
        horizon.MidLeft=ideal+shift;
        horizon.MidRight=width-ideal+shift;
        if(!options.Artwork){horizon.LeftEnd=horizon.MidLeft;horizon.RightStart=horizon.MidRight;}
        horizon.InvalidateVisual();
    }
    void Metric(StackPanel parent,Channel c)
    {
        var row=Row();
        bool traffic=c>=Channel.Download;
        var accent=paint.Plot[(int)c];
        row.Children.Add(Icon(c.ToString(),traffic?accent:paint.Soft,mode>0?15:13));
        if(mode>=2&&!traffic){
            var k=Text(c.ToString().ToUpperInvariant(),paint.Soft,10.5,true);
            k.Margin=new Thickness(5,0,0,0);row.Children.Add(k);
        }
        bool plot=options.Graphs&&(traffic?mode>=4:mode>=2 && (c!=Channel.Disk||mode>=3));
        if(plot){
            var g=new Graph(history,c,paint){Width=mode>=4?58:34,Height=15,Margin=new Thickness(7,0,3,0)};
            row.Children.Add(g);graphs.Add(g);
        }
        var val=Text("—",paint.Text,mode==0?11:12,true);
        val.TextAlignment=TextAlignment.Right;
        val.Width=traffic?76:mode==0?29:32;
        val.Margin=new Thickness(3,0,0,0);
        values[c]=val;row.Children.Add(val);
        Pin(parent,row,c.ToString());
    }
    void Pin(StackPanel parent,FrameworkElement content,string name,string? url=null)
    {
        Button? b=null;
        b=Ui.Button(paint,content,name,()=>{
            if(url!=null){CloseMenu();Program.Open(url);}
            else ShowMenu(name,b!);
        });
        double padding=mode>=4?10:mode>=2?7:mode>=1?5:3;
        if(parent==start)padding=mode>=2?7:mode>=1?4:3;
        b.Padding=new Thickness(padding,0,padding,0);
        buttons.Add(b);parent.Children.Add(b);
    }
    internal bool UsingSide=>side?.IsActive==true||side?.IsMouseOver==true||editor!=null;
    internal void RestorePinned()
    {
        if(options.Pinned&&assistant==null)OpenSide(Emblem.Assistant,activate:false);
    }
    internal void SyncZOrder(bool force=false)
    {
        if(closing||check)return;
        edge?.EnsureZOrder(force);
        side?.EnsureZOrder(force);
        if(assistant!=null)ShellEdge.SyncWindowZOrder(assistant,edge?.Behind==true,force);
    }
    internal void ReserveSide()=>side?.Reserve(assistant!=null&&options.Pinned?(int)Math.Round(assistant.Width):0);
    void BuildSide(bool replacingPanel=false)
    {
        if(!options.Sidebar){side?.Close();side=null;return;}
        if(side!=null&&side.Right!=options.SidebarRight){
            // Moving the rail to the other edge is a restart of the edge window.
            side.Close();side=null;
        }
        if(side!=null){
            side.StyleBar(paint,options.Artwork);
            side.Select(assistant?.PageKind);
            assistant?.SyncResizeEdge(options.SidebarRight);
            FitPanel();
            // The old panel has just closed. Keep its reservation until OpenSide replaces it.
            if(!replacingPanel)ReserveSide();
            return;
        }
        side=new SideBar(paint,options.Artwork,kind=>OpenSide(kind),options.SidebarRight){Owner=this};
        side.SizeChanged+=(_,_)=>FitPanel();
        side.LocationChanged+=(_,_)=>FitPanel();
        side.DpiChanged+=(_,_)=>Dispatcher.BeginInvoke(FitPanel);
        side.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){assistant?.Close();Jump();e.Handled=true;}
        };
        side.Show();
        assistant?.SyncResizeEdge(options.SidebarRight);
        FitPanel();
        ReserveSide();
    }
    internal void Refit()
    {
        if(closing)return;
        // The sidebar measures from the work area below the top bar.
        edge?.Refit();
        side?.Refit();
        FitPanel();
        SyncZOrder(force:true);
    }
    internal ShellEdge.Box? PanelFrameFor(int widthDip)
    {
        if(side?.Bounds is not { } rail||rail.Height<=0)return null;
        double scale=VisualTreeHelper.GetDpi(side).DpiScaleX;
        int widthPx=(int)Math.Round(widthDip*scale);
        int left=side.Right?rail.L-widthPx:rail.R;
        return new ShellEdge.Box{L=left,T=rail.T,R=left+widthPx,B=rail.B};
    }
    internal void FitPanel()
    {
        if(side==null||assistant==null||side.ActualHeight<1)return;
        // Work includes our own reservation. Measuring from the physical rail
        // instead keeps pinning or resizing from shrinking the limit.
        bool right=side.Right;
        if(side.Bounds is { } rail){
            var work=ShellEdge.Primary().Work;
            double available=(right?rail.L-work.L:work.R-rail.R)/VisualTreeHelper.GetDpi(side).DpiScaleX;
            assistant.FitWidth(available);
        }
        AnchorPanel();
    }
    // Keep the panel flush against the rail after a width change without
    // re-fitting the width the user just chose.
    internal void AnchorPanel()
    {
        if(side==null||assistant==null)return;
        bool right=side.Right;
        assistant.Left=right?side.Left-assistant.Width:side.Left+side.ActualWidth;
        assistant.Top=side.Top;
        assistant.Height=side.ActualHeight;
    }
    void PanelClosed(object? sender,EventArgs e)
    {
        assistant=null;
        side?.Select(null);
        // A theme change replaces the panel in the same reserved space.
        if(!closing&&paint.Matches(options))ReserveSide();
    }
    void OpenSide(Emblem kind,bool refresh=false,bool activate=true)
    {
        if(side==null||closing)return;
        CloseMenu();
        if(kind==Emblem.Notes){Compose(Page.Notes,fromSide:true);return;}
        if(!refresh&&assistant?.PageKind==kind){assistant.Close();return;}
        if(assistant==null){
            assistant=new MapleDesk(this,paint,options,chats){Owner=this,Topmost=true,ShowActivated=activate};
            assistant.Closed+=PanelClosed;
        }
        FitPanel();
        assistant.SetPage(kind);
        side.Select(kind);
        ReserveSide();
        if(!assistant.IsVisible)assistant.Show();
        else assistant.Activate();
    }
}
