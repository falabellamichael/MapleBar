using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MapleBar;

// A transparent overlay. Only a visible, busy composer owns a running clock.
internal sealed class ThinkingBorder : FrameworkElement
{
    internal const double LapSeconds=3.2;
    static readonly DependencyProperty PhaseProperty=DependencyProperty.Register(
        nameof(Phase),typeof(double),typeof(ThinkingBorder),
        new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    internal double Phase {get=>(double)GetValue(PhaseProperty);set=>SetValue(PhaseProperty,value);}

    readonly double radius;
    readonly Pen track;
    readonly GradientStopCollection tail;
    readonly Brush halo,tip;

    internal ThinkingBorder(Paint paint,double corner)
    {
        radius=corner;
        IsHitTestVisible=false;
        Visibility=Visibility.Collapsed;
        var accent=((SolidColorBrush)paint.Accent).Color;
        tip=paint.Theme switch {
            BarTheme.MapleSunset=>Paint.Ink("#ED5B11"),
            BarTheme.SakuraLight=>Paint.Ink("#E83076"),
            BarTheme.TokyoNight=>paint.Plot[0],
            _=>paint.Accent
        };
        var light=((SolidColorBrush)tip).Color;
        static Color Alpha(Color c,byte a)=>Color.FromArgb(a,c.R,c.G,c.B);
        track=new Pen(new SolidColorBrush(Alpha(accent,66)),1);
        track.Freeze();
        tail=new GradientStopCollection{
            new(Alpha(accent,0),0),new(Alpha(accent,150),.38),
            new(accent,.73),new(light,1)
        };
        tail.Freeze();
        halo=new RadialGradientBrush(new GradientStopCollection{
            new(Alpha(light,205),0),new(Alpha(light,95),.38),new(Alpha(light,0),1)
        });
        halo.Freeze();

        IsVisibleChanged+=(_,_)=>{
            // Leave a stationary highlight when Windows animations are off.
            var lap=IsVisible&&SystemParameters.ClientAreaAnimation
                ?new DoubleAnimation(0,1,TimeSpan.FromSeconds(LapSeconds)){RepeatBehavior=RepeatBehavior.Forever}
                :null;
            BeginAnimation(PhaseProperty,lap);
        };
    }

    protected override void OnRender(DrawingContext dc)
    {
        // Follow the center of the 1 DIP border at constant speed, including the arcs.
        double w=ActualWidth-1,h=ActualHeight-1;
        if(w<=0||h<=0)return;
        double r=Math.Min(radius,Math.Min(w,h)/2),top=w-2*r,side=h-2*r;
        double arc=r*Math.PI/2,half=top+side+2*arc,perimeter=2*half;
        dc.DrawRoundedRectangle(null,track,new Rect(.5,.5,w,h),r,r);

        Point At(double distance,double offset=0)
        {
            double d=(distance+perimeter)%perimeter;
            // The bottom and left are a half-turn of the top and right.
            bool flip=d>=half;
            if(flip)d-=half;
            double x,y;
            if(d<top){x=r+d;y=-offset;}
            else if(d<top+arc){
                double a=(d-top)/r;
                x=w-r+(r+offset)*Math.Sin(a);y=r-(r+offset)*Math.Cos(a);
            }else if(d<top+arc+side){x=w+offset;y=r+d-top-arc;}
            else{
                double a=(d-top-arc-side)/r;
                x=w-r+(r+offset)*Math.Cos(a);y=h-r+(r+offset)*Math.Sin(a);
            }
            return new(.5+(flip?w-x:x),.5+(flip?h-y:y));
        }

        double head=Phase*perimeter+top*.28,length=Math.Min(84,perimeter*.09);
        var start=At(head-length);
        var end=At(head);
        var ribbon=new StreamGeometry();
        using(var path=ribbon.Open()){
            path.BeginFigure(start,true,true);
            // Trace both edges to taper smoothly without gaps between strokes.
            const int samples=48;
            for(int edge=1;edge>=-1;edge-=2){
                for(int i=0;i<samples;i++){
                    double t=(edge==1?i+1:samples-i)/(double)samples;
                    path.LineTo(At(head-length*(1-t),edge*(.48+1.05*t)),true,true);
                }
            }
        }
        ribbon.Freeze();
        var ink=new LinearGradientBrush(tail,start,end){MappingMode=BrushMappingMode.Absolute};
        ink.Freeze();
        dc.DrawGeometry(ink,null,ribbon);
        dc.DrawEllipse(halo,null,end,8,8);
        dc.DrawEllipse(tip,null,end,2.7,2.7);
        dc.DrawEllipse(Brushes.White,null,end,1.25,1.25);
    }
}
