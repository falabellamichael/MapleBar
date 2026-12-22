using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static MapleBar.Ui;

namespace MapleBar;

internal sealed partial class Strip
{
    internal DockPanel SideCalendar(double height,Snapshot? preview)
    {
        var view=new DockPanel();
        var body=new StackPanel();
        var footer=new StackPanel();
        Personal(body,Page.Events,preview,footer,height);
        DockPanel.SetDock(footer,Dock.Bottom);view.Children.Add(footer);
        view.Children.Add(new ScrollViewer{Content=body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly});
        return view;
    }

    // Each view owns its selection, navigation and reads. Closing one calendar
    // leaves the other calendar's selected day and agenda untouched.
    void Personal(StackPanel body,Page page,Snapshot? preview,StackPanel? footer=null,double height=0)
    {
        bool calendar=page==Page.Events,tasks=page==Page.Tasks;
        bool docked=footer!=null;
        var today=DateTime.Today;
        DateTime? selected=calendar?savedDate:null;
        savedDate=null;
        DateTime month=selected??today;
        int generation=0,index=0,limit=docked?Math.Clamp((int)((height-640)/54),5,24):calendar?3:5;
        bool done=false;
        Snapshot? data=null;
        var list=new StackPanel();
        MonthGrid? grid=null;
        var add=tasks?null:MapleControls.Tap(paint,calendar?"+ Event":"+ Note",()=>Compose(page,selected??month,fromSide:docked),true);
        TextBlock header;
        if(docked){
            header=Text("",paint.Text,18,true);
            var heading=MapleControls.Line(header,add!);
            heading.Margin=new Thickness(5,7,5,13);body.Children.Add(heading);
        }else header=Header(body,page.ToString(),"Vivaldi",calendar?Emblem.Calendar:tasks?Emblem.Tasks:Emblem.Notes,add);
        string MonthName()=>month.ToString("MMMM yyyy",CultureInfo.InvariantCulture);
        if(calendar){
            header.Text=MonthName();
            grid=new MonthGrid(paint,d=>{selected=d;index=0;ShowList();},docked?height>=860?42:33:26);
            grid.Month(month,selected);
            body.Children.Add(grid);
            var nav=new UniformGrid{Columns=3};
            foreach(var (name,by) in new[]{("‹  Prev",-1),("Today",0),("Next  ›",1)}){
                var label=Text(name,paint.Accent,12,true);label.TextAlignment=TextAlignment.Center;
                nav.Children.Add(Ui.Button(paint,label,name,()=>{
                    month=by==0?DateTime.Today:new DateTime(month.Year,month.Month,1).AddMonths(by);
                    if(month.Year is <1602 or >9998)month=DateTime.Today;
                    selected=null;header.Text=MonthName();grid.Month(month);Refresh();
                },true));
            }
            body.Children.Add(nav);Rule(body);
        }
        body.Children.Add(list);
        var links=footer??body;
        if(docked&&options.Artwork&&height>=880){
            var banner=ValleyArt.Banner(paint,Math.Clamp((height-650)*.45,110,210));
            banner.Margin=new Thickness(3,8,3,6);
            links.Children.Add(banner);
        }
        Rule(links);
        MenuButton(links,calendar||tasks?"Open Vivaldi Calendar":"Open Vivaldi Notes","↗",()=>Vivaldi.Open(page));
        if(calendar){
            MenuButton(links,"Notification center","↗",()=>Program.Open(NotificationUrl));
            MenuButton(links,"Date and time settings","↗",()=>Program.Open("ms-settings:dateandtime"));
        }

        // A previous month can finish reading after a newer one. Only apply the
        // latest response if this exact popup is still open.
        async void Refresh()
        {
            int ticket=++generation;
            index=0;data=null;
            if(check&&preview!=null){Apply(preview);return;}
            ShowList();
            DateTime requested=month;
            Snapshot fresh;
            try{fresh=await Task.Run(()=>Organizer.Read(page,requested));}
            catch(Exception e){fresh=new Snapshot([],MapleLink.Problem(e));}
            if(closing||ticket!=generation||!body.IsLoaded)return;
            Apply(fresh);
        }
        void Apply(Snapshot snapshot)
        {
            data=snapshot;
            grid?.Mark(snapshot.Items);
            ShowList();
        }
        void Message(string text)
        {
            var label=Text(text,paint.Soft,13,false,false);
            label.TextAlignment=TextAlignment.Center;label.TextWrapping=TextWrapping.Wrap;
            list.Children.Add(new Border{Child=label,CornerRadius=new CornerRadius(9),Background=paint.Well,
                Padding=new Thickness(8,15,8,15),Margin=new Thickness(3,5,3,4)});
        }
        Button Small(string glyph,string name,Action action)
        {
            var label=Text(glyph,paint.Accent,15,true);
            label.TextAlignment=TextAlignment.Center;
            var button=Ui.Button(paint,label,name,action,true);
            button.Padding=new Thickness(2,0,2,0);button.Height=26;button.Width=29;
            button.ToolTip=name;
            return button;
        }
        void ShowList()
        {
            list.Children.Clear();
            bool current=today.Year==month.Year&&today.Month==month.Month;
            string section=page switch{
                Page.Notes=>"Recently edited",Page.Tasks=>done?"Completed":"Open tasks",
                _=>selected?.ToString("ddd d MMM")??(current?"Up next":"This month")
            };
            var rows=VisibleEntries(page,data,month,selected,done,DateTime.Now);
            var top=new DockPanel{Margin=new Thickness(6,0,2,3)};
            void Right(UIElement item){DockPanel.SetDock(item,Dock.Right);top.Children.Add(item);}
            Right(Small("↻","Refresh",Refresh));
            if(rows.Count>limit){
                var next=Small("›","Next page",()=>{index+=limit;ShowList();});
                next.IsEnabled=index+limit<rows.Count;next.Opacity=next.IsEnabled?1:.36;Right(next);
                var prev=Small("‹","Previous page",()=>{index-=limit;ShowList();});
                prev.IsEnabled=index>0;prev.Opacity=prev.IsEnabled?1:.36;Right(prev);
            }
            index=Math.Clamp(index,0,Math.Max(0,rows.Count-1));
            if(rows.Count!=0)Right(Text(rows.Count>limit?$"{index+1}–{Math.Min(index+limit,rows.Count)} / {rows.Count}  ":rows.Count+"  ",paint.Soft,11,true));
            top.Children.Add(Text(section,paint.Accent,12,true));list.Children.Add(top);
            if(data==null){Message("Reading Vivaldi…");return;}
            if(data.Error!=null){Message(data.Error);return;}
            if(rows.Count==0)Message(page switch{
                Page.Notes=>"No saved notes",Page.Tasks=>done?"No completed tasks":"All caught up",
                _=>selected.HasValue?"No events on this day":current?"Nothing in the next six weeks":"No events this month"
            });
            foreach(var entry in rows.Skip(index).Take(limit))Item(entry);
            if(tasks){
                int other=data.Items.Count(r=>r.Done!=done);
                if(done||other>0){
                    var text=(done?"Show open tasks":"Show completed")+$"  ({other})";
                    var toggle=Text(text,paint.Accent,12,true);
                    list.Children.Add(Ui.Button(paint,toggle,text,()=>{done=!done;index=0;ShowList();},true));
                }
            }
        }
        string Timing(Entry entry,bool full)
        {
            if(entry.Start is not DateTime start)return tasks?"No due date":"";
            string time=options.Clock24?"HH:mm":"h:mm tt";
            string date=start.ToString(full?"ddd d MMM yyyy":"ddd d MMM");
            if(page==Page.Notes)return (entry.LocalId.HasValue?"Maple":"Vivaldi")+"  ·  "+date;
            if(tasks)return "Due "+date+(entry.AllDay?"":"  ·  "+start.ToString(time));
            string when=entry.AllDay?"All day":start.ToString(time);
            if(entry.End is DateTime end&&end>start){
                if(entry.AllDay){
                    if(end.Date>start.Date.AddDays(1))date+=" – "+end.AddDays(-1).ToString("d MMM");
                }else when+=" – "+end.ToString(end.Date==start.Date?time:"d MMM "+time);
            }
            return date+"  ·  "+when;
        }
        void Item(Entry entry)
        {
            var line=new DockPanel();
            var mark=new Border{Width=3,Height=27,CornerRadius=new CornerRadius(2),
                Background=paint.Plot[(int)page],Margin=new Thickness(0,0,10,0)};
            DockPanel.SetDock(mark,Dock.Left);line.Children.Add(mark);
            var arrow=Text("›",paint.Soft,15,true);arrow.Margin=new Thickness(6,0,0,0);
            DockPanel.SetDock(arrow,Dock.Right);line.Children.Add(arrow);
            var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            text.Children.Add(Text(entry.Title,paint.Text,13,true,false));
            text.Children.Add(Text(Timing(entry,false),paint.Soft,11));
            line.Children.Add(text);
            var row=Ui.Button(paint,line,entry.Title,()=>Details(entry),true);
            row.Height=docked?54:47;row.Padding=new Thickness(8,4,8,4);list.Children.Add(row);
        }
        void Details(Entry entry)
        {
            list.Children.Clear();
            var back=Ui.Button(paint,Text("‹  Back",paint.Accent,12,true),"Back",ShowList,true);
            if(entry.LocalId!=null)list.Children.Add(MapleControls.Line(back,MapleControls.Tap(paint,"Edit note",()=>Compose(Page.Notes,draft:entry))));
            else list.Children.Add(back);
            var info=new StackPanel{Margin=new Thickness(8,3,8,7)};
            void Paragraph(string value,bool title=false,bool soft=false){
                if(value.Length==0)return;
                var txt=Text(value,soft?paint.Soft:paint.Text,title?15:13,title,false);
                txt.TextWrapping=TextWrapping.Wrap;txt.TextTrimming=TextTrimming.None;
                txt.Margin=new Thickness(0,0,0,5);info.Children.Add(txt);
            }
            Paragraph(entry.Title,true);
            Paragraph(Timing(entry,true),false,true);
            Paragraph(entry.Place);
            if(entry.Body!=entry.Title)Paragraph(entry.Body);
            list.Children.Add(new ScrollViewer{Content=info,MaxHeight=docked?double.PositiveInfinity:calendar?151:290,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            back.Focus();
        }
        if(check&&preview!=null)Refresh();
        else body.Loaded+=(_,_)=>Refresh();
    }

    internal static List<Entry> VisibleEntries(Page page,Snapshot? data,DateTime month,DateTime? selected,bool done,DateTime now)
    {
        if(data==null)return [];
        var items=data.Items;
        if(page==Page.Notes)return items;
        if(page==Page.Tasks){
            var tasks=items.Where(e=>e.Done==done);
            return (done?tasks:tasks.OrderBy(e=>e.Start??DateTime.MaxValue)).ToList();
        }
        if(selected.HasValue)return items.FindAll(e=>e.On(selected.Value));
        var first=new DateTime(month.Year,month.Month,1);
        if(now.Month==month.Month&&now.Year==month.Year)
            return items.FindAll(e=>e.Upcoming(now)&&e.Start<now.Date.AddDays(42));
        return items.FindAll(e=>e.Start<first.AddMonths(1)&&(e.Start>=first||e.End>first));
    }
}
