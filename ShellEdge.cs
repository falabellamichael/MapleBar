using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace MapleBar;

// Prefer native appbars. RustyFiles in shell mode has no Explorer to handle them.
internal sealed class ShellEdge : IDisposable
{
    internal const int ThicknessDip=24;
    [StructLayout(LayoutKind.Sequential)]
    internal struct Box
    {
        public int L, T, R, B;
        public readonly int Width => R - L;
        public readonly int Height => B - T;
        public override readonly string ToString() => $"{L},{T} {Width}x{Height}";
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Box Screen, Work; public int Flags; }
    [StructLayout(LayoutKind.Sequential)]
    private struct AppbarData
    {
        public int Size;
        public nint Window;
        public uint Message, Edge;
        public Box Area;
        public nint Param;
    }
    [DllImport("user32")] static extern nint MonitorFromPoint(long point, int flags);
    [DllImport("user32", EntryPoint="GetMonitorInfoW")] static extern bool MonitorDetails(nint monitor, ref MonitorInfo info);
    [DllImport("user32")] internal static extern uint GetDpiForSystem();
    [DllImport("user32")] static extern uint GetDpiForWindow(nint window);
    [DllImport("user32")] static extern bool GetWindowRect(nint hwnd, out Box rect);
    [DllImport("user32")] static extern bool SetWindowPos(nint hwnd, nint insertAfter, int x, int y, int width, int height, int flags);
    [DllImport("user32")] static extern bool RegisterHotKey(nint h, int id, uint mods, uint key);
    [DllImport("user32")] static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string message);
    [DllImport("shell32")] static extern nuint SHAppBarMessage(uint msg, ref AppbarData data);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern nint FindWindow(string className,string? title);
    [DllImport("user32")] static extern nint GetShellWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint window,out int pid);
    [DllImport("user32",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool SetWorkArea(uint action,uint param,ref Box area,uint flags);
    [DllImport("user32",EntryPoint="SendNotifyMessageW")] static extern bool Notify(nint window,uint message,nuint param,nint data);
    const uint SetWork=0x002f, SettingChange=0x001A;
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(nint h,int k,ref int v,int size);
    [DllImport("user32",EntryPoint="GetWindowLongPtrW")] static extern nint GetStyle(nint h,int k);
    [DllImport("user32",EntryPoint="SetWindowLongPtrW")] static extern nint SetStyle(nint h,int k,nint v);
    const uint New=0, Remove=1, Query=2, Set=3, Activate=6, Changed=9;
    const int NoActivate=0x10, NoResizeMove=3;
    const int KeyId=0x4d42;
    readonly nint hwnd;
    readonly HwndSource source;
    readonly Action? focus;
    readonly int leftWidth;
    int pinnedWidth;
    Box? reserved;
    readonly uint callback=RegisterWindowMessage("MapleBar.AppBarCallback");
    readonly uint taskbar=RegisterWindowMessage("TaskbarCreated");
    readonly DispatcherTimer move;
    bool registered, refreshRegistration, changing, behind, disposed;
    internal bool RustyFiles {get;private set;}
    internal event Action? Attached;
    internal bool Waiting=>!registered&&!RustyFiles;
    internal string DockMode=>RustyFiles?(rustyArea.Reserve?"RustyFiles reserved":"RustyFiles overlay"):registered?"appbar":"waiting for tray";
    public bool HasHotkey {get;private set;}
    public int Height => (int)Math.Round(ThicknessDip * GetDpiForWindow(hwnd)/96d);
    public Box Bounds { get { GetWindowRect(hwnd,out var b);return b; } }
    public static (Box Screen, Box Work) Primary()
    {
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(!MonitorDetails(MonitorFromPoint(0,1),ref info))throw new InvalidOperationException("No primary screen");
        return (info.Screen,info.Work);
    }
    // The panel lives inside the reserved edge. Ordinary windows are shifted
    // out of that area by Windows when the user presses Pin.
    internal static void MarkToolWindow(Window window)
    {
        var h=new WindowInteropHelper(window).Handle;
        SetStyle(h,-20,(GetStyle(h,-20)|0x80)&~0x40000); // WS_EX_TOOLWINDOW, no WS_EX_APPWINDOW
    }
    public ShellEdge(Window w,Action? focus=null,int leftWidth=0)
    {
        this.focus=focus;
        this.leftWidth=leftWidth;
        hwnd=new WindowInteropHelper(w).Handle;
        source=HwndSource.FromHwnd(hwnd)!;
        MarkToolWindow(w);
        int straight=1, noBorder=-2;
        DwmSetWindowAttribute(hwnd,33,ref straight,4);
        DwmSetWindowAttribute(hwnd,34,ref noBorder,4);
        move=new DispatcherTimer(DispatcherPriority.Background,w.Dispatcher){Interval=TimeSpan.FromMilliseconds(160)};
        move.Tick+=(_,_)=>{
            move.Stop();
            if(disposed)return;
            if(refreshRegistration){
                // TaskbarCreated can arrive while Explorer still owns the old
                // reservation. ABM_NEW would reject the duplicate window.
                refreshRegistration=false;
                if(!RustyFiles || !RustyShell())Unregister();
            }
            Register();
            Place();
        };
        source.AddHook(Callback);
        Register();
        Place();
        HasHotkey=focus!=null&&RegisterHotKey(hwnd,KeyId,0x4009,0x4A); // previous dock's Win+Alt+J
    }
    AppbarData Data()=>new(){Size=Marshal.SizeOf<AppbarData>(),Window=hwnd,Message=callback,Edge=leftWidth>0?0u:1u};
    internal void Refit()
    {
        if(disposed)return;
        // Windows can lose the reservation without moving the bar itself.
        // Only an explicit refit should bypass the normal SETPOS deduplication.
        reserved=null;
        Register();
        Place();
    }
    public void ReservePanel(int width)
    {
        if(disposed||leftWidth==0||width==pinnedWidth)return;
        pinnedWidth=width;
        if(changing)move.Start();
        else Place();
    }
    void Register()
    {
        if(registered||RustyFiles)return;
        var d=Data();
        registered=SHAppBarMessage(New,ref d)!=0;
        if(!registered&&RustyShell()){
            RustyFiles=true;
            if(leftWidth>0)rustySide=this;else rustyTop=this;
        }
        // A tray can still be starting at sign-in. Keep the windows alive.
        move.Interval=TimeSpan.FromMilliseconds(Waiting?2000:160);
        if(Waiting)move.Start();
        else{Attached?.Invoke();Attached=null;}
    }
    void Unregister()
    {
        if(RustyFiles){
            RustyFiles=false;
            if(leftWidth>0)rustySide=null;else rustyTop=null;
            LayoutRusty();
        }
        if(!registered)return;
        registered=false;
        reserved=null;
        var d=Data();
        SHAppBarMessage(Remove,ref d);
    }
    void Place()
    {
        if(RustyFiles){LayoutRusty();return;}
        if(changing||!registered)return;
        changing=true;
        try{
            var display=Primary();
            var d=Data();d.Area=display.Screen;
            double scale=GetDpiForWindow(hwnd)/96d;
            int width=(int)Math.Round((leftWidth+pinnedWidth)*scale);
            if(leftWidth>0)d.Area.R=d.Area.L+width;
            else d.Area.B=d.Area.T+Height;
            SHAppBarMessage(Query,ref d);
            if(leftWidth>0){
                d.Area.R=d.Area.L+width;
                d.Area.T=Math.Max(d.Area.T,display.Work.T);
                d.Area.B=Math.Min(d.Area.B,display.Work.B);
            }else d.Area.B=d.Area.T+Height;
            // Explorer notifies the other edge on each SETPOS. A stable rectangle
            // must not cause the two bars to keep renegotiating one another.
            if(!d.Area.Equals(reserved)){
                SHAppBarMessage(Set,ref d);
                reserved=d.Area;
            }
            var b=d.Area;
            // When pinned, the panel occupies the rest of the reserved width.
            if(leftWidth>0)b.R=b.L+(int)Math.Round(leftWidth*scale);
            Position(b);
        }finally{changing=false;}
    }
    void Position(Box b)
    {
        if(b.Width>0 && b.Height>0 && !b.Equals(Bounds))
            SetWindowPos(hwnd,behind?1:-1,b.L,b.T,b.Width,b.Height,NoActivate);
    }
    static string? Owner(nint window)
    {
        if(window==0||GetWindowThreadProcessId(window,out int pid)==0)return null;
        try{
            using var process=System.Diagnostics.Process.GetProcessById(pid);
            return process.ProcessName.ToLowerInvariant();
        }catch(Exception e)when(e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){return null;}
    }
    static bool RustyShell()
    {
        if(Owner(FindWindow("Shell_TrayWnd",null))!="rustyfiles")return false;
        var shell=GetShellWindow();
        return shell==0||Owner(shell) is "rustyfiles" or "shellappruntime";
    }

    // The two edges share one session-only reservation. Keep the shell's current
    // right/bottom and undo only coordinates that are still ours on reflow/quit.
    static ShellEdge? rustyTop,rustySide;
    // Read the inherited switch, not the registry. Changing it for the next
    // sign-in does not stop a running RustyFiles host from setting its own area.
    static readonly RustyArea rustyArea=new(Environment.GetEnvironmentVariable("RUSTYFILES_SET_WORKAREA")?.Trim()=="0");
    static bool arranging;
    internal sealed class RustyArea(bool reserve)
    {
        Box before;
        Box? applied;
        long lastWrite;
        public bool Reserve {get;private set;}=reserve;
        internal Box Fit(Box work,int top,int left,Func<Box,bool> set)
        {
            if(!Reserve)return work;
            var area=work;
            if(applied is { } last){
                if(work.L==last.L)area.L=before.L;
                if(work.T==last.T)area.T=before.T;
                // A host already running with the old setting can reclaim both
                // edges. Yield instead of broadcasting an endless resize loop.
                if(work.L==before.L&&work.T==before.T&&Environment.TickCount64-lastWrite<3000){
                    Reserve=false;
                    applied=null;
                    return work;
                }
            }
            var target=area;
            target.T+=top;
            target.L+=left;
            if(!target.Equals(work)&&target.Width>0&&target.Height>0&&set(target)){
                before=area;
                applied=target;
                lastWrite=Environment.TickCount64;
            }
            if(top==0&&left==0)applied=null;
            return area;
        }
    }
    static DispatcherOperation? pendingNotice;
    static void NotifyArea()
    {
        pendingNotice=null;
        Notify(0xffff,SettingChange,SetWork,0);
    }
    static bool SetRustyArea(Box target)
    {
        // Session only. Coalesce top, rail and panel into one notification
        // after layout. Flush immediately when the last window closes.
        if(!RustyShell()||!SetWorkArea(SetWork,0,ref target,0))return false;
        if(rustyTop==null&&rustySide==null){
            pendingNotice?.Abort();
            NotifyArea();
        }else pendingNotice??=Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,NotifyArea);
        return true;
    }
    static void LayoutRusty()
    {
        if(arranging)return;
        arranging=true;
        try{
            int top=rustyTop?.Height??0;
            int rail=rustySide?.Height??0;
            int panel=rustySide is { } side?(int)Math.Round(side.pinnedWidth*GetDpiForWindow(side.hwnd)/96d):0;
            var area=rustyArea.Fit(Primary().Work,top,rail+panel,SetRustyArea);
            rustyTop?.Position(new Box{L=area.L,T=area.T,R=area.R,B=area.T+top});
            rustySide?.Position(new Box{L=area.L,T=area.T+top,R=area.L+rail,B=area.B});
        }finally{arranging=false;}
    }
    nint Callback(nint h,int msg,nint w,nint l,ref bool handled)
    {
        if(disposed)return 0;
        if(msg==callback){
            if(w==1 && !changing)move.Start(); // ABN_POSCHANGED
            if(w==2){
                behind=l!=0;
                SetWindowPos(h,behind?1:-1,0,0,0,0,NoResizeMove|NoActivate);
            }
        }else if(msg==taskbar){
            refreshRegistration=true;move.Start();
            RustyTheme.OnTaskbarCreated();
        }
        else if(msg==0x007E||msg==0x02E0||(RustyFiles&&!arranging&&msg==SettingChange&&w==SetWork)){move.Start();}
        else if(msg==0x0312 && w==KeyId && focus!=null){source.Dispatcher.BeginInvoke(focus);handled=true;}
        else if(registered && !changing && (msg==0x0006||msg==0x0047)){
            var d=Data();
            SHAppBarMessage(msg==0x0006?Activate:Changed,ref d);
        }
        return 0;
    }
    public void Dispose()
    {
        if(disposed)return;
        disposed=true;
        move.Stop();
        if(HasHotkey)UnregisterHotKey(hwnd,KeyId);
        Unregister();
        source.RemoveHook(Callback);
    }
}
