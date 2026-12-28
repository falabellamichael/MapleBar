using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace MapleBar;

internal enum BarTheme { MapleSunset, MapleDusk, SakuraLight, SakuraDark, TokyoNight, PepsiLight, CocaColaDark, IcedCappLight, EspressoDark, LemonadeLight, PoisonDartFrog }

internal sealed class Paint(BarTheme theme)
{
    public BarTheme Theme=>theme;
    public bool Night=>IsNight(theme);
    internal static bool IsNight(BarTheme theme)=>theme is BarTheme.MapleDusk or BarTheme.SakuraDark or BarTheme.TokyoNight or BarTheme.CocaColaDark or BarTheme.EspressoDark or BarTheme.PoisonDartFrog;
    public bool Sakura=>theme is BarTheme.SakuraLight or BarTheme.SakuraDark;
    public bool Tokyo=>theme==BarTheme.TokyoNight;
    public bool Soda=>theme is BarTheme.PepsiLight or BarTheme.CocaColaDark;
    public bool Coffee=>theme is BarTheme.IcedCappLight or BarTheme.EspressoDark;
    public bool Nature=>theme is BarTheme.LemonadeLight or BarTheme.PoisonDartFrog;
    public bool Scenic=>Soda||Coffee||Nature;
    public string Name=>theme switch{
        BarTheme.LemonadeLight=>"Lemonade Light", BarTheme.PoisonDartFrog=>"Poison Dart Frog",
        BarTheme.PepsiLight=>"Pepsi Light", BarTheme.CocaColaDark=>"Coca-Cola Dark",
        BarTheme.IcedCappLight=>"Iced Capp Light", BarTheme.EspressoDark=>"Espresso Dark",
        BarTheme.TokyoNight=>"Tokyo Night", BarTheme.SakuraLight=>"Sakura Light", BarTheme.SakuraDark=>"Sakura Dark",
        BarTheme.MapleSunset=>"Maple Sunset", BarTheme.MapleDusk=>"Maple Dusk",
        _=>throw new ArgumentOutOfRangeException(nameof(theme))
    };
    public bool Matches(Options options)=>theme==options.Theme;
    public LauncherArt.Badge Badge(Emblem kind,double size=20)=>LauncherArt.Icon(this,kind,size);
    ControlTemplate? launcherTemplate,menuTemplate;
    internal ControlTemplate ButtonStyle(bool menu)=>menu?
        menuTemplate??=Ui.ButtonTemplate(this,true):launcherTemplate??=Ui.ButtonTemplate(this,false);
    public static SolidColorBrush Ink(string hex)
    {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
    }
    // Keep each theme's interface colors and six graph channels together.
    sealed record Colors(string Text,string Soft,string Accent,string Stroke,string Panel,string Tint,string Hover,string Well,params string[] Plots);
    static readonly Dictionary<BarTheme,Colors> colors=new(){
        [BarTheme.MapleSunset]=new("#38222A","#75463B","#A73911","#E5B99C","#FFF8EE","#FFE6D0","#1AA13F12","#FFF1E1",
            "#BB4619","#AF2D5A","#126E71","#765197","#1F547C","#A6480B"),
        [BarTheme.MapleDusk]=new("#FFF1DE","#E2BDAD","#FFB26D","#735062","#2B202B","#49303D","#2BFFCEAA","#382632",
            "#FFAF63","#FF929A","#76DEDB","#D5AEFF","#98CBFF","#F5AB78"),
        [BarTheme.SakuraLight]=new("#221D29","#605560","#A51C50","#E2D6DF","#FFFFFF","#FCE4EE","#14B02258","#FCF6F9",
            "#B42E61","#7F3460","#464464","#6A3758","#334A62","#9A184C"),
        [BarTheme.SakuraDark]=new("#FFFFFF","#C9C9C9","#FFFFFF","#535353","#070707","#303030","#29FFFFFF","#191919",
            "#FFFFFF","#E3E3E3","#C9C9C9","#EEEEEE","#FFFFFF","#DADADA"),
        [BarTheme.TokyoNight]=new("#F3F3FF","#B6BAEC","#B9ABFF","#494981","#10112C","#343361","#339395FF","#1C1D42",
            "#58E5FF","#FF80BC","#C0A1FF","#829EFF","#63F3D9","#FFABDB"),
        [BarTheme.PepsiLight]=new("#071D47","#38557A","#0649AB","#9EC5E8","#F6FBFF","#D9ECFF","#191950B7","#EAF5FF",
            "#0758B7","#C81840","#006776","#573FA3","#143E87","#A42A51"),
        [BarTheme.CocaColaDark]=new("#FFF3EB","#E3B6B9","#FF6A71","#75313C","#180D12","#51202B","#32FF6875","#2B131B",
            "#FF6465","#FFAB82","#FFDEAE","#E1A9FF","#FF91B1","#FFCF69"),
        [BarTheme.IcedCappLight]=new("#3B3227","#6B5C49","#7A5C35","#DECCB1","#FFFFFF","#F3E7D3","#1AAB844A","#FCF9F4",
            "#866237","#8B435C","#136963","#684E82","#366076","#805B2A"),
        // SignalThemes editor and selection colors, with darker gold for small light-mode text.
        [BarTheme.LemonadeLight]=new("#181514","#713F12","#895600","#E2C846","#FEFCE8","#FEF08A","#24EAB308","#FEF9C3",
            "#895600","#B23144","#047158","#235999","#166534","#943E10"),
        [BarTheme.PoisonDartFrog]=new("#E0F7FA","#80BAC8","#00F0FF","#205267","#040A10","#0C2939","#2200F0FF","#0A1C29",
            "#00F0FF","#FF5D81","#39FF14","#FFE600","#38BDF8","#80DEEA"),
        [BarTheme.EspressoDark]=new("#FFF0DA","#DEBA96","#F7B56B","#70503B","#1D1511","#493126","#2DF3BB7D","#30211A",
            "#FFB56C","#F48D79","#97D5BD","#DFC5FF","#A7CAE8","#FFDD8E")
    };
    public readonly Brush Text=Ink(colors[theme].Text),Soft=Ink(colors[theme].Soft),Accent=Ink(colors[theme].Accent);
    public readonly Brush Stroke=Ink(colors[theme].Stroke),Panel=Ink(colors[theme].Panel),Tint=Ink(colors[theme].Tint);
    public readonly Brush Hover=Ink(colors[theme].Hover),Well=Ink(colors[theme].Well);
    // Pale filled controls need dark lettering. Keep links and line icons dark on white.
    static readonly Brush dough=Ink("#EBD2AB"),doughHover=Ink("#DFC193");
    static readonly Brush lemon=Ink("#EAB308"),lemonHover=Ink("#CA8A04");
    public Brush PrimaryFill=>theme switch{BarTheme.IcedCappLight=>dough,BarTheme.LemonadeLight=>lemon,_=>Accent};
    public Brush PrimaryText=>theme is BarTheme.IcedCappLight or BarTheme.LemonadeLight?Text:Panel;
    public Brush PrimaryHover=>theme switch{BarTheme.IcedCappLight=>doughHover,BarTheme.LemonadeLight=>lemonHover,_=>Soft};
    public readonly Brush[] Plot=colors[theme].Plots.Select(Ink).ToArray();
    public static readonly FontFamily Mono=new(new Uri("pack://application:,,,/"),"./Fonts/#Maple Mono, Cascadia Mono, Consolas");
    public static readonly FontFamily Sans=new("Segoe UI Variable Text, Segoe UI");
    public static LinearGradientBrush Blend(double angle,params string[] colors)
    {
        var stops=new GradientStopCollection();
        for(int i=0;i<colors.Length;i++)stops.Add(new GradientStop(((SolidColorBrush)Ink(colors[i])).Color,i/(double)(colors.Length-1)));
        var b=new LinearGradientBrush(stops,angle);b.Freeze();return b;
    }
    static readonly string[] percentages=Enumerable.Range(0,101).Select(n=>n+"%").ToArray();
    static readonly string[] sizes=["B","KiB","MiB","GiB","TiB"];
    static readonly string[] bitRates=["Kbps","Mbps","Gbps"], byteRates=["KB/s","MB/s","GB/s"];
    public static string Percent(double n)=>n is >=0 and <=100?percentages[(int)Math.Round(n,MidpointRounding.AwayFromZero)]:"—";
    public static string Size(double bytes)
    {
        if(!double.IsFinite(bytes))return "—";
        double n=bytes;int i=0;
        while(n>=1024 && i<4){n/=1024;i++;}
        return n.ToString(n>=100||i==0?"0":"0.#",CultureInfo.InvariantCulture)+" "+sizes[i];
    }
    public static string Speed(double bytes,bool bits)
    {
        if(!double.IsFinite(bytes))return "—";
        double n=bytes*(bits?8:1);
        var units=bits?bitRates:byteRates;
        n/=1000;int i=0;while(n>=999.5&&i<2){n/=1000;i++;}
        return n.ToString(n>=99.95||i==0?"0":"0.0",CultureInfo.InvariantCulture)+" "+units[i];
    }
}

// Original vector artwork. Both valleys are clipped to the open spaces between the real controls.
internal sealed class Panorama(Paint palette) : FrameworkElement
{
    public double LeftEnd, MidLeft, MidRight, RightStart;
    internal bool ExportDirect { get; init; }
    public static readonly Geometry Leaf=Geometry.Parse("M50 1 L59 20 68 15 63 43 76 30 79 37 96 33 90 51 98 54 73 73 76 82 52 78 53 98 47 98 48 78 24 82 27 73 2 54 10 51 4 33 21 37 24 30 37 43 32 15 41 20 Z");
    static readonly Geometry Veins=Geometry.Parse("M50 15 L52 67 84 43 52 72 50 86 48 72 16 43 48 67Z");
    static readonly Geometry Bird=Geometry.Parse("M0 1 Q3 0 5 3 Q6 0 10 0");
    static readonly Brush Amber=Paint.Blend(68,"#FFB33A","#E85925","#BC2723");
    static readonly Brush Red=Paint.Blend(85,"#FF843A","#DD3928","#A4152B");
    static readonly Brush Light=Paint.Ink("#AAFFE8AF");
    public static void Maple(DrawingContext dc, double x, double y,double size,double angle,bool red)
    {
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(size/100,size/100));
        dc.PushTransform(new TranslateTransform(-50,-50));
        dc.DrawGeometry(red?Red:Amber,null,Leaf);
        dc.DrawGeometry(Light,null,Veins);
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<=0||h<=0)return;
        // The atlas exporter already draws into a bitmap. Avoid rasterizing it twice.
        if (ExportDirect) { DrawScene(dc,w,h); return; }
        // Redraw the static scene only when the layout, DPI or theme changes.
        // A graph tick can then composite the strip without rasterizing its ridges.
        var dpi=VisualTreeHelper.GetDpi(this);
        var visual=new DrawingVisual();
        using(var scene=visual.RenderOpen())DrawScene(scene,w,h);
        var pixels=new RenderTargetBitmap((int)Math.Ceiling(w*dpi.DpiScaleX),(int)Math.Ceiling(h*dpi.DpiScaleY),
            dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);
        pixels.Render(visual);pixels.Freeze();
        dc.DrawImage(pixels,new Rect(0,0,w,h));
    }
    protected override void OnDpiChanged(DpiScale oldDpi,DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi,newDpi);InvalidateVisual();
    }
    void DrawScene(DrawingContext dc,double w,double h)
    {
        if(palette.Scenic){
            var art=new DrinkArt(palette);
            dc.DrawRectangle(art.Background(0),null,new Rect(0,0,w,h));
            art.Strip(dc,LeftEnd+5,MidLeft-5,h,false);
            art.Strip(dc,MidRight+5,RightStart-5,h,true);
            dc.DrawRectangle(palette.Stroke,null,new Rect(0,h-1,w,1));
            return;
        }
        if(palette.Tokyo){
            dc.DrawRectangle(Paint.Blend(0,"#10112C","#1B1947","#0D1029","#181842","#11122F"),null,new Rect(0,0,w,h));
            TokyoArt.Strip(dc,LeftEnd+5,MidLeft-5,h,false);
            TokyoArt.Strip(dc,MidRight+5,RightStart-5,h,true);
            dc.DrawRectangle(Paint.Blend(0,"#325387","#745FB0","#353C77","#974A91","#3D4780"),null,new Rect(0,h-1,w,1));
            return;
        }
        if(palette.Sakura){
            var scene=new SakuraArt(palette);
            dc.DrawRectangle(palette.Panel,null,new Rect(0,0,w,h));
            scene.Strip(dc,LeftEnd+5,MidLeft-5,h,false);
            scene.Strip(dc,MidRight+5,RightStart-5,h,true);
            dc.DrawRectangle(palette.Stroke,null,new Rect(0,h-1,w,1));
            return;
        }
        bool dark=palette.Night;
        var bg=dark?Paint.Blend(0,"#3D2636","#593344","#312432","#302331","#512C3E","#362535"):
            Paint.Blend(0,"#FFDDC0","#FFD2A7","#FFF1DE","#FFF1E0","#FFD1AC","#FFDFCB");
        dc.DrawRectangle(bg,null,new Rect(0,0,w,h));
        dc.DrawRectangle(Paint.Blend(90,dark?"#1FFFCCAC":"#7CFFF6DD","#00FFE4BE",dark?"#16000000":"#12D2521D"),null,new Rect(0,0,w,h));
        Valley(dc,LeftEnd+5,MidLeft-5,h,false);
        Valley(dc,MidRight+5,RightStart-5,h,true);
        dc.DrawRectangle(Paint.Ink(dark?"#A5844E55":"#72BA6752"),null,new Rect(0,h-1,w,1));
    }
    void Valley(DrawingContext dc,double start,double end,double h,bool mirror)
    {
        double w=end-start;
        if(w<60)return;
        bool dark=palette.Night;
        dc.PushClip(new RectangleGeometry(new Rect(start,0,w,h)));
        dc.PushTransform(new TranslateTransform(mirror?end:start,0));
        dc.PushTransform(new ScaleTransform(mirror?-1:1,h/24));
        if(w>115){
            double sun=w*(mirror?.69:.33);
            if(!mirror && w>140){
                var point=new Point(sun,12);
                dc.DrawEllipse(Paint.Ink("#26FFF0BB"),null,point,29,22);
                dc.DrawEllipse(Paint.Ink("#42FFE7A4"),null,point,18,15);
                dc.DrawEllipse(Paint.Ink(dark?"#FFB66D":"#FFFBCE"),null,point,10,10);
            }
            string[] layers=dark?["#6D4657","#9A5260","#522D48","#392238"]:["#FFC492","#F59A6C","#CC6252","#994453"];
            for(int z=0;z<4;z++){
                var ridge=new StreamGeometry();
                var random=new Random(31+z*77+(mirror?391:0));
                using(var c=ridge.Open()){
                    c.BeginFigure(new Point(0,24),true,true);
                    for(double x=0;x<=w;x+=2){
                        double u=x/w;
                        double t=10*u+z*1.8+(mirror?2:0);
                        double rise=(11.5-z*2.08+Math.Sin(t)*4+Math.Sin(2.6*t)*2.1+Math.Sin(t*7.3)*.95+random.NextDouble()*1.3)
                            *Math.Min(1,Math.Min(u,1-u)*5);
                        c.LineTo(new Point(x,Math.Min(24,24-rise)),true,false);
                    }
                    c.LineTo(new Point(w,24),true,false);
                }
                dc.DrawGeometry(Paint.Ink(layers[z]),null,ridge);
            }
            // Highlights sweep upward into the two leaf clusters.
            for(int i=0;i<2;i++){
                var line=new StreamGeometry();
                using(var c=line.Open()){
                    c.BeginFigure(new Point(0,21-i*3),false,false);
                    c.BezierTo(new Point(w*.36,32),new Point(w*.53,24-i*12),new Point(w,3+i*7),true,false);
                }
                dc.DrawGeometry(null,new Pen(Paint.Ink(i==0?"#CAFFF9D7":"#67FFF8D0"),.85),line);
            }
            if(w>315){
                double x=w*(mirror?.42:.38);
                foreach(var (dx,dy,scale) in new[]{(0,6,0.83),(13,4,0.63),(22,8,0.48)}){
                    dc.PushTransform(new TranslateTransform(x+dx,dy));dc.PushTransform(new ScaleTransform(scale,scale));
                    dc.DrawGeometry(null,new Pen(palette.Soft,1.15/scale),Bird);dc.Pop();dc.Pop();
                }
            }
        }
        double lx=w*(mirror?.64:.74);
        Maple(dc,lx,9.5,w<160?13:16,mirror?19:-22,true);
        if(w>185){
            Maple(dc,lx-28,14,10,28,false);
            Maple(dc,lx+24,6.5,8,-34,false);
        }
        dc.Pop();dc.Pop();dc.Pop();
    }
}
