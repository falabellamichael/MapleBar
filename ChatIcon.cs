using System.Windows;
using System.Windows.Media;

namespace MapleBar;

// The official Lucide artwork uses a 24-unit view box. Keep that view box
// intact so a narrow glyph (such as a pin) never stretches to fill its slot.
internal sealed class ChatIcon:FrameworkElement
{
    static readonly Dictionary<Lucide,GeometryGroup> shapes=[];
    readonly ScaleTransform scale;
    Pen pen;
    public Lucide Kind {get;private set;}

    public ChatIcon(Lucide kind,Brush ink,double size=16)
    {
        Width=Height=size;
        HorizontalAlignment=HorizontalAlignment.Center;
        VerticalAlignment=VerticalAlignment.Center;
        IsHitTestVisible=false;
        Kind=kind;
        scale=new ScaleTransform(size/24,size/24);
        scale.Freeze();
        pen=Stroke(ink);
    }
    Pen Stroke(Brush ink){
        var stroke=new Pen(ink,Width<17?2.15:2){
            StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round
        };
        stroke.Freeze();
        return stroke;
    }
    public void Set(Lucide kind,Brush ink){
        if(Kind==kind&&pen.Brush==ink)return;
        Kind=kind;
        if(pen.Brush!=ink)pen=Stroke(ink);
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(!shapes.TryGetValue(Kind,out var shape)){
            shape=new GeometryGroup();
            foreach(var part in LucidePaths.Parts(Kind))shape.Children.Add(part);
            shape.Freeze();
            shapes.Add(Kind,shape);
        }
        dc.PushTransform(scale);
        dc.DrawGeometry(null,pen,shape);
        dc.Pop();
    }
}
