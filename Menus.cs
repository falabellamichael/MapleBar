using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class Strip
{
    Popup? menu;
    Action? updateFlyout;
    void CloseMenu()
    {
        if(menu!=null)menu.IsOpen=false;
        menu=null;updateFlyout=null;
    }
    void ShowMenu(string name,Button anchor)
    {
        CloseMenu();
        // Anchor below the existing island at screen center. Leave the bar itself clickable.
        var box=PanelFor(name);
        var center=anchor.TranslatePoint(new Point(anchor.ActualWidth/2,0),root).X;
        double inset=8+(side?.ActualWidth??0);
        double x=Math.Clamp(center-box.Width/2,inset,Math.Max(inset,root.ActualWidth-box.Width-8));
        var pop=new Popup{Child=box,PlacementTarget=root,Placement=PlacementMode.Relative,
            HorizontalOffset=x,VerticalOffset=Math.Abs(x+box.Width/2-root.ActualWidth/2)<290+box.Width/2?72:30,
            StaysOpen=false,AllowsTransparency=true,PopupAnimation=PopupAnimation.None};
        box.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){CloseMenu();anchor.Focus();e.Handled=true;}
            else if(e.Key is Key.Up or Key.Down && Keyboard.FocusedElement is not MonthGrid){
                (Keyboard.FocusedElement as UIElement)?.MoveFocus(new TraversalRequest(e.Key==Key.Down?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));e.Handled=true;
            }
        };
        KeyboardNavigation.SetTabNavigation(box,KeyboardNavigationMode.Cycle);
        pop.Closed+=(_,_)=>{
            pop.Child=null;
            if(ReferenceEquals(menu,pop)){menu=null;updateFlyout=null;}
        };
        menu=pop;
        pop.IsOpen=true;
        if(anchor.IsKeyboardFocused)box.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
    void Again(string name)
    {
        var button=buttons.First(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
        ShowMenu(name,button);
    }
    Border PanelFor(string name,Snapshot? preview=null)
    {
        updateFlyout=null;
        var body=new StackPanel();
        var border=new Border{Child=body,Width=338,Padding=new Thickness(12,11,12,12),UseLayoutRounding=true,
            Background=paint.Panel,BorderBrush=paint.Stroke,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15)};
        if(name=="Maple"){
            Header(body,"Maple Bar",paint.Nature?"Nature Pack":paint.Soda?"Soda fountain":paint.Coffee?"Coffeehouse":paint.Tokyo?"Tokyo":paint.Sakura?"Cherry Blossom":paint.Night?"Dusk":"Sunset");
            MenuButton(body,"Theme",paint.Name+"  ›",()=>OpenFromMaple("Themes"));
            if(RustyRepairVersion!=null)
                MenuButton(body,"Repair RustyFiles themes",RustyRepairVersion+"  ›",OfferRustyRepair);
            if(themeRepairAvailable)
                MenuButton(body,"Repair theme sync","›",OfferThemeRepair);
            if(!paint.Tokyo)Change(body,"Dark mode",options.Dusk,()=>options.Dusk=!options.Dusk);
            Change(body,"Sidebar",options.Sidebar,()=>options.Sidebar=!options.Sidebar);
            if(options.Sidebar)Change(body,"Sidebar on right",options.SidebarRight,()=>options.SidebarRight=!options.SidebarRight);
            MenuButton(body,"Refit Maple","↻",Refit);
            if(options.Sidebar)MenuButton(body,"Maple AI settings",options.YoloMode?"YOLO on  ›":"YOLO off  ›",()=>{
                OpenSide(Emblem.Assistant,true);
                assistant?.Connections();
            });
            Change(body,paint.Scenic?"Scenic artwork":paint.Tokyo?"City artwork":"Mountain artwork",options.Artwork,()=>options.Artwork=!options.Artwork);
            Change(body,"Live graphs",options.Graphs,()=>options.Graphs=!options.Graphs);
            Change(body,"Network in bits per second",options.Bits,()=>options.Bits=!options.Bits);
            Rule(body);
            Change(body,"Show date",options.ShowDate,()=>options.ShowDate=!options.ShowDate);
            Change(body,"24-hour clock",options.Clock24,()=>options.Clock24=!options.Clock24);
            Change(body,"Show seconds",options.Seconds,()=>options.Seconds=!options.Seconds);
            Rule(body);
            MenuButton(body,"Performance","CPU · RAM · GPU",()=>Again("CPU"));
            if(mode<2)MenuButton(body,"Storage","Disk",()=>OpenFromMaple("Disk"));
            if(mode<1)MenuButton(body,"Network","Traffic",()=>OpenFromMaple("Download"));
            MenuButton(body,"Open preferences folder","↗",()=>Program.Open(Program.State));
            MenuButton(body,"Quit Maple Bar","",Close);
        }else if(name=="Themes"){
            Header(body,"Themes","",action:MapleControls.Tap(paint,"‹ Back",()=>Again("Maple")));
            var gallery=new StackPanel();
            var scroll=new ScrollViewer{Content=gallery,MaxHeight=Math.Max(150,SystemParameters.WorkArea.Height-144),
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            scroll.Resources[typeof(ScrollBar)]=MapleScrollTrack.StyleFor(paint);
            body.Children.Add(scroll);
            Button Choice(BarTheme key){
                var theme=new Paint(key);
                bool current=theme.Matches(options);
                var picture=new ValleyArt(theme){Height=theme.Tokyo?58:36};
                var nameplate=MapleControls.Line(Text(theme.Name,theme.Text,theme.Name.Length>14?11:12,true),
                    Text(current?"✓":"",theme.Accent,13,true));
                nameplate.Margin=new Thickness(4,2,4,0);
                var card=MapleControls.Frame(theme,MapleControls.Group(picture,nameplate),4,false,12);
                card.BorderBrush=current?paint.Accent:paint.Stroke;
                var choice=Ui.Button(paint,card,theme.Name,()=>ApplySetting(()=>options.Theme=key,themeSelected:true),true);
                choice.Height=picture.Height+34;choice.Padding=new Thickness(3);
                return choice;
            }
            gallery.Children.Add(Choice(BarTheme.TokyoNight));
            void Pair(string label,BarTheme light,BarTheme dark){
                var caption=MapleControls.Caption(paint,label);
                caption.Margin=new Thickness(3,4,0,1);
                gallery.Children.Add(caption);
                var pair=new UniformGrid{Columns=2};
                pair.Children.Add(Choice(light));pair.Children.Add(Choice(dark));gallery.Children.Add(pair);
            }
            Pair("Nature Pack",BarTheme.LemonadeLight,BarTheme.PoisonDartFrog);
            Pair("Soda fountain",BarTheme.PepsiLight,BarTheme.CocaColaDark);
            Pair("Coffeehouse",BarTheme.IcedCappLight,BarTheme.EspressoDark);
            Pair("Japanese Cherry Blossom",BarTheme.SakuraLight,BarTheme.SakuraDark);
            Pair("Maple",BarTheme.MapleSunset,BarTheme.MapleDusk);
        }else if(name=="Apps"){
            Header(body,"Quick launch","Local");
            foreach(var app in new[]{"OpenCode","Hermes","Visual Studio Code","Vivaldi"}){
                var shortcut=Shortcut(app);
                if(shortcut!=null)MenuButton(body,app,"↗",()=>Program.Open(shortcut));
            }
            Rule(body);
            MenuButton(body,"File Explorer","↗",()=>Program.Open(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
            MenuButton(body,"Task Manager","↗",TaskManager);
            MenuButton(body,"Windows Settings","↗",()=>Program.Open("ms-settings:"));
        }else if(name=="Calendar")Personal(body,Page.Events,preview);
        else if(name=="Vivaldi Notes")Personal(body,Page.Notes,preview);
        else if(name=="Vivaldi Tasks")Personal(body,Page.Tasks,preview);
        else if(Enum.TryParse<Channel>(name,out var channel))Performance(body,channel);
        else throw new ArgumentException(nameof(name));
        return border;
    }
    void OpenFromMaple(string target)=>ShowMenu(target,buttons[0]);
    internal static string? Shortcut(string app)
    {
        foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}){
            var baseDir=Environment.GetFolderPath(folder);
            foreach(var dir in new[]{"",app}){
                var link=Path.Combine(baseDir,dir,app+".lnk");
                if(File.Exists(link))return link;
            }
        }
        return null;
    }
    TextBlock Header(StackPanel body,string title,string suffix,Emblem kind=Emblem.Maple,Button? action=null)
    {
        var line=new DockPanel{Margin=new Thickness(5,2,5,11)};
        var icon=paint.Badge(kind);
        icon.Margin=new Thickness(0,0,7,0);
        DockPanel.SetDock(icon,Dock.Left);line.Children.Add(icon);
        FrameworkElement note=action??(FrameworkElement)Text(suffix,paint.Accent,11,true);
        DockPanel.SetDock(note,Dock.Right);line.Children.Add(note);
        var label=Text(title,paint.Text,15,true);
        line.Children.Add(label);
        body.Children.Add(line);
        return label;
    }
    void Rule(StackPanel body)=>body.Children.Add(new Border{Height=1,Margin=new Thickness(5,6,5,6),Background=paint.Stroke,Opacity=.68});
    void Change(StackPanel body,string label,bool enabled,Action edit)
    {
        MenuButton(body,label,enabled?"On":"Off",()=>ApplySetting(edit));
    }
    void ApplySetting(Action edit,bool themeSelected=false)
    {
        var previous=options.Theme;
        CloseMenu();edit();
        if(!check){
            try{
                options.Save();
                if(themeSelected||previous!=options.Theme)
                    TaskbarSync.Request(options.Theme,refresh:themeSelected&&previous==options.Theme);
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException){Program.Note(e.Message);}
        }
        Rebuild(check?root.Width:ActualWidth);UpdateLayout();
        if(!check)Dispatcher.BeginInvoke(()=>Again("Maple"));
    }
    TextBlock MenuButton(StackPanel body,string name,string value,Action run)
    {
        var line=new DockPanel();
        var val=Text(value,value=="Off"?paint.Soft:paint.Accent,12,true);
        DockPanel.SetDock(val,Dock.Right);line.Children.Add(val);
        line.Children.Add(Text(name,paint.Text,13,false,false));
        body.Children.Add(Ui.Button(paint,line,name,()=>{CloseMenu();run();},true));
        return val;
    }
    static void TaskManager()=>Program.Open(Path.Combine(Environment.SystemDirectory,"Taskmgr.exe"));
    void Performance(StackPanel body,Channel ch)
    {
        string name=ch switch{Channel.CPU=>"Processor",Channel.RAM=>"Memory",Channel.GPU=>"Graphics",Channel.Disk=>"Storage",_=>ch.ToString()};
        Header(body,name,"Last 60 s");
        var model=Text(ch switch{Channel.CPU=>sensors.CpuName,Channel.RAM=>"Physical memory",Channel.GPU=>sensors.GpuName,Channel.Disk=>"Physical disks",_=>sensors.Adapter},paint.Soft,12,false,false);
        model.Margin=new Thickness(5,0,4,0);
        body.Children.Add(model);
        var value=Text("",paint.Plot[(int)ch],23,true);value.Margin=new Thickness(4,2,4,7);
        body.Children.Add(value);
        var graph=new Graph(history,ch,paint,true){Height=77};body.Children.Add(graph);
        var detail=Text("",paint.Soft,11.5);detail.Margin=new Thickness(4,9,4,4);body.Children.Add(detail);
        Rule(body);
        var meters=new Dictionary<Channel,TextBlock>();
        foreach(Channel target in Enum.GetValues<Channel>()){
            if(target==ch)continue;
            meters[target]=MenuButton(body,target.ToString(),"—",()=>{
                var pin=buttons.FirstOrDefault(b=>System.Windows.Automation.AutomationProperties.GetName(b)==target.ToString());
                ShowMenu(target.ToString(),pin??buttons[0]);
            });
        }
        Rule(body);MenuButton(body,"Task Manager","↗",TaskManager);
        string Format(Channel c)=>c<Channel.Download?Paint.Percent(history[c,0]):Paint.Speed(history[c,0],options.Bits);
        updateFlyout=()=>{
            graph.InvalidateVisual();value.Text=Format(ch);
            var s=history.Latest;
            detail.Text=ch switch{
                Channel.CPU=>$"{Environment.ProcessorCount} threads   ·   Peak {Paint.Percent(history.Peak(ch))}",
                Channel.RAM=>$"{Paint.Size(s.UsedRam)} used   ·   {Paint.Size(s.TotalRam)} total",
                Channel.GPU=>$"VRAM   {Paint.Size(s.VideoUsed)}"+(sensors.Capacity>0?"  /  "+Paint.Size(sensors.Capacity):""),
                Channel.Disk=>$"R  {Paint.Size(s.Read)}/s   W  {Paint.Size(s.Write)}/s",
                _=>"Peak  "+Paint.Speed(history.Peak(ch),options.Bits)
            };
            if(ch>=Channel.Download)model.Text=sensors.Adapter;
            foreach(var (c,v) in meters)v.Text=Format(c);
        };
        updateFlyout();
    }
}
