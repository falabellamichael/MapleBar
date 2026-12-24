using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    internal const int DefaultPanelWidth=426, MinPanelWidth=360;
    readonly Thumb resizeGrip=new(){Focusable=false,Cursor=Cursors.SizeWE};
    readonly DispatcherTimer resizePulse=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(65)};
    double availableWidth=SystemParameters.PrimaryScreenWidth-SideBar.ThicknessDip;
    double grabX;
    int startWidth;

    static void CompactAction(Button button,FrameworkElement row,string shortText="")
    {
        if(button.Content is not Border{Child:DockPanel label}||label.Children.Count!=2||
           label.Children[0] is not ChatIcon icon||label.Children[1] is not TextBlock caption)return;
        var normal=caption.Text;
        var margin=icon.Margin;
        row.SizeChanged+=(_,e)=>{
            if(!e.WidthChanged)return;
            bool small=e.NewSize.Width<380;
            bool iconOnly=small&&shortText.Length==0;
            caption.Text=small?shortText:normal;
            caption.Visibility=iconOnly?Visibility.Collapsed:Visibility.Visible;
            icon.Margin=iconOnly?new Thickness(0):margin;
        };
    }

    // Use logical pixels so the saved size survives scaling and monitor changes.
    // Leave a third of the screen for apps, preserving the default on small displays.
    internal static int PanelWidthFor(int requested,double available)
    {
        int space=Math.Max(1,(int)Math.Floor(available));
        int limit=Math.Min(space,Math.Max(DefaultPanelWidth,space*2/3));
        return Math.Clamp(requested,Math.Min(MinPanelWidth,limit),limit);
    }

    internal void FitWidth(double available)
    {
        if(available<=0)return;
        if(resizeGrip.IsDragging){
            if(Math.Abs(available-availableWidth)<1)return;
            resizeGrip.CancelDrag();
        }
        availableWidth=available;
        int fit=PanelWidthFor(prefs.SidePanelWidth,available);
        if(Width==fit)return;
        Width=fit;
        bar.ReserveSide();
    }

    Grid Resizable(Border frame)
    {
        var root=new Grid{UseLayoutRounding=true,SnapsToDevicePixels=true};
        root.Children.Add(frame);
        // The grip sits on the edge that opens away from the launcher: the inner
        // edge of the panel, right for a left rail and left for a right rail.
        bool right=prefs.SidebarRight;
        var edge=new Grid{Width=10,HorizontalAlignment=right?HorizontalAlignment.Left:HorizontalAlignment.Right};
        var line=new Border{Width=2,HorizontalAlignment=right?HorizontalAlignment.Left:HorizontalAlignment.Right,Background=p.Accent};
        var handle=new Border{Width=3,Height=38,CornerRadius=new CornerRadius(2),Background=p.Soft};
        var hit=new FrameworkElementFactory(typeof(Border));
        hit.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        resizeGrip.Template=new ControlTemplate(typeof(Thumb)){VisualTree=hit};
        resizeGrip.ToolTip="Drag to resize · Double-click to reset · Esc to cancel";
        AutomationProperties.SetName(resizeGrip,"Resize side panel");
        AutomationProperties.SetHelpText(resizeGrip,(string)resizeGrip.ToolTip);
        edge.Children.Add(line);edge.Children.Add(handle);edge.Children.Add(resizeGrip);
        root.Children.Add(edge);
        void Highlight(){
            bool active=resizeGrip.IsDragging||resizeGrip.IsMouseOver;
            line.Opacity=resizeGrip.IsDragging?1:active?.65:0;
            handle.Opacity=active?1:.42;
            handle.Background=active?p.Accent:p.Soft;
        }
        Highlight();
        resizeGrip.MouseEnter+=(_,_)=>Highlight();
        resizeGrip.MouseLeave+=(_,_)=>Highlight();
        resizeGrip.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount!=2)return;
            e.Handled=true;
            CommitWidth(DefaultPanelWidth);
        };
        // The Thumb moves with the inner edge. Reference the launcher-side edge
        // instead of accumulating relative deltas from a moving control. Use
        // screen coordinates: on a right rail the panel's own left edge moves as
        // the width changes, so panel-relative X would feed back into the drag.
        double ScreenX()=>PointToScreen(Mouse.GetPosition(this)).X/VisualTreeHelper.GetDpi(this).DpiScaleX;
        resizeGrip.DragStarted+=(_,_)=>{BeginResize(ScreenX());Highlight();};
        resizeGrip.DragDelta+=(_,_)=>ResizeTo(ScreenX());
        resizeGrip.DragCompleted+=(_,e)=>{EndResize(e.Canceled);Highlight();};
        // A right-rail drag tracks the pointer against the fixed launcher edge.
        // Width grows as the pointer moves left, so the delta is inverted in ResizeTo.
        resizePulse.Tick+=(_,_)=>{resizePulse.Stop();bar.ReserveSide();};
        return root;
    }

    void BeginResize(double x)
    {
        startWidth=(int)Width;
        grabX=x;
        ToolTipService.SetIsEnabled(resizeGrip,false);
    }
    void ResizeTo(double x)
    {
        // On a right rail the inner edge moves toward the launcher as the drag
        // travels left, so the delta is inverted.
        double delta=x-grabX;
        int next=PanelWidthFor(startWidth+(int)Math.Round(prefs.SidebarRight?-delta:delta),availableWidth);
        if(Width==next)return;
        Width=next;
        // A right rail anchors the panel to the rail, so keep its left edge in
        // place as the width changes.
        if(prefs.SidebarRight)bar.AnchorPanel();
        // Reflow this window immediately, but coalesce expensive desktop moves.
        if(prefs.Pinned&&!resizePulse.IsEnabled)resizePulse.Start();
    }
    void EndResize(bool canceled)
    {
        resizePulse.Stop();
        ToolTipService.SetIsEnabled(resizeGrip,true);
        if(canceled||Width==startWidth){
            Width=startWidth;
            bar.ReserveSide();
            if(prefs.SidebarRight)bar.AnchorPanel();
        }else CommitWidth((int)Width);
    }
    void CommitWidth(int width)
    {
        Width=PanelWidthFor(width,availableWidth);
        bar.ReserveSide();
        if(prefs.SidebarRight)bar.AnchorPanel();
        if(prefs.SidePanelWidth==width)return;
        prefs.SidePanelWidth=width;
        SavePrefs();
    }
}
