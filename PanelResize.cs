using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace MapleBar;

internal sealed partial class MapleDesk
{
    internal const int DefaultPanelWidth=426, MinPanelWidth=360, GripWidth=16;
    [StructLayout(LayoutKind.Sequential)]
    struct CursorPoint { public int X, Y; }
    [DllImport("user32")] static extern bool GetCursorPos(out CursorPoint point);
    [DllImport("user32")] static extern bool SetWindowPos(nint hwnd,nint insertAfter,int x,int y,int width,int height,int flags);
    const int SwpNoZOrder=0x0004, SwpNoActivate=0x0010;

    readonly Thumb resizeGrip=new(){Focusable=false,Cursor=Cursors.SizeWE};
    readonly DispatcherTimer resizePulse=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(110)};
    Grid? resizeEdge;
    Border? resizeLine, resizeTint, resizeHandle, widthBadge;
    TextBlock? widthReadout;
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
            // Ignore minor work-area jitter while dragging; only cancel on a real display change.
            if(Math.Abs(available-availableWidth)<24)return;
            resizeGrip.CancelDrag();
        }
        availableWidth=available;
        int fit=PanelWidthFor(prefs.SidePanelWidth,available);
        if(Width==fit)return;
        ApplyWidth(fit);
        bar.ReserveSide();
    }

    internal void SyncResizeEdge(bool right)
    {
        var edgeAlign=right?HorizontalAlignment.Left:HorizontalAlignment.Right;
        if(resizeEdge!=null)resizeEdge.HorizontalAlignment=edgeAlign;
        if(resizeLine!=null)resizeLine.HorizontalAlignment=edgeAlign;
        if(widthBadge!=null){
            widthBadge.HorizontalAlignment=edgeAlign;
            widthBadge.Margin=right?new Thickness(GripWidth+6,0,0,0):new Thickness(0,0,GripWidth+6,0);
        }
    }

    Grid Resizable(Border frame)
    {
        var root=new Grid{UseLayoutRounding=true,SnapsToDevicePixels=true};
        root.Children.Add(frame);
        // The grip sits on the edge that opens away from the launcher: the inner
        // edge of the panel, right for a left rail and left for a right rail.
        resizeEdge=new Grid{Width=GripWidth};
        resizeTint=new Border{Background=p.Accent,IsHitTestVisible=false};
        resizeLine=new Border{Width=2,Background=p.Accent,IsHitTestVisible=false};
        resizeHandle=new Border{Width=4,Height=56,CornerRadius=new CornerRadius(2),Background=p.Soft,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
        widthReadout=Ui.Text("",p.Text,11,true);
        widthBadge=new Border{
            Child=widthReadout,Background=p.Panel,BorderBrush=p.Accent,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(7),Padding=new Thickness(7,3,7,3),
            VerticalAlignment=VerticalAlignment.Center,Visibility=Visibility.Collapsed,IsHitTestVisible=false
        };
        var hit=new FrameworkElementFactory(typeof(Border));
        hit.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        resizeGrip.Template=new ControlTemplate(typeof(Thumb)){VisualTree=hit};
        resizeGrip.ToolTip="Drag to resize · Double-click to reset · Esc to cancel";
        AutomationProperties.SetName(resizeGrip,"Resize side panel");
        AutomationProperties.SetHelpText(resizeGrip,(string)resizeGrip.ToolTip);
        resizeEdge.Children.Add(resizeTint);
        resizeEdge.Children.Add(resizeLine);
        resizeEdge.Children.Add(resizeHandle);
        resizeEdge.Children.Add(resizeGrip);
        root.Children.Add(resizeEdge);
        root.Children.Add(widthBadge);
        SyncResizeEdge(prefs.SidebarRight);
        void Highlight(){
            bool dragging=resizeGrip.IsDragging;
            bool active=dragging||resizeGrip.IsMouseOver;
            resizeTint.Opacity=dragging?.14:active?.08:0;
            resizeLine.Opacity=dragging?1:active?.75:0;
            resizeHandle.Opacity=active?1:.58;
            resizeHandle.Height=dragging?72:active?64:56;
            resizeHandle.Background=active?p.Accent:p.Soft;
            widthBadge.Visibility=dragging?Visibility.Visible:Visibility.Collapsed;
            if(dragging)widthReadout.Text=$"{(int)Math.Round(Width)} px";
        }
        Highlight();
        resizeGrip.MouseEnter+=(_,_)=>Highlight();
        resizeGrip.MouseLeave+=(_,_)=>Highlight();
        resizeGrip.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount!=2)return;
            e.Handled=true;
            CommitWidth(DefaultPanelWidth);
        };
        // Read the hardware cursor position in screen coordinates so moving the
        // panel on a right rail never feeds back into the drag delta.
        double ScreenX(){
            double scale=VisualTreeHelper.GetDpi(this).DpiScaleX;
            if(GetCursorPos(out var pt))return pt.X/scale;
            return PointToScreen(Mouse.GetPosition(this)).X/scale;
        }
        resizeGrip.DragStarted+=(_,_)=>{BeginResize(ScreenX());Highlight();};
        resizeGrip.DragDelta+=(_,_)=>{ResizeTo(ScreenX());if(widthReadout!=null)widthReadout.Text=$"{(int)Math.Round(Width)} px";};
        resizeGrip.DragCompleted+=(_,e)=>{EndResize(e.Canceled);Highlight();};
        // A right-rail drag tracks the pointer against the fixed launcher edge.
        // Width grows as the pointer moves left, so the delta is inverted in ResizeTo.
        resizePulse.Tick+=(_,_)=>{resizePulse.Stop();bar.ReserveSide();};
        return root;
    }

    void ApplyWidth(int next)
    {
        // When the window is live and anchored to a rail, move and resize in a
        // single Win32 call so a right-rail drag never flickers over the rail.
        if(IsVisible&&PresentationSource.FromVisual(this)!=null&&bar.PanelFrameFor(next) is { } frame){
            var hwnd=new WindowInteropHelper(this).Handle;
            if(hwnd!=0){
                SetWindowPos(hwnd,0,frame.L,frame.T,frame.Width,frame.Height,SwpNoZOrder|SwpNoActivate);
                if(Math.Abs(Width-next)<=1)return;
            }
        }
        Width=next;
        if(prefs.SidebarRight)bar.AnchorPanel();
    }

    void BeginResize(double x)
    {
        startWidth=(int)Math.Round(Width);
        grabX=x;
        ToolTipService.SetIsEnabled(resizeGrip,false);
    }
    void ResizeTo(double x)
    {
        // On a right rail the inner edge moves toward the launcher as the drag
        // travels left, so the delta is inverted.
        double delta=x-grabX;
        int next=PanelWidthFor(startWidth+(int)Math.Round(prefs.SidebarRight?-delta:delta),availableWidth);
        if(Math.Abs(Width-next)<.5)return;
        ApplyWidth(next);
        // Reflow this window immediately, but coalesce expensive desktop moves.
        if(prefs.Pinned&&!resizePulse.IsEnabled)resizePulse.Start();
    }
    void EndResize(bool canceled)
    {
        resizePulse.Stop();
        ToolTipService.SetIsEnabled(resizeGrip,true);
        int current=(int)Math.Round(Width);
        if(canceled||current==startWidth){
            ApplyWidth(startWidth);
            bar.ReserveSide();
        }else CommitWidth(current);
    }
    void CommitWidth(int width)
    {
        int fit=PanelWidthFor(width,availableWidth);
        ApplyWidth(fit);
        bar.ReserveSide();
        if(prefs.SidePanelWidth==fit)return;
        prefs.SidePanelWidth=fit;
        SavePrefs();
    }
}
