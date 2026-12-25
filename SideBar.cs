using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MapleBar;

// The narrow launcher has its own Explorer registration and remains visible
// when both panels are closed. The top clock keeps its own compact calendar.
internal sealed class SideBar : Window
{
    internal const int ThicknessDip=ShellEdge.ThicknessDip;
    internal readonly Grid Face=new(){UseLayoutRounding=true,SnapsToDevicePixels=true,ClipToBounds=true};
    readonly Action<Emblem> launch;
    readonly ShellEdge.Side side;
    readonly List<Button> buttons=[];
    readonly Dictionary<Emblem,Border> marks=[];
    LauncherArt.Badge date=null!;
    ShellEdge? edge;
    internal bool Right=>side==ShellEdge.Side.Right;
    internal ShellEdge.Box? Bounds=>edge?.Bounds;
    internal void Refit()=>edge?.Refit();
    internal void EnsureZOrder(bool force=false)=>edge?.EnsureZOrder(force);
    internal void Reserve(int panelWidth)=>edge?.ReservePanel(panelWidth);
    internal void RefreshDay()=>date.Refresh();
    internal void FocusFirst(){Activate();buttons[0].Focus();}

    internal SideBar(Paint p,bool artwork,Action<Emblem> open,bool right=false)
    {
        launch=open;side=right?ShellEdge.Side.Right:ShellEdge.Side.Left;
        Title="Maple sidebar";Width=ThicknessDip;Height=SystemParameters.WorkArea.Height;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        Left=right?SystemParameters.PrimaryScreenWidth-ThicknessDip:0;Top=SystemParameters.WorkArea.Top;
        ShowActivated=false;ShowInTaskbar=false;Topmost=true;
        Content=Face;
        StyleBar(p,artwork);
        SourceInitialized+=(_,_)=>edge=new ShellEdge(this,null,side);
        Closing+=(_,_)=>edge?.Dispose();
        PreviewKeyDown+=(_,e)=>{
            if(e.Key is not (Key.Down or Key.Up))return;
            int index=buttons.FindIndex(b=>b.IsKeyboardFocusWithin);
            buttons[(index+(e.Key==Key.Up?-1:1)+buttons.Count)%buttons.Count].Focus();
            e.Handled=true;
        };
        KeyboardNavigation.SetTabNavigation(Face,KeyboardNavigationMode.Cycle);
    }

    internal void StyleBar(Paint p,bool artwork)
    {
        Background=p.Panel;
        Face.Children.Clear();buttons.Clear();marks.Clear();
        Face.Background=p.Scenic?new DrinkArt(p).Background(90):
            p.Tokyo?Paint.Blend(90,"#17183F","#0E102B","#131331","#222052"):
            artwork&&!p.Sakura?p.Night?Paint.Blend(90,"#422837","#2B202B","#34222F","#603348"):
            Paint.Blend(90,"#FFE0BF","#FFF5E5","#FFF4E3","#FFD5AE"):p.Panel;
        if(artwork)Face.Children.Add(new Hills(p,Right){Height=250*ThicknessDip/48d,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false});
        // The boundary line faces the panel: right edge on the left rail, left edge on the right rail.
        Face.Children.Add(new Border{BorderBrush=p.Stroke,BorderThickness=Right?new Thickness(1,0,0,0):new Thickness(0,0,1,0),IsHitTestVisible=false});
        var stack=new StackPanel{Margin=new Thickness(0,3,0,0)};
        Face.Children.Add(stack);
        void Add(Emblem kind,string label)
        {
            var icon=p.Badge(kind,20);
            if(kind==Emblem.Calendar)date=icon;
            var button=Ui.Button(p,icon,label,()=>launch(kind));
            button.Height=32;button.Width=ThicknessDip;button.Padding=new Thickness(0);
            ToolTipService.SetPlacement(button,Right?PlacementMode.Left:PlacementMode.Right);
            var row=new Grid{Height=button.Height};
            var mark=new Border{Height=28,Background=p.Sakura||p.Tokyo||p.Scenic?p.Tint:p.Panel,CornerRadius=new CornerRadius(5),Visibility=Visibility.Hidden};
            var line=new Border{Width=2,Height=16,HorizontalAlignment=Right?HorizontalAlignment.Right:HorizontalAlignment.Left,
                Background=p.Accent,CornerRadius=Right?new CornerRadius(2,0,0,2):new CornerRadius(0,2,2,0)};
            line.SetBinding(VisibilityProperty,new System.Windows.Data.Binding("Visibility"){Source=mark});
            marks.Add(kind,mark);buttons.Add(button);
            row.Children.Add(mark);row.Children.Add(line);row.Children.Add(button);stack.Children.Add(row);
        }
        Add(Emblem.Assistant,"Maple AI");
        Add(Emblem.Calendar,"Calendar");
        stack.Children.Add(new Border{Width=14,Height=1,Background=p.Stroke,Margin=new Thickness(0,3,0,3)});
        Add(Emblem.Notes,"New note");
    }
    internal void Select(Emblem? active)
    {
        foreach(var (key,mark) in marks)mark.Visibility=key==active?Visibility.Visible:Visibility.Hidden;
    }

    sealed class Hills(Paint p,bool right):FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            // Mirror the scenery so the composition faces the panel on either edge.
            if(right){
                dc.PushTransform(new ScaleTransform(-1,1,ActualWidth/2,0));
                dc.PushTransform(new TranslateTransform(ActualWidth,0));
            }
            try{
                Draw(dc);
            }finally{
                if(right){dc.Pop();dc.Pop();}
            }
        }
        void Draw(DrawingContext dc)
        {
            if(p.Scenic){new DrinkArt(p).Side(dc,ActualWidth,ActualHeight);return;}
            if(p.Tokyo){TokyoArt.Side(dc,ActualWidth,ActualHeight);return;}
            if(p.Sakura){new SakuraArt(p).Side(dc,ActualWidth,ActualHeight);return;}
            dc.PushTransform(new ScaleTransform(ActualWidth/48,ActualHeight/250));
            bool night=p.Night;
            Panorama.Maple(dc,16,38,9,-19,false);
            Panorama.Maple(dc,31,70,14,26,true);
            Panorama.Maple(dc,13,89,6,-38,false);
            var sun=new Point(28,166);
            dc.DrawEllipse(Paint.Ink("#3AFFDE99"),null,sun,19,19);
            dc.DrawEllipse(Paint.Ink(night?"#FFD083":"#FFFBE1"),null,sun,12,12);
            void Ridge(string path,string day,string dusk)=>dc.DrawGeometry(Paint.Ink(night?dusk:day),null,Geometry.Parse(path+" V250 H0 Z"));
            Ridge("M0 167 L13 156 29 179 37 181 48 168","#F0A06E","#B86364");
            Ridge("M0 180 L14 188 27 183 48 164","#D47454","#824159");
            Ridge("M0 173 L17 190 26 194 48 186","#98424A","#4F2B47");
            Ridge("M0 201 L15 199 28 204 48 202","#FFC782","#9D5461");
            Ridge("M0 198 L13 202 5 212 28 217 15 229 48 215","#793341","#311E34");
            var trees=Paint.Ink(night?"#22192B":"#522437");
            foreach(var (x,y) in new[]{(2,179),(10,194),(38,203),(46,189)}){
                dc.PushTransform(new TranslateTransform(x,y));
                dc.DrawGeometry(trees,null,Geometry.Parse("M0 0 L-4 16 -2 15 -7 29 -4 27 -10 42 10 42 4 27 7 29 2 15 4 16Z"));
                dc.Pop();
            }
            Ridge("M0 214 L13 223 22 234 48 219","#522437","#22192B");
            dc.Pop();
        }
    }
}
