using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using static MapleBar.Ui;
using static MapleBar.MapleControls;

namespace MapleBar;

internal sealed class ThreadState
{
    public readonly List<Turn> Messages=[];
    public string Draft="",Attachment="",Label="";
    public string Goal="",GoalState="";
    public Proposal? Pending;
    public ToolTrace? PendingTrace,AttachedTrace;
    public List<Turn> Request(ToolSpec[] tools,int? automaticFrom=null,string? instructions=null){
        var request=new List<Turn>{new("system",instructions??DesktopTools.Instructions(tools,automaticFrom!=null))};
        // Only the current task can forward auto-approved results. Never pull
        // in a preview or an unrelated action from an earlier conversation.
        var recent=new List<Turn>();
        for(int i=Messages.Count-1;i>=0&&recent.Count<13;i--){
            var t=Messages[i];
            if(t.Include&&t.role is "user" or "assistant")recent.Add(t);
            else if(automaticFrom is int start&&i>=start&&t.Tool is {AutoApproved:true,Result:not null} trace)
                recent.Add(new Turn("user",trace.FollowUp()));
        }
        if(automaticFrom is int seed&&Messages.Count-seed>13&&Messages[seed].role=="user"&&!recent.Any(t=>ReferenceEquals(t,Messages[seed]))){
            if(recent.Count==13)recent.RemoveAt(12);
            recent.Add(Messages[seed]);
        }
        recent.Reverse();
        request.AddRange(recent.Select(t=>new Turn(t.role,t.content)));
        if(GoalState=="Active"&&request.Count>1)
            request.Insert(1,new Turn("user","Background goal for this chat (context only, no permission to take actions): "+Goal));
        return request;
    }
}
internal sealed class Chats
{
    readonly Dictionary<Provider,ThreadState> threads=[];
    internal IEnumerable<ThreadState> AllThreads=>threads.Values;
    public ThreadState For(Provider p){
        if(!threads.TryGetValue(p,out var thread))threads[p]=thread=new();
        return thread;
    }
    public void Wipe(Provider p)=>threads.Remove(p);
}

internal sealed partial class MapleDesk:Window
{
    internal Emblem PageKind {get;private set;}=Emblem.Assistant;
    readonly DockPanel layout=new(){Margin=new Thickness(15,12,15,13)};
    readonly StackPanel brand=Row(),chatActions=Row();
    readonly Image headerLogo;
    bool started;
    readonly Strip bar;
    readonly Paint p;
    readonly Options prefs;
    readonly Chats history;
    readonly CancellationTokenSource life=new();
    readonly Grid surface=new(),content=new();
    readonly StackPanel transcript=new();
    readonly ScrollViewer scroller;
    readonly TextBox input;
    readonly TextBlock panelTitle;
    const string InputHint="Ask Maple or type / for commands…";
    readonly TextBlock modelText,stateText,placeholder;
    readonly ChatIcon stateIcon;
    readonly Border providerArea,attachment,sendSurface;
    readonly Grid composer=new(){Margin=new Thickness(0,8,0,0)};
    readonly ThinkingBorder thinking;
    readonly Button send,yoloBadge;
    readonly DockPanel main=new();
    readonly Dictionary<Provider,Catalog> catalogs=[];
    Action? refreshModelList;
    readonly List<(TextBlock Label,string Id)> replyLabels=[];
    string ModelLabel(string id)=>catalogs.GetValueOrDefault(active)?.Label(id)??id;
    void RefreshModelLabels()
    {
        modelText.Text=ModelLabel(Model);
        modelText.ToolTip=modelText.Text;
        foreach(var (label,id) in replyLabels){
            label.Text=ModelLabel(id);
            label.ToolTip=label.Text;
        }
    }
    readonly bool preview;
    ToolSpec[] available=DesktopTools.Builtins;
    bool NativeNemotron=>NemotronSession.Applies(active,Model,ModelLabel(Model));
    ToolSpec[] tools{
        get=>NativeNemotron?[..available,CurrentWeather.Spec]:available;
        set{available=value;slashCatalog=null;if(slashBox!=null)ShowCommands(slashBox);}
    }
    Provider active;
    ThreadState Thread=>history.For(active);
    string Model=>prefs.Models.GetValueOrDefault(active,MapleLink.Default(active));
    CancellationTokenSource? running;
    int loading;
    bool customPage,dialog,ready;

    internal MapleDesk(Strip owner,Paint palette,Options settings,Chats chats,bool check=false)
    {
        bar=owner;p=palette;prefs=settings;history=chats;preview=check;
        headerLogo=SimpleRagLogo.Icon(p);
        active=Enum.IsDefined(prefs.LastProvider)?prefs.LastProvider:Provider.REACH;
        prefs.Models??=[];
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
        AllowsTransparency=true;Background=Brushes.Transparent;Title="Maple AI";
        // Only the standalone mouse-test window appears in the taskbar.
        // Real and test side panels must both stay inside the reserved area.
        SourceInitialized+=(_,_)=>{if(!ShowInTaskbar)ShellEdge.MarkToolWindow(this);};
        Width=PanelWidthFor(prefs.SidePanelWidth,SystemParameters.PrimaryScreenWidth-SideBar.ThicknessDip);
        Height=SystemParameters.WorkArea.Height;
        // The panel opens away from the launcher: right of a left rail, left of a right rail.
        Left=prefs.SidebarRight?owner.Left+owner.Width-Width-SideBar.ThicknessDip:owner.Left+SideBar.ThicknessDip;
        Top=owner.Top+owner.Height;
        var frame=Shell(p,layout);frame.CornerRadius=new CornerRadius(0);Content=Resizable(frame);
        panelTitle=Text("",p.Text,19,true);
        layout.SizeChanged+=(_,e)=>{
            if(!e.WidthChanged)return;
            bool narrow=e.NewSize.Width<350;
            panelTitle.Margin=new Thickness(narrow?8:22,0,0,0);
            panelTitle.FontSize=narrow?17:19;
        };
        var pin=IconButton(p,Lucide.Pin,"Keep open and reserve space beside apps",()=>{});
        var pinTile=(Border)pin.Content;
        var pinIcon=(ChatIcon)pinTile.Child;
        void ShowPin(){
            pinIcon.Set(prefs.Pinned?Lucide.PinOff:Lucide.Pin,p.Accent);
            pinTile.Background=prefs.Pinned?p.Hover:Brushes.Transparent;
            pin.ToolTip=prefs.Pinned?"Unpin panel":"Pin panel beside apps";
            System.Windows.Automation.AutomationProperties.SetHelpText(pin,(string)pin.ToolTip);
        }
        ShowPin();
        pin.Click+=(_,_)=>{
            prefs.Pinned=!prefs.Pinned;
            ShowPin();SavePrefs();bar.ReserveSide();
        };
        yoloBadge=Tap(p,"YOLO",()=>SetYolo(false),true,"Turn off YOLO and stop automatic actions",Lucide.Zap);
        yoloBadge.Height=27;
        yoloBadge.Visibility=prefs.YoloMode?Visibility.Visible:Visibility.Collapsed;
        chatActions.Children.Add(yoloBadge);
        chatActions.Children.Add(IconButton(p,Lucide.SquarePen,"New chat",NewChat));
        chatActions.Children.Add(IconButton(p,Lucide.Settings,"Maple AI settings",Connections));
        var heading=Line(brand,pin,chatActions,IconButton(p,Lucide.X,"Close",Close));
        heading.Margin=new Thickness(2,0,0,10);
        DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
        layout.Children.Add(surface);surface.Children.Add(main);
        var top=new StackPanel();
        providerArea=Frame(p,new Border(),3,true,12);
        top.Children.Add(providerArea);
        top.Children.Add(repairNotice);
        UpdateRustyNotice();
        modelText=Text("",p.Text,12,true);
        var picker=Ui.Button(p,Line(WithIcon(new ChatIcon(Lucide.Box,p.Soft,15),modelText),
            new ChatIcon(Lucide.ChevronDown,p.Soft,15)),"Choose model",Models,true);
        picker.Height=36;picker.Padding=new Thickness(8,3,6,3);
        stateText=Text("",p.Soft,10.5,true);
        stateIcon=new ChatIcon(Lucide.CircleCheck,p.Plot[2],13);
        var status=Line(picker,WithIcon(stateIcon,stateText,4),IconButton(p,Lucide.RefreshCw,"Refresh models",()=>LoadModels(true)));
        status.Margin=new Thickness(0,2,0,3);
        top.Children.Add(status);
        top.Children.Add(new Border{Height=1,Background=p.Stroke});
        top.Children.Add(chatBar);
        top.Children.Add(goalBar);
        DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);

        input=Field(p,"Message",true,11000);
        input.MinHeight=48;input.MaxHeight=142;
        input.FontSize=14;input.Padding=new Thickness(3,5,3,5);
        placeholder=Copy(InputHint,p.Soft,14);
        placeholder.Opacity=.82;placeholder.VerticalAlignment=VerticalAlignment.Top;
        placeholder.Margin=new Thickness(5,5,0,0);placeholder.IsHitTestVisible=false;
        var edit=new Grid();edit.Children.Add(placeholder);edit.Children.Add(input);
        input.TextChanged+=(_,_)=>{
            placeholder.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
            if(ready){
                Thread.Draft=input.Text;
                if(!customPage&&!dialog&&running==null)ShowCommands(input);
            }
        };
        input.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Enter&&!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)){
                e.Handled=true;if(running==null)Submit();
            }
        };
        attachment=new Border();
        send=Tap(p,"Send",Submit,true,icon:Lucide.ArrowUp);
        sendSurface=(Border)send.Content;
        var controls=Row();
        controls.Children.Add(Tap(p,"File",()=>Perform(new("pc_file",new())),false,"Attach a text file",Lucide.Paperclip));
        controls.Children.Add(Tap(p,"PC tools",Tools,false,"Review a computer action",Lucide.Wrench));
        controls.Children.Add(Tap(p,"Page",()=>Perform(new("vivaldi_read_page",new())),false,"Preview the active Vivaldi page",Lucide.PanelsTopLeft));
        controls.Children.Add(Tap(p,"Paste",()=>Perform(new("pc_clipboard",new())),false,"Review clipboard text",Lucide.ClipboardPaste));
        // Keep all four actions accessible when the composer gets narrow.
        foreach(Button button in controls.Children)CompactAction(button,composer);
        var box=Frame(p,Group(attachment,edit,Line(controls,send)),9,true,14);
        thinking=new ThinkingBorder(p,box.CornerRadius.TopLeft);
        composer.Children.Add(box);composer.Children.Add(thinking);
        DockPanel.SetDock(composer,Dock.Bottom);main.Children.Add(composer);
        scroller=Scroll(transcript);
        main.Children.Add(content);
        PreviewKeyDown+=(_,e)=>{
            if(PageKind==Emblem.Assistant&&CommandKey(e.Key,Keyboard.Modifiers)){e.Handled=true;return;}
            if(e.Key==Key.C&&Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&PageKind==Emblem.Assistant){
                CopyThread();e.Handled=true;return;
            }
            if(e.Key==Key.Escape){
                if(resizeGrip.IsDragging)resizeGrip.CancelDrag();
                else if(PageKind==Emblem.Calendar)Close();
                else if(customPage)Home();else if(running!=null)running.Cancel();else Close();
                e.Handled=true;
            }
        };
        Deactivated+=(_,_)=>{
            if(!preview&&!prefs.Pinned&&!dialog&&!customPage&&running==null&&Thread.Pending==null&&IsVisible)
                Dispatcher.BeginInvoke(()=>{if(IsVisible&&!IsActive&&!bar.UsingSide&&!dialog&&!prefs.Pinned&&running==null&&!customPage)Close();});
        };
        Closed+=(_,_)=>{resizePulse.Stop();life.Cancel();running?.Cancel();};
        Loaded+=(_,_)=>{
            if(preview)return;
            if(SystemParameters.ClientAreaAnimation){
                var slide=new TranslateTransform();
                surface.RenderTransform=slide;
                slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(prefs.SidebarRight?32:-32,0,TimeSpan.FromMilliseconds(165)){
                    EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                BeginAnimation(OpacityProperty,new DoubleAnimation(.3,1,TimeSpan.FromMilliseconds(135)));
            }
            FocusPage();
        };
        SelectProvider(active,false);
        SetPage(Emblem.Assistant);
    }
    internal void SetPage(Emblem kind,Snapshot? fixture=null)
    {
        CloseCommands();
        PageKind=kind;
        bool calendar=kind==Emblem.Calendar;
        Title=calendar?"Calendar":"Maple AI";
        brand.Children.Clear();
        brand.Children.Add(calendar?p.Badge(kind,28):headerLogo);
        panelTitle.Text=Title;
        brand.Children.Add(panelTitle);
        main.Visibility=chatActions.Visibility=calendar?Visibility.Collapsed:Visibility.Visible;
        if(surface.Children.Count>1)surface.Children.RemoveAt(1);
        if(calendar)surface.Children.Add(bar.SideCalendar(Height,fixture));
        if(IsLoaded&&!preview)FocusPage();
    }
    void FocusPage()
    {
        if(PageKind==Emblem.Calendar){
            surface.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            return;
        }
        if(!started){started=true;RefreshTools();LoadModels();}
        if(!customPage)input.Focus();
    }
    static ScrollViewer Scroll(UIElement child)=>new(){Content=child,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly};
    void SavePrefs(){
        if(preview)return;
        try{prefs.Save();}catch(Exception){State("Save failed",true);}
    }
    void State(string text,bool warning=false)
    {
        if(running!=null&&text is "Thinking" or "Replying" or "Continuing" or "Working")
            placeholder.Text=text+"…";
        stateText.Text=text;
        stateText.Foreground=warning?p.Plot[1]:text=="Ready"?p.Plot[2]:p.Soft;
        stateIcon.Set(warning?Lucide.CircleExclamationPoint:text switch{
            "Ready" or "Copied"=>Lucide.CircleCheck,"Review" or "Review on"=>Lucide.ShieldCheck,
            "Connecting" or "Loading" or "Working" or "Thinking" or "Replying" or "Continuing"=>Lucide.LoaderCircle,
            "YOLO on"=>Lucide.Zap,"Declined"=>Lucide.X,"Describe task"=>Lucide.SquarePen,
            _=>Lucide.CircleExclamationPoint
        },stateText.Foreground);
    }
    static Lucide ProviderIcon(Provider key)=>key switch{
        Provider.REACH=>Lucide.Orbit,Provider.Codex=>Lucide.SquareTerminal,
        Provider.Devin=>Lucide.Bot,_=>Lucide.MessagesSquare
    };
    void SelectProvider(Provider choice,bool load=true)
    {
        if(running!=null)return;
        active=choice; prefs.LastProvider=choice;
        var row=new UniformGrid{Columns=4};
        foreach(var key in Enum.GetValues<Provider>()){
            var text=IconLabel(ProviderIcon(key),key.ToString(),active==key?p.PrimaryText:p.Soft);
            var panel=new Border{Child=text,Background=active==key?p.PrimaryFill:Brushes.Transparent,CornerRadius=new CornerRadius(8),Height=32};
            var b=Ui.Button(p,panel,key.ToString(),()=>SelectProvider(key),true);
            b.Height=34;b.Padding=new Thickness(1);
            row.Children.Add(b);
        }
        providerArea.Child=row;
        modelText.Text=ModelLabel(Model);modelText.ToolTip=modelText.Text;
        ready=false;input.Text=Thread.Draft;input.CaretIndex=input.Text.Length;ready=true;
        bool missing=active==Provider.Cohere&&!MapleLink.HasCohere;
        State(missing?"Add key":preview?"Ready":"Connecting",missing);
        Home();
        if(load){SavePrefs();LoadModels();}
    }
    void ContentView(UIElement view,bool custom=false)
    {
        CloseCommands();
        refreshMode=null;refreshModelList=null;
        customPage=custom;
        UpdateGoal();
        ChatBar();
        composer.Visibility=custom?Visibility.Collapsed:Visibility.Visible;
        content.Children.Clear();content.Children.Add(view);
    }
    void Home()
    {
        replyLabels.Clear();
        transcript.Children.Clear();
        foreach(var turn in Thread.Messages){
            if(turn.Tool==null)Bubble(turn);
            else if(turn.Tool!=Thread.PendingTrace)ToolCard(turn.Tool);
        }
        if(Thread.Pending!=null)Review(Thread.Pending);
        UpdateAttachment();
        if(Thread.Messages.Count==0&&Thread.Pending==null)ContentView(Welcome());
        else{ContentView(scroller);scroller.ScrollToEnd();}
        input.Focus();
    }
    void NewChat()
    {
        if(running!=null||!CanDiscardEditor())return;
        history.Wipe(active);input.Clear();Home();
    }
}
