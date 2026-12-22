using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using static MapleBar.Ui;

namespace MapleBar;

// Shared controls use the current theme, including text selection.
internal static class MapleControls
{
    public static TextBlock Copy(string text,Brush color,double size=13,bool bold=false)
    {
        var b=Text(text,color,size,bold,false);
        b.TextTrimming=TextTrimming.None;b.TextWrapping=TextWrapping.Wrap;
        return b;
    }
    public static DockPanel WithIcon(ChatIcon icon,UIElement label,double gap=6)
    {
        icon.Margin=new Thickness(0,0,gap,0);
        var row=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
        row.Children.Add(icon);row.Children.Add(label);
        return row;
    }
    public static Button IconButton(Paint p,Lucide icon,string name,Action action)
    {
        var tile=new Border{Width=30,Height=30,CornerRadius=new CornerRadius(8),Child=new ChatIcon(icon,p.Accent,17)};
        var b=Ui.Button(p,tile,name,action,true);
        b.Padding=new Thickness(0);b.Height=b.Width=32;
        b.ToolTip=name;ToolTipService.SetInitialShowDelay(b,260);
        return b;
    }
    public static FrameworkElement IconLabel(Lucide icon,string title,Brush ink,double size=12)
    {
        var row=WithIcon(new ChatIcon(icon,ink,15),Text(title,ink,size,true),5);
        row.HorizontalAlignment=HorizontalAlignment.Center;
        return row;
    }
    public static Button Tap(Paint p,string title,Action action,bool primary=false,string? hint=null,Lucide? icon=null)
    {
        var ink=primary?p.PrimaryText:p.Accent;
        FrameworkElement label=icon is Lucide glyph?IconLabel(glyph,title,ink):Text(title,ink,12,true);
        label.HorizontalAlignment=HorizontalAlignment.Center;
        double pad=icon==null||primary?10:7;
        var surface=new Border{Background=primary?p.PrimaryFill:Brushes.Transparent,CornerRadius=new CornerRadius(8),
            Padding=new Thickness(pad,5,pad,5),Child=label};
        var b=Ui.Button(p,surface,hint??title,action,true);
        b.Padding=new Thickness(0);b.Height=32;
        if(hint!=null)b.ToolTip=hint;
        if(primary){
            // Keep the Stop button's warning color while the request is running.
            b.MouseEnter+=(_,_)=>{if(surface.Background==p.PrimaryFill)surface.Background=p.PrimaryHover;};
            b.MouseLeave+=(_,_)=>{if(surface.Background==p.PrimaryHover)surface.Background=p.PrimaryFill;};
        }
        return b;
    }
    public static Border Frame(Paint p,UIElement child,double pad=10,bool inset=true,double corner=11)=>new(){
        Child=child,Padding=new Thickness(pad),CornerRadius=new CornerRadius(corner),
        BorderBrush=p.Stroke,BorderThickness=new Thickness(1),Background=inset?p.Well:p.Panel
    };
    public static TextBox Field(Paint p,string name,bool lines=false,int length=200)
    {
        var box=new TextBox{Background=Brushes.Transparent,Foreground=p.Text,CaretBrush=p.Accent,SelectionBrush=p.Accent,
            SelectionOpacity=.25,BorderThickness=new Thickness(0),Padding=new Thickness(1,3,1,3),FontFamily=Paint.Sans,FontSize=14,
            AcceptsReturn=lines,TextWrapping=lines?TextWrapping.Wrap:TextWrapping.NoWrap,MaxLength=length,
            VerticalScrollBarVisibility=lines?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden};
        AutomationProperties.SetName(box,name);
        return box;
    }
    public static Border Input(Paint p,Control box)
    {
        var frame=Frame(p,box,7);
        box.GotKeyboardFocus+=(_,_)=>frame.BorderBrush=p.Accent;
        box.LostKeyboardFocus+=(_,_)=>frame.BorderBrush=p.Stroke;
        return frame;
    }
    public static DockPanel Line(UIElement main,params UIElement[] right)
    {
        var row=new DockPanel();
        foreach(var item in right.Reverse()){DockPanel.SetDock(item,Dock.Right);row.Children.Add(item);}
        row.Children.Add(main);return row;
    }
    public static StackPanel Group(params UIElement[] items)
    {
        var group=new StackPanel();
        foreach(var item in items)group.Children.Add(item);
        return group;
    }
    public static TextBlock Caption(Paint p,string label)
    {
        var txt=Text(label,p.Soft,11,true);
        txt.Margin=new Thickness(1,10,0,4);
        return txt;
    }
    public static DockPanel Caption(Paint p,string label,Lucide glyph)
    {
        var row=WithIcon(new ChatIcon(glyph,p.Soft,14),Text(label,p.Soft,11,true));
        row.Margin=new Thickness(1,10,0,4);
        return row;
    }
    public static Border Shell(Paint p,UIElement content)
    {
        var frame=Frame(p,content,0,false,17);
        if(!SystemParameters.HighContrast)frame.Resources[typeof(ScrollBar)]=MapleScrollTrack.StyleFor(p);
        frame.SnapsToDevicePixels=true;frame.UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(frame,TextFormattingMode.Display);
        return frame;
    }
}

// Leave scrolling, page commands and thumb sizing to the native WPF track.
internal sealed class MapleScrollTrack:Track
{
    static readonly ControlTemplate grip=Grip();
    static readonly ControlTemplate page=new(typeof(RepeatButton)){VisualTree=ClearSurface()};

    public MapleScrollTrack(){
        IsDirectionReversed=true;
        DecreaseRepeatButton=new RepeatButton{Template=page,Command=ScrollBar.PageUpCommand,Focusable=false};
        IncreaseRepeatButton=new RepeatButton{Template=page,Command=ScrollBar.PageDownCommand,Focusable=false};
        Thumb=new Thumb{Template=grip,Focusable=false};
    }
    static FrameworkElementFactory ClearSurface(){
        var surface=new FrameworkElementFactory(typeof(Border));
        surface.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        return surface;
    }
    static ControlTemplate Grip(){
        var hit=ClearSurface();
        var ink=new FrameworkElementFactory(typeof(Border),"Grip");
        ink.SetBinding(Border.BackgroundProperty,new Binding("Foreground"){
            RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(ScrollBar),1)});
        ink.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));
        ink.SetValue(FrameworkElement.WidthProperty,4d);
        ink.SetValue(UIElement.OpacityProperty,.52);
        hit.AppendChild(ink);
        var template=new ControlTemplate(typeof(Thumb)){VisualTree=hit};
        foreach(var property in new[]{UIElement.IsMouseOverProperty,Thumb.IsDraggingProperty}){
            var active=new Trigger{Property=property,Value=true};
            active.Setters.Add(new Setter(FrameworkElement.WidthProperty,6d,"Grip"));
            active.Setters.Add(new Setter(UIElement.OpacityProperty,property==Thumb.IsDraggingProperty?1d:.85,"Grip"));
            template.Triggers.Add(active);
        }
        return template;
    }
    internal static Style StyleFor(Paint paint){
        var track=new FrameworkElementFactory(typeof(MapleScrollTrack),"PART_Track");
        track.SetValue(FrameworkElement.MarginProperty,new Thickness(0,2,0,2));
        var template=new ControlTemplate(typeof(ScrollBar)){VisualTree=track};
        var vertical=new Trigger{Property=ScrollBar.OrientationProperty,Value=Orientation.Vertical};
        vertical.Setters.Add(new Setter(Control.TemplateProperty,template));
        vertical.Setters.Add(new Setter(FrameworkElement.MinWidthProperty,12d));
        vertical.Setters.Add(new Setter(FrameworkElement.WidthProperty,12d));
        vertical.Setters.Add(new Setter(Control.ForegroundProperty,paint.Accent));
        var style=new Style(typeof(ScrollBar));
        style.Triggers.Add(vertical);
        return style;
    }
}
