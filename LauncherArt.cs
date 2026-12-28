using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static MapleBar.Paint;

namespace MapleBar;

internal enum Emblem { Maple, Assistant, Palette, Packages, Apps, Notes, Tasks, Calendar, Mail }

// Draw at 24 units, independent of screen DPI. The small and large views share the
// exact same immutable drawing. Only today's calendar page ever needs replacing.
internal static class LauncherArt
{
    static readonly Dictionary<(Emblem,BarTheme),(int day,DrawingImage art)> cache=[];
    public static Badge Icon(Paint paint,Emblem kind,double size)=>new(kind,paint){
        Width=size,Height=size,Stretch=Stretch.Uniform,
        VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false
    };
    // Keep one raster per emblem and requested size at the most recent DPI.
    // Reuse it between menu openings and when only the graphs change.
    internal sealed class Badge(Emblem kind,Paint paint) : Image
    {
        static readonly Dictionary<(Emblem,double),(DrawingImage master,BitmapSource raster)> images=[];
        internal void Refresh()
        {
            var source=Art(kind,paint);
            int side=(int)Math.Round(Width*VisualTreeHelper.GetDpi(this).DpiScaleX);
            if(images.TryGetValue((kind,Width),out var ready)&&ready.master==source&&ready.raster.PixelWidth==side){
                if(Source!=ready.raster)Source=ready.raster;
                return;
            }
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())dc.DrawImage(source,new Rect(0,0,side,side));
            var pixels=new RenderTargetBitmap(side,side,96,96,PixelFormats.Pbgra32);
            pixels.Render(visual);pixels.Freeze();
            images[(kind,Width)]=(source,pixels);
            Source=pixels;
        }
        protected override Size MeasureOverride(Size constraint)
        {
            Refresh();
            return base.MeasureOverride(constraint);
        }
    }
    internal static DrawingImage Art(Emblem kind,Paint paint,int? calendarDay=null)
    {
        var key=(kind,paint.Theme);
        int day=kind==Emblem.Calendar?(calendarDay??DateTime.Today.Day):0;
        if(cache.TryGetValue(key,out var ready)&&ready.day==day)return ready.art;
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
            Pen Stroke(string color,double w)=>new(Ink(color),w){
                StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round
            };
            void Path(string d,Brush? fill,string? edge=null,double w=1)=>
                dc.DrawGeometry(fill,edge==null?null:Stroke(edge,w),Geometry.Parse(d));
            void Line(string d,string edge,double w=1)=>Path(d,null,edge,w);
            void Box(double x,double y,double width,double height,double r,Brush fill,string? edge=null,double w=1)=>
                dc.DrawRoundedRectangle(fill,edge==null?null:Stroke(edge,w),new Rect(x,y,width,height),r,r);
            void Dot(double x,double y,double r,string color)=>dc.DrawEllipse(Ink(color),null,new Point(x,y),r,r);
            const string umber="#79322D",glint="#AFFFFFFF",shadow="#3446213C";
            var paper=Blend(77,"#FFFFFF","#FFF6E1","#FCD2A3");
            if(paint.Sakura||paint.Tokyo||paint.Scenic)LineIcon(dc,paint,kind,day);
            else switch(kind){
                case Emblem.Maple:
                    dc.PushTransform(new RotateTransform(9,12,12));
                    dc.PushTransform(new ScaleTransform(.237,.237));
                    dc.DrawGeometry(Blend(75,"#FFBD36","#F65118","#B41030"),Stroke("#AC3023",3),Panorama.Leaf);
                    Path("M50 4 L61 42 52 68 76 55 97 54 73 73 76 82 51 77Z",Ink("#55A6052B"));
                    Line("M50 93V23 M50 70L18 45 M50 70L82 44 M50 53L38 32 M50 53L62 32", "#FFDB85",4);
                    dc.Pop();dc.Pop();
                    break;
                case Emblem.Assistant:
                    Box(1.5,2.3,21,19.5,6,Ink(shadow));
                    Box(1.5,1.6,21,19.5,6,Blend(68,"#AD5648","#75344A","#371C38"),"#6C2C33",1.1);
                    Line("M4 6Q5 3.3 8.3 3.3H17.5","#80FFDFAC",1);
                    Path("M10.6 4Q11.6 10 17.4 11Q11.7 12.4 10.6 18.8Q9.4 12.6 4.1 11Q9.4 9.6 10.6 4Z",Blend(85,"#FFFED7","#FFDF82","#F97934"));
                    Path("M17.6 3.2L18.4 5.8 21 6.6 18.4 7.5 17.6 10 16.8 7.5 14.2 6.6 16.8 5.8Z",Ink("#FFF9E4"));
                    Dot(17,16.1,1.4,"#FFA56A");
                    break;
                case Emblem.Palette:
                    Box(1.5,4,21,17,4,Ink(shadow));
                    Box(1.5,3,21,17,4,Blend(104,"#785DC1","#503368","#221E43"),"#37204B",1.15);
                    Line("M3.5 6 Q4 4.5 6 4.5H18",glint,.85);
                    Line("M5 9L8 12 5 15 M9 15H11","#FFF2E6",1.7);
                    Path("M18.5 5L10.7 14H15L13.4 22.5 22 11.6H17.6Z",Blend(95,"#FFF283","#FFC138","#FF7228"),"#77321F",1.1);
                    Line("M17.2 8.6L13.7 12.9H16.1",glint,1.1);
                    break;
                case Emblem.Packages:
                    Path("M1.8 6L12 1 22.2 6V17.4L12 23 1.8 17.4Z",Blend(80,"#FFD47B","#EC8131","#BB5031"),"#783826",1.25);
                    Path("M12 11L22 6V17.3L12 22.6Z",Ink("#803A1829"));
                    Path("M2.5 6L12 1.5 21.5 6 12 10.6Z",Ink("#FFDA87"));
                    Line("M2.1 6.2L12 11 21.9 6.2 M12 11V22","#8C4331",1.1);
                    Path("M6.1 4.25L9.25 2.75 19.2 7.6V12.4L17.8 12.1 16.2 13.7V9.1Z",Ink("#FFF3C0"),"#A36437",.65);
                    Line("M6.9 11V16.8 M4.3 13.2L6.9 17 9.5 15.5","#FFFBE6",1.65);
                    break;
                case Emblem.Apps:
                    void Tile(double x,double y,string top,string bottom,string edge){
                        Box(x,y+.9,8.4,8.4,2.3,Ink(shadow));
                        Box(x,y,8.4,8.4,2.3,Blend(70,top,bottom),edge,1.05);
                        Line(FormattableString.Invariant($"M{x+1.3} {y+2.7} Q{x+1.3} {y+1.2} {x+3} {y+1.2} H{x+6}"),glint,.85);
                    }
                    Tile(2,2,"#FFA55F","#D9462C","#973522");
                    Tile(13.5,2,"#93DBFD","#3467BD","#253D85");
                    Tile(2,13,"#79EBB4","#068379","#14585B");
                    Tile(13.5,13,"#FFDC72","#E68015","#954419");
                    break;
                case Emblem.Notes:
                    Box(2,3,17.5,19,2.9,Ink(shadow));
                    Path("M5 2H16.5Q19 2 19 4.5V15L13.4 21H5Q2.4 21 2.4 18.4V4.8Q2.4 2 5 2Z",paper,"#9A552A",1.15);
                    Path("M2.9 6.6V4.8Q2.9 2.6 5 2.6H16.4Q18.4 2.6 18.4 4.6V6.6Z",Blend(90,"#FFDE4B","#F39B18"));
                    Line("M5.6 9.5H15 M5.6 12.5H12 M5.6 15.5H9","#995C42",1.2);
                    Path("M13 20.8V17Q13 15 15 15H18.6Z",Ink("#FFC253"),"#AC5E28",.8);
                    dc.PushTransform(new RotateTransform(36,17,15));
                    Path("M15 7.2Q15 5.7 17 5.7Q19 5.7 19 7.2V19L17 23 15 19Z",Blend(0,"#FFDC58","#FF7325","#C84622"),umber,1.05);
                    Box(15.5,6.1,3,3,.75,Ink("#F88E96"));
                    Line("M15.5 9.5H18.5","#FFF6DE",1.4);
                    Line("M16.2 11V17.4","#FFEA8D",.8);
                    Path("M15 19H19L17 22.5Z",Ink("#FFE0A3"),umber,.65);
                    Dot(17,22,.75,umber);
                    dc.Pop();
                    break;
                case Emblem.Tasks:
                    Box(3,4,18,19,3.4,Ink(shadow));
                    Box(3,3,18,19,3.4,Blend(84,"#5ACFC1","#0D817D","#22586E"),"#124859",1.1);
                    Box(5,5,14,14.9,1.7,Blend(90,"#FFFFFC","#D7F6E7"));
                    Box(8,1.25,8,5,2,Blend(90,"#FFF197","#F38E2C"),"#90502C",1.1);
                    Line("M11 3.3H13","#93431D",1.1);
                    Line("M6.7 10L8 11.3 10.7 8.3 M6.7 15.5L8 16.8 10.7 13.8","#077862",1.7);
                    Line("M13 10H17 M13 15.5H16","#275067",1.5);
                    break;
                case Emblem.Mail:
                    Box(1.4,5,21,15.8,3,Ink(shadow));
                    Box(1.4,4,21,15.6,3,Blend(80,"#ACDCFF","#4B93DD","#3760A5"),"#233968",1.15);
                    Line("M2.6 18L10 11.7 M21 18L14 11.7","#304476",1.1);
                    Path("M2 6L10 13Q12 15 14 13L22 6Q21 4 19.6 4H4.4Q3 4 2 6Z",paper,"#334271",1);
                    Dot(18.8,6.1,4,"#9F3833");Dot(18.8,6.1,3.2,"#FF6554");Dot(18,5.4,1,"#FFD3A3");
                    break;
                case Emblem.Calendar:
                    Box(2,4,20,19,3.5,Ink(shadow));
                    Box(2,3,20,18.9,3.5,paper,umber,1.15);
                    Path("M2.5 9V6.4Q2.5 3.4 5.6 3.4H18.5Q21.5 3.4 21.5 6.4V9Z",Blend(80,"#FF8354","#CE2931"));
                    Line("M2.8 8.75H21.1","#AC3335",.9);
                    Line("M7 1.5V5.9 M17 1.5V5.9","#46293D",2.6);
                    Line("M6.7 1.5V4.9 M16.7 1.5V4.9","#FFDCA4",1.1);
                    DateNumber(dc,day,Ink("#4B1F27"));
                    break;
            }
        }
        var result=new DrawingImage(drawing);
        result.Freeze();
        cache[key]=(day,result);
        return result;
    }
    // Use the same 24-unit silhouettes for each set of line symbols.
    static void LineIcon(DrawingContext dc,Paint p,Emblem kind,int day)
    {
        var ink=p.Tokyo||p.Scenic?kind switch{
            Emblem.Palette or Emblem.Calendar=>p.Plot[0],
            Emblem.Tasks or Emblem.Mail=>p.Plot[4],
            Emblem.Notes or Emblem.Packages=>p.Plot[5],
            _=>p.Text
        }:p.Text;
        var accent=p.Tokyo?Blend(60,"#59EFFF","#AC92FF","#FF71CB"):p.Accent;
        static Pen PenOf(Brush color,double width)=>new(color,width){
            StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        static void Fill(DrawingContext dc,Brush color,string d)=>dc.DrawGeometry(color,null,Geometry.Parse(d));
        static void Line(DrawingContext dc,Brush color,double w,string d)=>dc.DrawGeometry(null,PenOf(color,w),Geometry.Parse(d));
        void Stroke(string d,double w=1.9)=>Line(dc,ink,w,d);
        void Box(double x,double y,double w,double h,double r)=>
            dc.DrawRoundedRectangle(p.Well,PenOf(ink,1.75),new Rect(x,y,w,h),r,r);
        switch(kind){
            case Emblem.Maple:
                if(p.Scenic)new DrinkArt(p).Mark(dc);
                else if(p.Tokyo)TokyoArt.Mark(dc);
                else new SakuraArt(p).Flower(dc,12,12.5,23,-7);
                break;
            case Emblem.Assistant:
                Fill(dc,accent,"M9.8 1.6 C11.1 9 12.2 10.4 19 12 C12.6 13.7 11 15.3 9.8 22.4 C8.4 15.4 7 13.6 1 12 C7.5 10.4 8.7 8.4 9.8 1.6Z");
                Fill(dc,p.Text,"M18.6 1 L19.8 4.4 23 5.6 19.8 6.7 18.6 10 17.5 6.7 14 5.6 17.4 4.4Z M19 16L20 18 22 19 20 20 19 22 18 20 16 19 18 18Z");
                break;
            case Emblem.Palette:
                Box(1.9,3.7,20.2,16.6,3);
                Stroke("M6 8.4L9.6 12 6 15.6 M12.6 15.6H17.6");break;
            case Emblem.Packages:
                Stroke("M12 1.8L21.3 6.8V17.2L12 22.2 2.7 17.2V6.8Z M2.7 6.8L12 12 21.3 6.8 M12 12V22.2 M7.4 4.5L16.5 9.2V13",1.75);
                break;
            case Emblem.Apps:
                Box(2.6,2.6,7,7,1.8);Box(2.6,14.4,7,7,1.8);Box(14.4,14.4,7,7,1.8);
                dc.DrawRoundedRectangle(accent,null,new Rect(13.5,1.7,8.8,8.8),2,2);break;
            case Emblem.Notes:
                Stroke("M19 14.7V19Q19 21 17 21H5Q3 21 3 19V6Q3 4 5 4H12 M6.4 8.2H10 M6.4 11.7H8");
                Fill(dc,accent,"M9 16.9L10.4 12.9 19.6 3.1Q21.8 1.2 23 4.9L13.2 15.6Z");break;
            case Emblem.Tasks:
                Box(3.5,4.6,17,17.4,3);Box(8,1.9,8,5,1.4);
                Line(dc,accent,2.4,"M7.7 13.8L10.5 16.6 16.7 10.5");break;
            case Emblem.Mail:
                Box(1.6,4.2,20.8,15.6,3);
                Stroke("M2.5 6L11 13Q12 14 13 13L21.5 6",1.65);break;
            case Emblem.Calendar:
                Box(1.8,3.8,20.4,18.4,3);
                Line(dc,accent,2,"M2.4 8H21.6 M7 1.5V5 M17 1.5V5");
                LauncherArt.DateNumber(dc,day,p.Text);break;
        }
    }
    internal static void DateNumber(DrawingContext dc,int day,Brush color)
    {
        var label=new FormattedText(day.ToString(CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,new Typeface(Sans,FontStyles.Normal,FontWeights.ExtraBold,FontStretches.Normal),12,color,1);
        var number=label.BuildGeometry(new Point());
        dc.PushTransform(new TranslateTransform(12-number.Bounds.Left-number.Bounds.Width/2,15.2-number.Bounds.Top-number.Bounds.Height/2));
        dc.DrawGeometry(color,null,number);
        dc.Pop();
    }
}
