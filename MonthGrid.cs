using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

namespace MapleBar;

// One keyboard focus stop for the month. The text layer is retained while the
// mouse moves or the event markers arrive, without 42 separate button trees.
internal sealed class MonthGrid : FrameworkElement
{
    const int Heading=21;
    readonly int Row;
    readonly Paint paint;
    readonly Action<DateTime?> select;
    readonly bool[] marked=new bool[42];
    DateTime first,from;
    DateTime? selected;
    int hover=-1,focus;
    DrawingGroup? labels;
    // Cache exactly one public month layer. Nothing from Vivaldi enters it.
    static (Paint theme,DateTime month,DateTime today,double width,double dpi,int row) last;
    static DrawingGroup? lastDrawing;
    static readonly string[] weekdays=["Mo","Tu","We","Th","Fr","Sa","Su"];
    public MonthGrid(Paint palette,Action<DateTime?> onSelect,int rowHeight=26)
    {
        Row=rowHeight;
        paint=palette;select=onSelect;Height=Heading+6*Row;Focusable=true;
        Margin=new Thickness(3,0,3,4);
        SizeChanged+=(_,_)=>{labels=null;InvalidateVisual();};
        GotKeyboardFocus+=(_,_)=>InvalidateVisual();
        LostKeyboardFocus+=(_,_)=>InvalidateVisual();
        MouseLeave+=(_,_)=>Hover(-1);
        MouseMove+=(_,e)=>Hover(Hit(e.GetPosition(this)));
        MouseLeftButtonDown+=(_,e)=>{
            int i=Hit(e.GetPosition(this));if(i<0)return;
            Focus();Choose(i);e.Handled=true;
        };
    }
    public void Month(DateTime month,DateTime? active=null)
    {
        first=new DateTime(month.Year,month.Month,1);
        from=first.AddDays(-((int)first.DayOfWeek+6)%7);
        focus=(month.Date-from).Days;
        selected=active;labels=null;Array.Clear(marked);Describe();InvalidateVisual();
    }
    public void Mark(List<Entry> items)
    {
        for(int i=0;i<42;i++){
            var day=from.AddDays(i);
            marked[i]=items.Exists(item=>item.On(day));
        }
        Describe();InvalidateVisual();
    }
    void Describe()=>AutomationProperties.SetName(this,
        $"{from.AddDays(focus):D}{(marked[focus]?", has events":"")}. Arrow keys move. Enter selects a day.");
    void Hover(int i)
    {
        if(i==hover)return;
        hover=i;Cursor=i<0?Cursors.Arrow:Cursors.Hand;InvalidateVisual();
    }
    int Hit(Point pos)=>pos.Y<Heading||pos.Y>=Height||pos.X<0||pos.X>=ActualWidth?-1:
        (int)((pos.Y-Heading)/Row)*7+(int)(pos.X*7/ActualWidth);
    internal void Choose(int i)
    {
        focus=i;
        var day=from.AddDays(i);
        selected=selected==day?null:day;
        Describe();InvalidateVisual();select(selected);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int by=e.Key switch{Key.Left=>-1,Key.Right=>1,Key.Up=>-7,Key.Down=>7,_=>0};
        if(by!=0){focus=Math.Clamp(focus+by,0,41);Describe();InvalidateVisual();e.Handled=true;}
        else if(e.Key is Key.Enter or Key.Space){Choose(focus);e.Handled=true;}
        else base.OnKeyDown(e);
    }
    Rect Cell(int i)
    {
        double w=ActualWidth/7;
        return new Rect((i%7)*w+2,Heading+(i/7)*Row+1,w-4,Row-2);
    }
    DrawingGroup Labels()
    {
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var key=(paint,first,DateTime.Today,ActualWidth,dpi,Row);
        if(last==key&&lastDrawing!=null)return lastDrawing;
        var content=new DrawingGroup();
        var normal=new Typeface(Paint.Mono,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        var bold=new Typeface(Paint.Mono,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        using(var dc=content.Open()){
            for(int i=-7;i<42;i++){
                var day=from.AddDays(i);
                bool heading=i<0,today=!heading && day==DateTime.Today;
                Rect cell=heading?new Rect((i+7)*ActualWidth/7,0,ActualWidth/7,Heading):Cell(i);
                if(today)dc.DrawRoundedRectangle(paint.PrimaryFill,null,cell,8,8);
                var title=new FormattedText(heading?weekdays[i+7]:day.Day.ToString(),
                    CultureInfo.InvariantCulture,FlowDirection.LeftToRight,heading||today?bold:normal,heading?11:Row>26?14:12,
                    heading?paint.Soft:today?paint.PrimaryText:paint.Text,dpi);
                bool outside=!heading&&day.Month!=first.Month&&!today;
                if(outside)dc.PushOpacity(.42);
                dc.DrawText(title,new Point(Math.Round(cell.X+(cell.Width-title.Width)/2),
                    Math.Round(cell.Y+(cell.Height-title.Height)/2)-1));
                if(outside)dc.Pop();
            }
        }
        content.Freeze();
        last=key;
        return lastDrawing=content;
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<35||first==default)return;
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        if(hover>=0)dc.DrawRoundedRectangle(paint.Hover,null,Cell(hover),8,8);
        if(selected!=null)dc.DrawRoundedRectangle(paint.Tint,null,Cell((selected.Value-from).Days),8,8);
        dc.DrawDrawing(labels??=Labels());
        if(selected!=null)dc.DrawRoundedRectangle(null,new Pen(paint.Accent,1.2),Cell((selected.Value-from).Days),8,8);
        if(IsKeyboardFocused)dc.DrawRoundedRectangle(null,new Pen(paint.Soft,1){DashStyle=DashStyles.Dot},Cell(focus),8,8);
        for(int i=0;i<42;i++)if(marked[i]){
            var cell=Cell(i);
            dc.DrawEllipse(from.AddDays(i)==DateTime.Today?paint.PrimaryText:paint.Accent,null,
                new Point(cell.X+cell.Width/2,cell.Bottom-3),1.6,1.6);
        }
    }
}
