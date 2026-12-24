using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.IO;

namespace MapleBar;

internal static class DeskProbe
{
    internal static async Task<int> Browser(){
        Vivaldi.Wake();
        await Task.Delay(1600);
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(21));
        try{
            var result=await MapleLink.Call("vivaldi_list_tabs",new(),timeout.Token);
            bool available=JsonNode.Parse(result)?["tabs"] is JsonArray;
            Console.WriteLine("Vivaldi tab list live="+available);return available?0:1;
        }catch(Exception e){Console.WriteLine(MapleLink.Problem(e));return 1;}
    }
    public static void Click(DependencyObject view,string label){
        var button=Strip.Descendants(view).OfType<Button>()
            .First(b=>AutomationProperties.GetName(b)==label);
        if(!button.IsEnabled)throw new InvalidOperationException();
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    public static async Task Until(Func<bool> ready,int seconds=12){
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while(!ready()){
            if(timer.Elapsed.TotalSeconds>seconds)throw new TimeoutException();
            await Task.Delay(40);
        }
    }
    // Explicit, read-only probes. Send only fixed synthetic text to the models.
    internal static async Task<int> Usage(){
        int errors=0;
        foreach(var provider in Enum.GetValues<Provider>()){
            if(provider==Provider.Cohere&&!MapleLink.HasCohere){Console.WriteLine("Cohere skipped, no key configured.");continue;}
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var model=MapleLink.Default(provider);
            List<Turn> messages=[new("user","Reply only with the single word Maple. Do not use tools.")];
            var stats=new ReplyInfo(provider,model,messages,0);
            try{
                await MapleLink.Chat(provider,model,messages,_=>{},timeout.Token,stats);
                stats.End("Complete");
                if(stats.Characters==0||stats.FirstMs==null||stats.OutputCount==0||
                    (stats.GenerationRate!=null||stats.TextRate!=null)&&stats.TokensPerSecond==null)errors++;
                Console.WriteLine($"{provider} via {stats.Route} {stats.TokenPair} {stats.Speed} {stats.Duration} first {stats.FirstMs}ms / {stats.Events} events, usage fields {string.Join(",",stats.Counters.Keys)}, context={stats.ContextUsed.HasValue}, finish={stats.Finish!=null}, id={stats.Id!=null}, model={stats.Model!=null}, gen={stats.GenerationRate} source={stats.CountSource}");
            }catch(Exception e){errors++;Console.WriteLine(provider+" "+MapleLink.Problem(e));}
        }
        return errors==0?0:1;
    }
    internal static async Task<int> Live()
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var token=deadline.Token;int errors=0;
        var tools=await DesktopTools.Catalog(token);
        Console.WriteLine($"Actions {tools.Length}, local {tools.Count(t=>t.Local)}");
        if(!tools.Any(t=>t.Name=="vivaldi_create_event"))errors++;
        string info=await MapleLink.Call("vivaldi_calendar_status",new JsonObject(),token);
        bool ready=JsonNode.Parse(info)?["grant_saved"]?.GetValue<bool>()==true;
        string found=await MapleLink.Call("vivaldi_search_events",new JsonObject{
            ["calendar"]="primary",["query"]="MaplePermissionProbeNoMatch",["limit"]=1,
            ["since"]=DateTimeOffset.Now.ToString("O"),["until"]=DateTimeOffset.Now.AddHours(3).ToString("O")
        },token);
        bool live=JsonNode.Parse(found)?["events"] is JsonArray;
        if(!ready||!live)errors++;
        Console.WriteLine($"Google primary authorized={ready} read={live}");
        foreach(var p in Enum.GetValues<Provider>()){
            if(p==Provider.Cohere&&!MapleLink.HasCohere){Console.WriteLine("Cohere setup required. Live request skipped.");continue;}
            try{
                var cat=await MapleLink.Models(p,token);
                var model=MapleLink.Default(p);
                bool available=cat.Models.Contains(model);
                var reply=new StringBuilder();
                await MapleLink.Chat(p,model,[new("system",DesktopTools.Instructions(tools)),new("user",
                    "This is a tool formatting check. Propose pc_status with empty arguments using your action block. Only propose, no execution.")],
                    s=>reply.Append(s),token);
                var parsed=Proposal.Parse(reply.ToString(),tools);
                bool good=parsed.Action?.Name=="pc_status"&&parsed.Action.Args.Count==0;
                Console.WriteLine($"{p} catalog={cat.Models.Length} default={available} chars={reply.Length} reviewableProposal={good}");
                if(!good||!available){
                    errors++;
                    Console.WriteLine($"Tilde format={reply.ToString().Contains("~~~")} backticks={reply.ToString().Contains("\x60\x60\x60")} specified pc_status={reply.ToString().Contains("pc_status")}");
                }
            }catch(Exception e){errors++;Console.WriteLine(p+" "+MapleLink.Problem(e));}
        }
        return errors==0?0:1;
    }
}

internal sealed partial class Strip
{
    // Optional interactive test for mouse capture at a real window boundary.
    // No desktop reservation, preference writes, live chats or tool requests.
    internal void ProbeResizeWindow()
    {
        var panel=new MapleDesk(this,paint,new Options{SidePanelWidth=620},new Chats(),true){
            Title="Maple resize preview",ShowInTaskbar=true,Height=680,
            WindowStartupLocation=WindowStartupLocation.CenterScreen
        };
        ((Grid)panel.Content).Children[0].IsHitTestVisible=false;
        panel.SizeChanged+=(_,e)=>Console.WriteLine($"Preview width {e.NewSize.Width}");
        Application.Current.MainWindow=panel;
        Application.Current.ShutdownMode=ShutdownMode.OnMainWindowClose;
        Application.Current.Run(panel);
        sensors.Dispose();
    }

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(nint hwnd,out ShellEdge.Box rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern uint RegisterWindowMessage(string message);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint SendMessage(nint hwnd,uint message,nint w,nint l);

    // An opt-in desktop test. Exercise the real Pin button with a temporary
    // appbar and a preview assistant. No model calls or preference writes.
    internal void ProbePin(bool right=false)
    {
        var baseline=ShellEdge.Primary().Work;
        Opacity=0;ShowActivated=false;IsHitTestVisible=false;
        if(right)options.SidebarRight=true;
        Loaded+=async (_,_)=>{
            bool passed=true;
            try{
                // When the main app isn't running, reproduce its top edge too.
                if(baseline.T==0)edge=new ShellEdge(this);
                side=new SideBar(paint,true,_=>{},right){Owner=this,ShowActivated=false,IsHitTestVisible=false,Opacity=0};
                side.Show();
                await Task.Delay(300);
                bool overlay=edge?.RustyFiles==true&&Environment.GetEnvironmentVariable("RUSTYFILES_SET_WORKAREA")?.Trim()!="0";
                Console.WriteLine($"Dock mode {edge?.DockMode}, expecting {(overlay?"overlay":"reservation")}, sidebar {(right?"right":"left")}");
                void Open(){
                    assistant=new MapleDesk(this,paint,options,chats,true){
                        Owner=this,ShowActivated=false,IsHitTestVisible=false,Opacity=0};
                    assistant.Closed+=PanelClosed;
                    FitPanel();
                    ReserveSide();
                    assistant.Show();
                }
                async Task Check(string name,int expected){
                    await Task.Delay(500);
                    var rail=side.Bounds!.Value;
                    var work=ShellEdge.Primary().Work;
                    bool read=GetWindowRect(new WindowInteropHelper(assistant!).Handle,out var panel);
                    double scale=ShellEdge.GetDpiForSystem()/96d;
                    int width=(int)Math.Round(MapleDesk.PanelWidthFor(expected,(right?(rail.L-baseline.L):(baseline.R-rail.R))/scale)*scale);
                    // The panel opens away from the rail: the opposite edge of the panel touches the rail.
                    bool ok=read&&panel.T==rail.T&&panel.B==rail.B&&Math.Abs(panel.Width-width)<=1
                        &&(right?panel.R==rail.L:panel.L==rail.R)
                        &&rail.T==(overlay?edge!.Bounds.B:work.T)&&rail.B==work.B
                        &&(right?rail.R==baseline.R:rail.L==baseline.L)
                        &&rail.Width==(edge?.Bounds.Height??(int)Math.Round(Height*ShellEdge.GetDpiForSystem()/96d))
                        &&(overlay?work.Equals(baseline):(right?Math.Abs(work.R-(options.Pinned?panel.L:rail.L))<=1&&work.L==baseline.L
                            :Math.Abs(work.L-(options.Pinned?panel.R:rail.R))<=1&&work.R==baseline.R));
                    Console.WriteLine($"{(ok?"PASS":"FAIL")} {name} rail {rail} panel {panel} work {work}");
                    passed&=ok;
                }
                void Toggle()=>DeskProbe.Click((FrameworkElement)assistant!.Content,"Keep open and reserve space beside apps");
                void RefreshTaskbar(){
                    // Replay a duplicate shell notification on the test rail only.
                    uint message=RegisterWindowMessage("TaskbarCreated");
                    if(message==0)throw new InvalidOperationException("Missing taskbar message");
                    SendMessage(new WindowInteropHelper(side).Handle,message,0,0);
                }
                async Task CheckClosed(string name){
                    await Task.Delay(500);
                    var rail=side.Bounds!.Value;
                    var work=ShellEdge.Primary().Work;
                    bool ok=assistant==null&&(overlay?work.Equals(baseline):(right?work.L==baseline.L&&work.R==rail.L
                        :work.L==rail.R&&work.R==baseline.R));
                    Console.WriteLine($"{(ok?"PASS":"FAIL")} {name} rail {rail} work {work}");
                    passed&=ok;
                }
                Open();
                await Check("initial",426);
                assistant!.ProbeDrag(512);
                await Check("unpinned resize",512);
                Toggle();await Check("pinned AI",512);
                assistant.Left+=30;
                assistant.Top+=20;
                assistant.Height-=40;
                assistant.Connections();
                assistant.UpdateLayout();
                DeskProbe.Click((FrameworkElement)assistant.Content,"Refit Maple");
                await Check("refit displaced pinned panel",512);
                DeskProbe.Click((FrameworkElement)assistant.Content,"Back");
                assistant.ProbeDrag(660,hold:true);
                await Check("during pinned resize",660);
                assistant.ProbeEnd(true);
                await Check("cancel restores old reservation",512);
                assistant.ProbeDrag(604);
                await Check("pinned AI resize",604);
                assistant!.SetPage(Emblem.Calendar,new Snapshot([]));
                await Check("pinned calendar",604);
                assistant.ProbeDrag(300);
                await Check("narrow calendar",360);
                Toggle();await Check("unpinned calendar",360);
                assistant.ProbeDrag(590);
                Toggle();await Check("repinned calendar",590);
                RefreshTaskbar();
                await Check("taskbar refresh while pinned",590);
                assistant.ProbeDrag(540,hold:true);
                assistant!.Close();
                await CheckClosed("closed pinned calendar mid-drag after taskbar refresh");
                Open();await Check("reopened pinned",590);
                RefreshTaskbar();
                assistant!.ProbeReset();
                await Check("reset pinned",426);
                Toggle();await Check("unpinned AI",426);
                assistant!.Close();
                await CheckClosed("closed unpinned AI");
            }catch(Exception e){
                Console.Error.WriteLine(e);passed=false;
            }finally{
                assistant?.Close();
                side?.Close();
                edge?.Dispose();
                await Task.Delay(300);
                var after=ShellEdge.Primary().Work;
                Console.WriteLine($"Work area {baseline} restored {after}");
                Environment.ExitCode=passed&&after.Equals(baseline)?0:1;
                sensors.Dispose();Close();
            }
        };
        Application.Current.Run(this);
    }

    // Exercise the real WPF handlers without registering another appbar, opening
    // the user's files, creating a Google entry or saving window preferences.
    internal void ProbeWindow()
    {
        Opacity=0;IsHitTestVisible=false;Left=-30000;Top=-30000;
        Width=426;Height=890;
        Loaded+=async (_,_)=>{
            var temp=Directory.CreateTempSubdirectory("MapleForm-");
            try{
                var local=new Notebook(temp.FullName);
                var draft=new Entry("Maple calendar fixture","Only in test",DateTime.Today.AddHours(13),DateTime.Today.AddHours(14));
                bool eventChecked=false;
                foreach(var page in new[]{Page.Notes,Page.Events}){
                    var form=new QuickEntry(paint,page,null,draft,local,(item,allow,token)=>
                        Organizer.AddEvent(item,allow,token,(name,body,_)=>{
                            eventChecked=name=="vivaldi_create_event"&&body["calendar"]?.ToString()=="primary"&&item==draft;
                            return Task.FromResult("""{"created":true,"success":true,"event":{"event_id":"mock"}}""");
                        }));
                    var view=(FrameworkElement)form.Content;form.Content=null;Content=view;
                    await Dispatcher.InvokeAsync(UpdateLayout);
                    DeskProbe.Click(view,page==Page.Notes?"Save note":"Save to Google");
                    await DeskProbe.Until(()=>form.Saved!=null);
                }
                if(!eventChecked||local.Read().Single().Title!=draft.Title)throw new InvalidOperationException();
                Console.WriteLine("WPF note save/reopen and simulated Google submit passed.");
                history.Append(await Task.Run(sensors.Read));
                var desk=new MapleDesk(this,paint,new Options(),new Chats());
                await desk.TestWorkflow(this);
                desk.Close();
                Environment.ExitCode=0;
            }catch(Exception e){
                Console.WriteLine("Panel failed "+e.GetType().Name);
                Environment.ExitCode=1;
            }finally{
                sensors.Dispose();File.Delete(Path.Combine(temp.FullName,"notebook.dpapi"));temp.Delete();Close();
            }
        };
        Application.Current.Run(this);
    }
}
internal sealed partial class MapleDesk
{
    internal void ProbeDrag(int target,bool hold=false){
        if(prefs.SidebarRight){
            // On a right rail width = start + (grabX - x). Pick x so a drag
            // from the current width lands on the requested target.
            BeginResize(Width-4);
            ResizeTo(Width-4+(Width-target));
        }else{
            BeginResize(Width-4);
            ResizeTo(target-4);
        }
        if(!hold)ProbeEnd(false);
    }
    internal void ProbeEnd(bool cancel)=>EndResize(cancel);
    internal void ProbeReset()=>CommitWidth(DefaultPanelWidth);

    internal async Task TestWorkflow(Window host)
    {
        var tree=(FrameworkElement)Content;Content=null;host.Content=tree;
        await Dispatcher.InvokeAsync(host.UpdateLayout);
        RefreshTools();
        await DeskProbe.Until(()=>tools.Length>DesktopTools.Builtins.Length);
        input.Text="Propose pc_status with no arguments using your tool block, without running it. This is a format test.";
        DeskProbe.Click(tree,"Send");
        await DeskProbe.Until(()=>running==null,110);
        host.UpdateLayout();
        if(Thread.Pending?.Name!="pc_status")throw new InvalidDataException();
        Console.WriteLine("Live REACH proposal waiting for review.");
        DeskProbe.Click(tree,"Run on PC");
        await DeskProbe.Until(()=>customPage&&running==null);
        host.UpdateLayout();
        if(Thread.Attachment!="")throw new InvalidOperationException();
        DeskProbe.Click(tree,"Attach to message");
        if(!Thread.Attachment.Contains("VRAM")||Thread.Messages.Count!=3||
            Thread.Messages[1].Reply is not {FirstMs:not null,Characters:>0}||Thread.AttachedTrace?.Status!="Completed"||
            Thread.Request(tools).Count!=3)throw new InvalidOperationException();
        Console.WriteLine("PC status action ran only after approval. Local preview attached, no follow-up sent.");
    }
}
