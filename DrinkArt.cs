using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static MapleBar.Paint;

namespace MapleBar;

// Draw the full illustrations once in design units. The narrow bar gets a
// separate panorama so the focal objects retain their proportions at any DPI.
internal sealed partial class DrinkArt(Paint palette)
{
    readonly Paint p=palette;
    static readonly Dictionary<BarTheme,DrawingGroup> scenes=[];
    static readonly Dictionary<string,SolidColorBrush> inks=[];
    static SolidColorBrush ColorInk(string hex){
        if(!inks.TryGetValue(hex,out var ink))inks[hex]=ink=Ink("#"+hex);
        return ink;
    }
    internal Brush Background(double angle)=>p.Theme switch{
        BarTheme.LemonadeLight=>Blend(angle,"#FEF08A","#FEFCE8","#FEFCE8","#FEF08A"),
        BarTheme.PoisonDartFrog=>Blend(angle,"#05202B","#040A10","#040A10","#071C28"),
        BarTheme.CocaColaDark=>Blend(angle,"#34101B","#1A0E13","#250E16","#350E19"),
        BarTheme.PepsiLight=>Blend(angle,"#DEEEFF","#F5FCFF","#F1FAFF","#D9EDFF"),
        BarTheme.IcedCappLight=>Blend(angle,"#F6EDDD","#FFFFFF","#FFFFFF","#F6EDDD"),
        _=>Blend(angle,"#392419","#1D1511","#241A14","#392519")
    };
    internal void Banner(DrawingContext dc,double width,double height){
        if(!scenes.TryGetValue(p.Theme,out var art)){
            art=new DrawingGroup();
            using(var context=art.Open()){
                var a=new Scene(context);
                switch(p.Theme){
                    case BarTheme.LemonadeLight:CitrusCoast(a);break;
                    case BarTheme.PoisonDartFrog:Rainforest(a);break;
                    case BarTheme.CocaColaDark:Diner(a);break;
                    case BarTheme.PepsiLight:Boardwalk(a);break;
                    case BarTheme.IcedCappLight:Lakeside(a);break;
                    case BarTheme.EspressoDark:Waterfront(a);break;
                }
            }
            art.Freeze();scenes[p.Theme]=art;
        }
        double radius=Math.Min(13,height*.18);
        dc.PushClip(new RectangleGeometry(new Rect(0,0,width,height),radius,radius));
        var scale=Math.Max(width/390,height/126);
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,(width-390*scale)/2,(height-126*scale)/2));
        dc.DrawDrawing(art);
        dc.Pop();dc.Pop();
    }
    sealed class Scene(DrawingContext dc)
    {
        public void Push(double x,double y,double scale=1,double degrees=0){
            var matrix=Matrix.Identity;
            matrix.Scale(scale,scale);matrix.Rotate(degrees);matrix.Translate(x,y);
            dc.PushTransform(new MatrixTransform(matrix));
        }
        public void Clip(string path)=>dc.PushClip(Geometry.Parse(path));
        public void Pop()=>dc.Pop();
        public void Leaf(double x,double y,double size,double angle,bool red)=>Panorama.Maple(dc,x,y,size,angle,red);
        public void Box(Brush ink,double x,double y,double w,double h,double r=0)=>
            dc.DrawRoundedRectangle(ink,null,new Rect(x,y,w,h),r,r);
        public void Box(string hex,double x,double y,double w,double h,double r=0)=>Box(ColorInk(hex),x,y,w,h,r);
        public void Oval(Brush ink,double x,double y,double rx,double ry)=>dc.DrawEllipse(ink,null,new Point(x,y),rx,ry);
        public void Oval(string hex,double x,double y,double rx,double ry)=>Oval(ColorInk(hex),x,y,rx,ry);
        public void Dot(string hex,double x,double y,double r)=>Oval(hex,x,y,r,r);
        public void Ring(string hex,double thickness,double x,double y,double rx,double ry)=>
            dc.DrawEllipse(null,Pen(hex,thickness),new Point(x,y),rx,ry);
        public void Fill(Brush ink,string path)=>dc.DrawGeometry(ink,null,Geometry.Parse(path));
        public void Fill(string hex,string path)=>Fill(ColorInk(hex),path);
        static Pen Pen(string hex,double width)=>new(ColorInk(hex),width){
            StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        public void Line(string hex,double thickness,double x,double y,double x2,double y2)=>
            dc.DrawLine(Pen(hex,thickness),new Point(x,y),new Point(x2,y2));
        public void Stroke(string hex,double thickness,string path)=>dc.DrawGeometry(null,Pen(hex,thickness),Geometry.Parse(path));
        public void Glow(string hex,double x,double y,double rx,double ry){
            var color=ColorInk(hex).Color;
            var fade=color;fade.A=0;
            Oval(new RadialGradientBrush(color,fade),x,y,rx,ry);
        }
        public void Star(string hex,double x,double y,double r){
            Push(x,y,r);
            Fill(hex,"M0 -1 Q.09 -.08 .84 0 Q.09 .08 0 1 Q-.09 .08 -.84 0 Q-.09 -.08 0 -1Z");Pop();
        }
        public void Lettering(string words,string face,string color,double x,double y,double w,double h){
            var text=new FormattedText(words,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily(face),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),
                40,ColorInk(color),1);
            var shape=text.BuildGeometry(new Point());
            var bounds=shape.Bounds;
            if(bounds.IsEmpty)return;
            dc.PushTransform(new MatrixTransform(w/bounds.Width,0,0,h/bounds.Height,
                x-bounds.Left*w/bounds.Width,y-bounds.Top*h/bounds.Height));
            dc.DrawGeometry(ColorInk(color),null,shape);Pop();
        }
    }

    static void Specks(Scene a,int count,double width,double height,string ink,int seed){
        var random=new Random(seed);
        for(int i=0;i<count;i++){
            double x=random.NextDouble()*width,y=random.NextDouble()*height;
            if(i%13==0)a.Star(ink,x,y,1+random.NextDouble()*1.7);
            else a.Dot(ink,x,y,.22+random.NextDouble()*.62);
        }
    }
    static void Birds(Scene a,string ink,double x,double y,double size=1){
        a.Push(x,y,size);
        a.Stroke(ink,1.25,"M0 4 Q3 3 5 6 Q6 3 10 3 M13 -2 Q17 -3 20 1 Q21 -2 26 -3 M28 5 Q31 4 32 6 Q34 3 38 3");
        a.Pop();
    }
    static void Ice(Scene a,double x,double y,double scale,double degrees){
        a.Push(x,y,scale,degrees);
        const string outline="M-9 -6 Q-10 -9 -6 -10 L5 -11 Q9 -11 10 -7 L11 5 Q11 9 7 10 L-5 11 Q-9 11 -10 7Z";
        a.Fill(Blend(55,"#D7FFFFFF","#ABADF0F4","#977EC4E8","#E3E5FFFF"),outline);
        a.Stroke("EFFFFFFF",1.15,outline);
        a.Fill("90FFFFFF","M-8 -6 L-4 -9 6 -9 3 -5 -4 -3Z M4 -4 L8 -6 9 4 6 7Z");
        a.Stroke("CFFFFFFF",1.2,"M-6 -2L-5 7 0 8 M-3 -3L3 -4");
        a.Dot("F4FFFF",-2,0,1.4);a.Dot("EDFCFF",2,4,.7);
        a.Pop();
    }

internal void Mark(DrawingContext dc){
        var a=new Scene(dc);
        switch(p.Theme){
            case BarTheme.LemonadeLight:LemonMark(a);break;
            case BarTheme.PoisonDartFrog:FrogMark(a);break;
            case BarTheme.CocaColaDark:
                a.Dot("FF3043",12,12,11.5);
                a.Fill("FFFFFF","M10.3 2.5H13.7L14 7Q17 10 15.6 14L15.8 20Q12 22 8.2 20L8.4 14Q7 10 10 7Z");
                a.Fill("C70821","M8 11Q10 14 16 10V13Q12 17 8 14Z");
                a.Star("FFF1CD",5,8,2.5);break;
            case BarTheme.PepsiLight:
                Globe(a,12,12,1);a.Ring("12438B",.8,12,12,11.45,11.45);break;
            case BarTheme.IcedCappLight:
                a.Line("AE2D15",2.1,15,9,18,1.5);
                a.Fill("795934","M3 10Q3 3 12 3Q21 4 21 10L19 23H5Z");
                a.Fill("EBD2AB","M5 10Q5 4 12 5T19 10L17 21H7Z");
                a.Box("FFFFFF",3.5,8.4,17,2.1,.6);
                a.Leaf(12,15.6,10,0,true);break;
            default:
                a.Stroke("EFA85B",2,"M17 10Q24 9 22 13T17 17 M8 6Q5 4 8 1 M14 6Q11 4 14 1");
                a.Fill("FFE3AE","M2 8H19Q19 20 11 19Q2 20 2 8Z");
                a.Oval("9A4823",10.5,10,6.8,1.25);
                a.Box("F7B56B",2,20,18,2,1);break;
        }
    }
    internal void Side(DrawingContext dc,double width,double height){
        dc.PushClip(new RectangleGeometry(new Rect(0,0,width,height)));
        dc.PushTransform(new ScaleTransform(width/24,height/125));
        var a=new Scene(dc);
        switch(p.Theme){
            case BarTheme.LemonadeLight:CitrusSide(a);break;
            case BarTheme.PoisonDartFrog:JungleSide(a);break;
            case BarTheme.CocaColaDark:
                a.Glow("96B90B27",8,80,24,42);
                Fizz(a,9,29,2.3);Fizz(a,14,17,1.4);Fizz(a,17,45,3);
                a.Fill("DC0B25","M0 84Q14 110 24 87V125H0Z");
                a.Fill("FFF2DE","M0 85Q13 108 24 90V96Q15 111 0 90Z");
                Bottle(a,14,67,.47,6);a.Star("FFF6E4",7,61,3.5);Ice(a,19,118,.54,18);
                break;
            case BarTheme.PepsiLight:
                a.Fill("1E86D4","M0 90L24 72V125H0Z");
                a.Fill("EB1237","M0 93Q13 107 24 90V125H0Z");
                a.Fill("FFFFFF","M0 98Q10 109 24 93V103Q10 114 0 104Z");
                Can(a,14,67,.39,7);Ice(a,7,117,.57,-19);Ice(a,15,50,.42,12);
                a.Star("246ADE",7,38,3.1);a.Star("DF1839",15,20,2.5);break;
            case BarTheme.IcedCappLight:
                a.Leaf(8,20,8,-20,true);a.Leaf(16,40,11,25,false);
                a.Fill("428981","M0 88Q10 104 24 79V125H0Z");
                a.Fill("755538","M0 107L24 98V125H0Z");
                Capp(a,12,79,.32);Bean(a,15,114,.83,-25);Bean(a,6,121,.59,12);break;
            default:
                a.Glow("72F49522",14,79,20,51);
                a.Star("FFD68E",6,30,2.8);a.Star("FFC17D",17,9,1.65);
                Bean(a,14,50,.71,-44);Bean(a,6,62,.51,31);
                a.Fill("714428","M0 102L24 96V125H0Z");
                Cup(a,11,97,.207);Bean(a,15,116,.94,17);break;
        }
        dc.Pop();dc.Pop();
    }

internal void Strip(DrawingContext dc,double start,double end,double height,bool right){
        double w=end-start;
        if(w<58)return;
        dc.PushClip(new RectangleGeometry(new Rect(start,0,w,height)));
        dc.PushTransform(new TranslateTransform(start,0));
        dc.PushTransform(new ScaleTransform(1,height/24));
        var alpha=new LinearGradientBrush();
        alpha.StartPoint=new Point(0,0);alpha.EndPoint=new Point(1,0);
        double fade=Math.Min(.24,34/w);
        alpha.GradientStops.Add(new(Colors.Transparent,0));alpha.GradientStops.Add(new(Colors.White,fade));
        alpha.GradientStops.Add(new(Colors.White,1-fade));alpha.GradientStops.Add(new(Colors.Transparent,1));
        dc.PushOpacityMask(alpha);
        var a=new Scene(dc);
        switch(p.Theme){
            case BarTheme.LemonadeLight:CoastStrip(a,w,right);break;
            case BarTheme.PoisonDartFrog:JungleStrip(a,w,right);break;
            case BarTheme.CocaColaDark: Road(a,w,right);break;
            case BarTheme.PepsiLight: Pier(a,w,right);break;
            case BarTheme.IcedCappLight: Forest(a,w,right);break;
            default: Town(a,w,right);break;
        }
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
    }
    static void Road(Scene a,double w,bool right){
        a.Box(Blend(90,"#240E19","#6E0D21","#FF4834","#3D0714"),0,0,w,24);
        Specks(a,(int)(w*.14),w,13,"FFFFCB",80);
        double x=w*(right?.72:.33);
        a.Glow("BEFF8039",x,12,35,21);a.Dot("FFE198",x,12,8.6);
        for(int i=0;i<w;i+=6){
            double h=5+Math.Abs(Math.Sin(i*.04)*4)+Math.Cos(i*9)*2;
            a.Box("320D1C",i,22-h,6.2,h);
            a.Box("FF9572",i+2,23-h,.9,1.2);
        }
        a.Box("260B18",0,19,w,5);
        for(int i=1;i<w;i+=14)a.Box("A8F0775D",i,21,6,.5);
        if(w<132)return;
        double diner=w*(right?.33:.60);
        a.Box("FF9B62",diner-29,11,58,8);
        for(int i=-28;i<=28;i+=5)a.Box("560D1D",diner+i,12,1.5,7);
        a.Box("F21530",diner-32,9,64,3,1);a.Box("FFF1D0",diner-32,10,64,.86);
        a.Box("DC1827",diner-29,17,58,2);
        a.Lettering("DINER","Arial Black","FFF2BF",diner-12,2.5,24,5.5);
        a.Star("FFF7C7",diner-16,5,3);
        Palm(a,x-12,20,.31,"1D0D1A");Palm(a,x+8,20,.23,"1D0D1A");
        Coupe(a,diner+10,20,.29);
        if(w<260)return;
        double sign=w*(right?.87:.16);
        a.Box("300D1C",sign-1,10,2,10);a.Dot("DC0A23",sign,10,9);
        a.Ring("FFE4AE",.8,sign,10,9,9);
        a.Push(sign,10,1,-10);
        a.Lettering("Coca-Cola","Brush Script MT, Segoe Script","FFFFFF",-18,-5.4,36,10.6);
        a.Pop();
        if(!right){Palm(a,w*.79,20,.4,"160E19");Palm(a,w*.82,20,.29,"160E19");}
    }
    static void Pier(Scene a,double w,bool right){
        a.Box(Blend(90,"#86D5FF","#E0F7FF","#FFFBD3"),0,0,w,17);
        double sun=w*(right?.25:.54);
        a.Dot("FFFAE1",sun,11,8);
        a.Box(Blend(90,"#309DCF","#75D7ED","#207BBC"),0,17,w,7);
        for(int i=1;i<w;i+=4)a.Box("CEFFFFFF",i,18+i*13%5,1+i%6,.64);
        if(w<110)return;
        double center=w<190?w*.46:w*(right?.67:.28);
        Wheel(a,center,9.7,8.7);
        a.Box("11448B",center-46,17,105,1.4);
        for(int i=-45;i<57;i+=3){
            double y=13-4*Math.Cos(i*.12),next=13-4*Math.Cos((i+3)*.12);
            a.Line("2A77A3",.65,center+i,y,center+i,19);
            a.Line("E81C36",1,center+i,y,center+i+3,next);
        }
        if(w<225)return;
        Palm(a,w*.84,21,.36,"074B85");Palm(a,w*.88,21,.29,"07528C");
        Parasol(a,w*.84-7,17,.22);
        Birds(a,"135283",sun-37,6,.42);
        if(!right&&w>=350){
            double x=w*.70;
            a.Line("174F8F",.7,x-3,11,x-1,14);a.Line("174F8F",.7,x+3,11,x+1,14);
            Globe(a,x,6.8,.5);a.Box("10447E",x-1.7,13.5,3.4,1.8);
        }
        for(int i=0;i<2;i++){
            a.Push(sun+9+i*18,18,.48-i*.15);
            a.Fill("FFFFFF","M0 0L10 -22V0Z M13 -16L21 0H13Z");a.Box("CF1636",0,0,22,3);a.Pop();
        }
    }
    static void Forest(Scene a,double w,bool right){
        a.Box(Blend(90,"#A8DDDB","#FFF4CA","#FFD299"),0,0,w,18);
        double sun=w*(right?.64:.39);
        a.Dot("FFFADE",sun,11,9);
        for(int i=-20;i<w+50;i+=40){
            double size=.6+.5*Math.Abs(Math.Sin(i));
            a.Push(i,18,size);
            a.Fill("699A8B","M-45 0L0 -12 48 0Z");a.Fill("FFEECF","M-14 -8L0 -12 12 -9 4 -9 1 -8 -3 -10Z");
            a.Pop();
        }
        a.Box(Blend(90,"#317E7F","#A1D4BF","#438F89"),0,17,w,7);
        for(int i=0;i<w;i+=3){
            double t=Math.Abs(i-sun)/w;
            double h=.07+Math.Min(1,t*2)*(.36+.42*Math.Abs(Math.Sin(i*.071)+.34*Math.Cos(i)));
            Pine(a,i,18,h,"1F544E");
            a.Box(Math.Abs(i-sun)<24?"EAFFDE9A":"92DBEDCA",i,19+i*13%5,i%7+1,.6);
        }
        if(w<145)return;
        double cabin=w*(right?.29:.69);
        a.Box("87401E",cabin,12,23,7);
        a.Push(cabin,12);a.Fill("BF2719","M-2 0L4 -6H18L25 0Z");a.Pop();
        for(int i=2;i<22;i+=5)a.Box("FFF5B1",cabin+i,13,2.5,3.5);
        Pine(a,cabin-5,20,.93,"123F3C");Pine(a,cabin+25,19,.71,"123F3C");
        Birds(a,"654228",sun-18,6,.42);a.Leaf(w*.84,7,8,29,true);a.Leaf(w*.88,13,5,41,false);
    }
    static void Town(Scene a,double w,bool right){
        a.Box(Blend(90,"#34202A","#B05629","#FFBF53"),0,0,w,19);
        Specks(a,(int)(w*.16),w,10,"FFF1A8",61);
        double x=w*(right?.67:.38);
        a.Dot("FFE894",x,11,8.6);
        for(int i=0;i<w;i+=8){
            double y=10+4*Math.Abs(Math.Cos(i));
            a.Box("49231C",i,y,8.1,18-y);
            a.Push(i,y);a.Fill("381B16","M0 0L3 -3 8 0Z");a.Pop();
            a.Box("FFC066",i+2,y+1,1.4,2);
            if(i%3==0)a.Box("ED8943",i+5,y+1,1,2);
        }
        a.Box(Blend(90,"#D97432","#59311B","#2D1816"),0,18,w,6);
        for(int i=0;i<w;i+=5)a.Box("A9FFD57C",i,18+i%6,2+i%7,.6);
        Dome(a,x-12,17,.238);
        if(w<127)return;
        double bridge=w*(right?.32:.68);
        for(int i=-3;i<=3;i++){
            a.Push(bridge+i*10,15);
            a.Fill("271716","M-5 5V0H5V5H4Q0 -1.8 -4 5Z");a.Pop();
            a.Dot("FFE687",bridge+i*10,14,.65);
        }
        Lamp(a,bridge-30,19,.19);Lamp(a,bridge+30,19,.135);
    }
}
