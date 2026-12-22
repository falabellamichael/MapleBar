using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static MapleBar.MapleControls;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed class ValleyArt(Paint p):FrameworkElement
{
    // Scale the original vector scene uniformly as the panel moves. Keeping
    // its drawing surface fixed also avoids rebuilding it on every mouse move.
    internal static Viewbox Banner(Paint paint,double maxHeight)=>new(){
        Child=new ValleyArt(paint){Width=390,Height=126},MaxHeight=maxHeight,Stretch=Stretch.Uniform
    };
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<1||h<1)return;
        if(p.Scenic){new DrinkArt(p).Banner(dc,w,h);return;}
        if(p.Tokyo){TokyoArt.District(dc,w,h);return;}
        if(p.Sakura){new SakuraArt(p).Lake(dc,w,h);return;}
        bool night=p.Night;
        var cut=new RectangleGeometry(new Rect(0,0,w,h),13,13);
        dc.PushClip(cut);
        dc.DrawGeometry(night?Paint.Blend(90,"#301E32","#914755","#FB985F"):Paint.Blend(90,"#FFD5AA","#FFE8BE","#FFAD6E"),null,cut);
        dc.PushTransform(new ScaleTransform(w/390,h/126));
        var sun=new Point(257,53);
        foreach(int r in new[]{53,39,24})dc.DrawEllipse(Paint.Ink(r==24?(night?"#FFD18A":"#FFFCE0"):"#30FFF1BD"),null,sun,r,r);
        void Ridge(string d,string day,string dusk)=>dc.DrawGeometry(Paint.Ink(night?dusk:day),null,Geometry.Parse(d+" L390 130 0 130Z"));
        Ridge("M0 46 L23 35 48 51 81 44 119 62 150 43 171 53 192 42 235 68 256 57 281 67 307 48 322 53 355 36 390 47","#F9AF7C","#C47871");
        Ridge("M0 33 L31 58 52 51 103 73 146 67 170 52 227 76 275 72 304 61 329 73 360 48 390 37","#E47953","#8C455A");
        Ridge("M0 70 Q42 48 100 78 T224 83 Q315 51 390 87","#BD5650","#542740");
        Ridge("M0 86 Q133 94 211 85 L257 92 319 86 390 91","#FFCB92","#AD5B62");
        Ridge("M0 67 Q61 74 115 92 L185 99 80 106 196 115 326 102 274 95 390 78","#873B49","#352036");
        var glimmer=new Pen(Paint.Ink("#CFFFCDA4"),1.4);
        foreach(int y in new[]{91,95,98,103,109})dc.DrawLine(glimmer,new Point(191+y%7*5,y),new Point(269-y%9*4,y));
        for(int i=0;i<22;i++){
            double x=i*4.3,top=35+Math.Sin(i*7)*10+i*1.9;
            dc.DrawGeometry(Paint.Ink(night?"#261A2C":"#723446"),null,Geometry.Parse(FormattableString.Invariant($"M{x} {top} l-3 11 1 -1 -3 10 2 -2 -5 14 4 -3 -7 20 H{x+11} l-7 -20 4 3 -5 -14 2 2 -3 -10 1 1Z")));
        }
        var pen=new Pen(p.Text,1.35);
        foreach(var (x,y) in new[]{(160,36),(179,24),(192,32)}){
            dc.PushTransform(new TranslateTransform(x,y));
            dc.DrawGeometry(null,pen,Geometry.Parse("M0 0 Q5 -1 7 3 Q9 -1 14 -2"));dc.Pop();
        }
        Panorama.Maple(dc,350,27,23,31,true);Panorama.Maple(dc,369,15,12,-14,false);
        Panorama.Maple(dc,325,22,10,-34,false);
        dc.Pop();dc.Pop();
    }
}
internal sealed partial class MapleDesk
{
    UIElement Welcome()
    {
        var panel=new StackPanel{Margin=new Thickness(2,16,2,5),VerticalAlignment=VerticalAlignment.Center,MaxWidth=620};
        if(prefs.Artwork||(!p.Sakura&&!p.Tokyo&&!p.Scenic))panel.Children.Add(ValleyArt.Banner(p,Height>=790?201:126));
        var lead=Copy("What are you working on?",p.Text,23,true);
        lead.Margin=new Thickness(3,19,0,5);panel.Children.Add(lead);
        var note=Copy("Start a conversation or bring in context from this PC.",p.Soft,13);
        note.Margin=new Thickness(3,0,5,16);panel.Children.Add(note);
        void ActionRow(Lucide icon,Brush ink,string title,string description,Action run){
            var fill=ink.Clone();fill.Opacity=.11;fill.Freeze();
            var badge=new Border{Width=36,Height=36,CornerRadius=new CornerRadius(11),Background=fill,
                Child=new ChatIcon(icon,ink,21),Margin=new Thickness(0,0,12,0)};
            var descriptionLine=Text(description,p.Soft,12,false,false);
            var left=Group(Text(title,p.Text,14,true,false),descriptionLine);
            var row=Line(left,new ChatIcon(Lucide.ChevronRight,p.Soft));row.Children.Insert(0,badge);
            var b=Ui.Button(p,row,title,run,true);b.Height=62;b.Padding=new Thickness(12,6,12,6);
            var frame=Frame(p,b,0,true,12);frame.Margin=new Thickness(0,0,0,7);
            panel.Children.Add(frame);
        }
        ActionRow(Lucide.MonitorCog,p.Plot[2],"Check this PC",prefs.YoloMode?"Analyze live usage and memory":"Preview live usage and memory",()=>ShortcutTask(new("pc_status",new())));
        ActionRow(Lucide.NotebookPen,p.Plot[0],"Review my notes","Maple notebook and Vivaldi notes",()=>ShortcutTask(new("pc_notes",new())));
        ActionRow(Lucide.CalendarDays,p.Plot[1],"Plan my day",prefs.YoloMode?"Summarize the next 24 hours":"Preview the next 24 hours",()=>ShortcutTask(new("vivaldi_list_events",
            new(){["since"]=DateTimeOffset.Now.ToString("O"),["until"]=DateTimeOffset.Now.AddDays(1).ToString("O"),["limit"]=12})));
        if(Height>=780)ActionRow(Lucide.Mail,p.Plot[4],"Check my inbox",prefs.YoloMode?"Summarize recent messages":"Preview recent Vivaldi messages",()=>ShortcutTask(new("vivaldi_mail_recent",new(){["n"]=5})));
        if(active==Provider.Cohere&&!MapleLink.HasCohere)panel.Children.Add(Tap(p,"Connect Cohere",Connections,true,icon:Lucide.Plug));
        var protection=Copy(prefs.YoloMode?"YOLO is on. Tool requests run automatically and results go to "+active+".":"You review tool requests before Maple runs them.",prefs.YoloMode?p.Plot[1]:p.Soft,12);
        var guard=WithIcon(new ChatIcon(prefs.YoloMode?Lucide.Zap:Lucide.ShieldCheck,protection.Foreground,15),protection);
        guard.Margin=new Thickness(3,9,0,0);panel.Children.Add(guard);
        return Scroll(panel);
    }
    StackPanel PageView(string title)
    {
        var stack=new StackPanel();
        var head=Line(Text(title,p.Text,15,true),Tap(p,"Back",Home,icon:Lucide.ArrowLeft));
        head.Margin=new Thickness(3,11,0,10);
        stack.Children.Add(head);
        return stack;
    }
    void ListPage(string title,IEnumerable<(string name,string hint,Action action)> choices,bool modelList=false)
    {
        if(running!=null)return;
        var panel=PageView(title);
        var field=Field(p,"Filter "+title);
        panel.Children.Add(Caption(p,"Filter",Lucide.Search));panel.Children.Add(Input(p,field));
        var items=new StackPanel{Margin=new Thickness(0,8,0,0)};
        void Apply(){
            items.Children.Clear();
            foreach(var (name,hint,run) in choices){
                string label=modelList?ModelLabel(name):name;
                if(!(label+" "+hint+" "+name).Contains(field.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
                var lines=Group(Text(label,p.Text,12,true),Text(hint,p.Soft,12,false,false));
                bool chosen=modelList&&name==Model;
                var symbol=modelList?Lucide.Box:ToolIcon(name);
                var button=Ui.Button(p,Line(WithIcon(new ChatIcon(symbol,p.Accent,18),lines,10),
                    new ChatIcon(chosen?Lucide.Check:Lucide.ChevronRight,chosen?p.Plot[2]:p.Soft)),label,run,true);
                button.Height=51;button.ToolTip=hint;items.Children.Add(button);
            }
            if(items.Children.Count==0)items.Children.Add(Copy("No matches. Try a different filter.",p.Soft));
        }
        field.TextChanged+=(_,_)=>Apply();Apply();
        var view=new DockPanel();DockPanel.SetDock(panel,Dock.Top);
        view.Children.Add(panel);view.Children.Add(Scroll(items));
        ContentView(view,true);field.Focus();
        if(modelList)refreshModelList=Apply;
    }
    static Lucide ToolIcon(string name)=>name switch{
        "Hardware tuning"=>Lucide.SlidersHorizontal,
        _ when name.StartsWith("Discord")||name=="discord"=>Lucide.MessagesSquare,
        "web search"=>Lucide.Search,"web fetch"=>Lucide.Link,
        "Spotify · pause"=>Lucide.Pause,"Spotify · resume"=>Lucide.Play,
        "Spotify · next"=>Lucide.SkipForward,"Spotify · previous"=>Lucide.SkipBack,
        "Spotify · devices"=>Lucide.MonitorSpeaker,"Spotify · Windows mixer"=>Lucide.AudioLines,
        "Windows · running windows"=>Lucide.AppWindow,"Windows · audio level"=>Lucide.Volume2,
        _ when name.StartsWith("Spotify")||name.StartsWith("spotify")=>Lucide.Headphones,
        _ when name.Contains("mail")=>Lucide.Mail,
        _ when name.Contains("note")=>Lucide.NotebookPen,
        _ when name.Contains("event")||name.Contains("calendar")=>Lucide.CalendarDays,
        _ when name.StartsWith("GPU")||name=="pc gpu"=>Lucide.Gpu,
        _ when name.StartsWith("RAM")||name=="pc ram"=>Lucide.MemoryStick,
        "pc file" or "pc folder"=>Lucide.FolderOpen,"pc powershell"=>Lucide.Terminal,"pc status"=>Lucide.MonitorCog,
        "pc apps" or "pc window"=>Lucide.AppWindow,"pc launch"=>Lucide.ExternalLink,
        "pc audio"=>Lucide.Volume2,"pc save"=>Lucide.Save,
        "pc clipboard" or "pc copy"=>Lucide.ClipboardPaste,
        _ when name.StartsWith("vivaldi")=>Lucide.PanelsTopLeft,
        _=>Lucide.Wrench
    };
    void Models()
    {
        if(!catalogs.TryGetValue(active,out var cat)||cat.Models.Length==0){Connections();return;}
        IEnumerable<(string,string,Action)> Choices(){
            foreach(var id in catalogs[active].Models)
                yield return (id,id==Model?"Selected":active.ToString(),()=>{
                    prefs.Models[active]=id;RefreshModelLabels();SavePrefs();Home();
                });
        }
        ListPage("Choose model",Choices(),modelList:true);
    }
    void Tools()
    {
        IEnumerable<(string name,string hint,Action action)> Quick(){
            yield return ("Slash commands","Browse the editor and every tool · Ctrl+/",OpenSlashPalette);
            yield return ("Hardware tuning","Radeon, VRAM, cooling and system RAM",()=>Hardware());
            yield return ("Discord · replies","Manage REACH Studio replies",Connections);
            foreach(var (title,command) in new[]{
                ("Discord · status","Discord status"),("Discord · channels","Discord channels"),
                ("Spotify · now playing","Spotify status"),("Spotify · pause","Pause Spotify"),
                ("Spotify · resume","Resume Spotify"),("Spotify · next","Next Spotify"),
                ("Spotify · previous","Previous Spotify"),("Spotify · devices","Spotify devices"),
                ("Spotify · Windows mixer","Spotify volume"),
                ("GPU · clocks and temperature","GPU status"),("RAM · configured speed","System RAM"),
                ("Windows · audio level","Windows volume"),
                ("Windows · running windows","List windows")}){
                yield return (title,title.StartsWith("Discord")?"REACH Studio bot":"Local control",async ()=>{Home();await RunDirect(DirectCommand.Parse(command)!);});
            }
        }
        ListPage("PC tools",Quick().Concat(tools.OrderByDescending(tool=>tool.Name is "web_search" or "web_fetch").Select<ToolSpec,(string,string,Action)>(tool=>(tool.Name.Replace('_',' '),tool.Summary,()=>{
            Home();
            if(tool.Fields.Length==0)ReviewLocal(new Proposal(tool.Name,new()));
            else{
                input.Text=tool.Name switch{
                    "pc_powershell"=>"/ps ","web_search"=>"web search ","web_fetch"=>"web fetch ",
                    "discord"=>"Discord read #",_=>"Use "+tool.Name+" to "};
                input.CaretIndex=input.Text.Length;input.Focus();
                State("Describe task");
            }
        }))));
    }
}
