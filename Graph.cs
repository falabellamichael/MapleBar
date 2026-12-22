using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace MapleBar;

internal enum Channel { CPU, RAM, GPU, Disk, Download, Upload }
internal sealed class History
{
    const int Count=60;
    readonly double[,] data = new double[6,Count];
    int next;
    public int Length {get;private set;}
    public Sample Latest {get;private set;}
    public void Append(Sample s)
    {
        Latest=s;
        Span<double> values=[s.Cpu,s.Ram,s.Gpu,s.Disk,s.Down,s.Up];
        for(int i=0;i<values.Length;i++)data[i,next]=values[i];
        next=(next+1)%Count;
        Length=Math.Min(Length+1,Count);
    }
    public double this[Channel c,int age]=>age<Length?data[(int)c,(next+Count-1-age)%Count]:double.NaN;
    public double Peak(Channel c)
    {
        double peak=double.NaN;
        for(int i=0;i<Length;i++){
            double value=data[(int)c,i];
            if(double.IsFinite(value)&&!(value<=peak))peak=value;
        }
        return peak;
    }
}
internal sealed class Graph(History history, Channel channel, Paint p,bool large=false) : FrameworkElement
{
    static T Frozen<T>(T item) where T:Freezable {item.Freeze();return item;}
    readonly Pen line=Frozen(new Pen(p.Plot[(int)channel],large?1.75:1.25){LineJoin=PenLineJoin.Round});
    readonly Pen grid=Frozen(new Pen(p.Stroke,1));
    readonly Brush wash=Wash(((SolidColorBrush)p.Plot[(int)channel]).Color,large);
    static Brush Wash(Color c,bool large)=>Frozen(new LinearGradientBrush(
        Color.FromArgb(large?(byte)100:(byte)90,c.R,c.G,c.B),Color.FromArgb(10,c.R,c.G,c.B),90));
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<2||h<2)return;
        bool traffic=channel>=Channel.Download;
        var ink=p.Plot[(int)channel];
        if(large){
            dc.DrawRoundedRectangle(p.Well,null,new Rect(0,0,w,h),9,9);
            for(int i=1;i<=3;i++){
                dc.PushOpacity(.36);dc.DrawLine(grid,new Point(0,h*i/4),new Point(w,h*i/4));dc.Pop();
            }
        }
        double max=traffic?Math.Max(1024,history.Peak(channel)):100;
        int count=large?60:Math.Min(60,(int)w/2);
        if(history.Length==0||count<2)return;
        double pad=large?4:1.5;
        double lastX=w-pad,x=lastX;
        Span<Point> points=stackalloc Point[count];
        int used=0;
        for(int i=0;i<Math.Min(history.Length,count);i++){
            var value=history[channel,i];
            if(!double.IsFinite(value))continue;
            x=lastX-i*(w-2*pad)/(count-1);
            points[used++]=new Point(x,pad+(h-2*pad)*(1-Math.Clamp(value/max,0,1)));
        }
        if(used==0)return;
        if(used>=2){
            var area=new StreamGeometry();
            using(var ctx=area.Open()){
                ctx.BeginFigure(new Point(points[0].X,h),true,false);
                ctx.LineTo(points[0],false,false);
                for(int i=1;i<used;i++)ctx.LineTo(points[i],true,false);
                ctx.LineTo(new Point(x,h),false,false);
            }
            area.Freeze();
            dc.DrawGeometry(wash,line,area);
        }
        dc.DrawEllipse(ink,null,points[0],large?2.6:1.55,large?2.6:1.55);
    }
}

internal static class Ui
{
    internal static StackPanel Row()=>new(){Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    internal static TextBlock Text(string label,Brush color,double size=12,bool bold=false,bool mono=true)=>new(){
        Text=label,Foreground=color,FontFamily=mono?Paint.Mono:Paint.Sans,FontSize=size,
        FontWeight=bold?FontWeights.Bold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,
        TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap
    };
    static readonly Dictionary<string,string> Shapes=new(){
        ["CPU"]="M3 3H15V15H3Z M6 6H12V12H6Z M6 1V3 M9 1V3 M12 1V3 M6 15V17 M9 15V17 M12 15V17 M1 6H3 M1 9H3 M1 12H3 M15 6H17 M15 9H17 M15 12H17",
        ["RAM"]="M1 4H17V13H1Z M4 7V10 M7 7V10 M11 7V10 M14 7V10 M3 13V15 M6 13V15 M9 13V15 M12 13V15 M15 13V15",
        ["GPU"]="M1 2 V16 M1 4H17V13H1 M4 13V15H10V13 M9 8.5 A2.5 2.5 0 1 1 4 8.5 A2.5 2.5 0 1 1 9 8.5 M12 7H14 M12 10H14",
        ["Disk"]="M4 3H14L17 10V15H1V10Z M1 10H17 M12 12.5H14",
        ["Download"]="M9 2V16 M3 10L9 16 15 10",
        ["Upload"]="M9 16V2 M3 8L9 2 15 8",
        ["Bell"]="M2 13Q4 11 4 9V7A5 5 0 0 1 14 7V9Q14 11 16 13Z M7 15Q9 18 11 15 M9 1V2",
        ["Clock"]="M9 1.5A7.5 7.5 0 1 1 9 16.5A7.5 7.5 0 1 1 9 1.5M9 5V9L12 11",
        ["Down"]="M3 6L9 12 15 6"
    };
    public static Viewbox Icon(string key,Brush brush,double size=15)
    {
        var canvas=new Canvas{Width=18,Height=18};
        canvas.Children.Add(new Path{Data=Geometry.Parse(Shapes[key]),Stroke=brush,StrokeThickness=key=="Down"?2:1.55,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        return new Viewbox{Width=size,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center};
    }
    internal static ControlTemplate ButtonTemplate(Paint p,bool inMenu)
    {
        var frame=new FrameworkElementFactory(typeof(Border),"Surface");
        frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(inMenu?8:6));
        frame.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
        frame.AppendChild(presenter);
        var template=new ControlTemplate(typeof(Button)){VisualTree=frame};
        foreach(var condition in new[]{UIElement.IsMouseOverProperty,UIElement.IsKeyboardFocusedProperty,ButtonBase.IsPressedProperty}){
            var trigger=new Trigger{Property=condition,Value=true};
            trigger.Setters.Add(new Setter(Border.BackgroundProperty,condition==ButtonBase.IsPressedProperty?p.Tint:p.Hover,"Surface"));
            template.Triggers.Add(trigger);
        }
        return template;
    }
    public static Button Button(Paint p,object content,string name,Action run,bool inMenu=false)
    {
        var b=new Button{Template=p.ButtonStyle(inMenu),Content=content,Cursor=System.Windows.Input.Cursors.Hand,
            Foreground=p.Text,FontFamily=Paint.Sans,Background=Brushes.Transparent,
            Padding=inMenu?new Thickness(9,6,9,6):new Thickness(8,0,8,0),Height=inMenu?32:22,
            VerticalAlignment=VerticalAlignment.Center,FocusVisualStyle=null};
        AutomationProperties.SetName(b,name);
        if(!inMenu){
            b.ToolTip=name;
            ToolTipService.SetInitialShowDelay(b,220);
            ToolTipService.SetBetweenShowDelay(b,350);
            ToolTipService.SetShowsToolTipOnKeyboardFocus(b,false);
        }
        b.Click+=(_,_)=>run();
        return b;
    }
}
