using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static MapleBar.MapleControls;

namespace MapleBar;

internal sealed partial class Strip
{
    QuickEntry? editor;
    DateTime? savedDate;
    void Compose(Page page,DateTime? selected=null,Entry? draft=null,bool fromSide=false)
    {
        CloseMenu();
        if(editor!=null){editor.Activate();return;}
        editor=new QuickEntry(paint,page,selected,draft){Owner=this,Topmost=true,Top=Top+Height+8};
        var panelWidth=assistant?.Width??MapleDesk.PanelWidthFor(options.SidePanelWidth,ActualWidth-SideBar.ThicknessDip);
        bool right=side?.Right==true;
        // Center over the panel, which opens away from the rail.
        editor.Left=fromSide&&side!=null
            ?(right?side.Left-Math.Max(0,(panelWidth-editor.Width)/2)-editor.Width:side.Left+side.ActualWidth+Math.Max(0,(panelWidth-editor.Width)/2))
            :page==Page.Notes?Left+(right?Width-editor.Width-9:(side?.ActualWidth??0)+9):Left+Width-editor.Width-9;
        editor.Closed+=(sender,_)=>{
            editor=null;
            if(closing||((QuickEntry)sender!).Saved is not Entry saved)return;
            savedDate=page==Page.Events?saved.Start?.Date:null;
            Dispatcher.BeginInvoke(()=>{
                if(closing)return;
                if(page==Page.Events&&fromSide&&side!=null)OpenSide(Emblem.Calendar,true);
                else{
                    Again(page==Page.Events?"Calendar":"Vivaldi Notes");
                    if(page==Page.Events&&assistant?.PageKind==Emblem.Calendar)assistant.SetPage(Emblem.Calendar);
                }
            });
        };
        editor.Show();
    }
}
internal sealed class QuickEntry:Window
{
    readonly bool calendar;
    readonly Guid? noteId;
    readonly TextBox title,description,place,date,until,begin,finish;
    readonly Button save;
    readonly TextBlock response;
    readonly Notebook notebook;
    readonly Func<Entry,bool,CancellationToken,Task> createEvent;
    bool allDay,overlap,busy;
    public Entry? Saved {get;private set;}
    public QuickEntry(Paint p,Page page,DateTime? selected,Entry? draft,Notebook? local=null,
        Func<Entry,bool,CancellationToken,Task>? create=null)
    {
        notebook=local??Organizer.Notes;
        createEvent=create??((value,allow,token)=>Organizer.AddEvent(value,allow,token));
        calendar=page==Page.Events;noteId=draft?.LocalId;
        Title=calendar?"New event":noteId!=null?"Edit note":"New note";
        Width=388;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;
        WindowStyle=WindowStyle.None;AllowsTransparency=true;ShowInTaskbar=false;Background=Brushes.Transparent;
        var body=new StackPanel{Margin=new Thickness(17,14,17,15)};
        var head=Ui.Row();
        head.Children.Add(p.Badge(calendar?Emblem.Calendar:Emblem.Notes,24));
        head.Children.Add(Ui.Text("  "+Title,p.Text,17,true));
        body.Children.Add(Line(head,Tap(p,"×",Close,false,"Close editor")));
        var origin=Copy(calendar?"Vivaldi  /  Primary Google calendar":"Maple notebook  /  This PC",p.Soft,12);
        origin.Margin=new Thickness(1,4,0,6);body.Children.Add(origin);
        title=Field(p,"Title");title.Text=draft?.Title??"";
        description=Field(p,calendar?"Description":"Note",true,calendar?3500:32000);
        description.Text=draft?.Body??"";description.Height=calendar?68:185;
        place=Field(p,"Location");place.Text=draft?.Place??"";
        date=Field(p,"Start date",false,10);until=Field(p,"End date",false,10);
        begin=Field(p,"Start time",false,5);finish=Field(p,"End time",false,5);
        body.Children.Add(Caption(p,"Title"));body.Children.Add(Input(p,title));
        if(calendar){
            var now=DateTime.Now;
            var day=selected??now.Date;
            var from=draft?.Start??(day==now.Date?now.Date.AddHours(now.Hour+1):day.AddHours(9));
            var to=draft?.End??from.AddHours(1);
            allDay=draft?.AllDay==true;
            string On(DateTime d)=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
            date.Text=On(from);until.Text=On(allDay?to.AddDays(-1):to);
            begin.Text=from.ToString("HH:mm");finish.Text=to.ToString("HH:mm");
            string previous=date.Text;
            date.TextChanged+=(_,_)=>{if(until.Text==previous)until.Text=date.Text;previous=date.Text;};
            var range=new UniformGrid{Columns=2};
            void Column(string name,TextBox dayBox,TextBox time,bool right){
                var view=Group(Caption(p,name+"  ·  YYYY-MM-DD"),Input(p,dayBox),Caption(p,"Time  ·  24h"),Input(p,time));
                view.Margin=right?new Thickness(4,0,0,0):new Thickness(0,0,4,0);
                range.Children.Add(view);
            }
            Column("From",date,begin,false);Column("Through",until,finish,true);
            body.Children.Add(range);
            var switches=new UniformGrid{Columns=2,Margin=new Thickness(0,5,0,0)};
            void Toggles(){
                switches.Children.Clear();
                begin.IsEnabled=finish.IsEnabled=!allDay;
                begin.Opacity=finish.Opacity=allDay?.35:1;
                switches.Children.Add(Tap(p,allDay?"✓  All day":"All day",()=>{allDay=!allDay;Toggles();},allDay));
                switches.Children.Add(Tap(p,overlap?"✓  Allow overlap":"Allow overlap",()=>{overlap=!overlap;Toggles();},overlap));
            }
            Toggles();body.Children.Add(switches);
            body.Children.Add(Caption(p,"Location"));body.Children.Add(Input(p,place));
        }
        body.Children.Add(Caption(p,calendar?"Description":"Note"));body.Children.Add(Input(p,description));
        response=Copy(calendar?$"Local time  ·  {TimeZoneInfo.Local.DisplayName}":"Ctrl + Enter to save",p.Soft,11.5);
        response.Margin=new Thickness(0,8,0,9);body.Children.Add(response);
        save=Tap(p,calendar?"Save to Google":"Save note",Save,true);
        body.Children.Add(Line(new Border(),Tap(p,"Cancel",Close),save));
        Content=Shell(p,body);
        Loaded+=(_,_)=>title.Focus();
        Closing+=(_,e)=>{if(busy)e.Cancel=true;};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){e.Handled=true;Close();}
            if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;Save();}
        };
    }
    internal static DateTime Parse(string day,string time)
    {
        if(!DateTime.TryParseExact(day.Trim()+" "+time.Trim(),"yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture,
            DateTimeStyles.None,out var value)||value.Year is <1602 or >9998)
            throw new PanelError("Use YYYY-MM-DD and a 24-hour time such as 14:30.");
        return value;
    }
    internal Entry EventDraft(){
        var from=Parse(date.Text,allDay?"00:00":begin.Text);
        var to=Parse(until.Text,allDay?"00:00":finish.Text);
        return new(title.Text.Trim(),description.Text.Trim(),from,allDay?to.AddDays(1):to,allDay,Place:place.Text.Trim());
    }
    async void Save()
    {
        if(busy)return;
        busy=true;save.IsEnabled=false;IsEnabled=false;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try{
            if(calendar){
                var draft=EventDraft();
                response.Text="Checking Google Calendar…";
                await createEvent(draft,overlap,timeout.Token);Saved=draft;
            }else{
                var name=title.Text;var text=description.Text;
                Saved=await Task.Run(()=>notebook.Save(name,text,noteId));
            }
            busy=false;Close();
        }catch(Exception e){
            response.Text=calendar&&e is not PanelError?"Save unconfirmed. Check Calendar before retrying.":MapleLink.Problem(e);
        }finally{busy=false;save.IsEnabled=true;IsEnabled=true;}
    }
}
