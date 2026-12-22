using System.Windows;
using System.Windows.Media;
using static MapleBar.Paint;

namespace MapleBar;

// Original ink drawings for the 24px edges and the wider panel. Coordinates
// for the flowers, Fuji and the gate are shared so their silhouettes match.
internal sealed class SakuraArt(Paint p)
{
    Brush Tone(string day,string night)=>Ink(p.Night?night:day);
    static Pen PenOf(Brush ink,double width)=>new(ink,width){
        StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    static void Fill(DrawingContext dc,Brush ink,string d)=>dc.DrawGeometry(ink,null,Geometry.Parse(d));
    static void Line(DrawingContext dc,Brush ink,double width,string d)=>dc.DrawGeometry(null,PenOf(ink,width),Geometry.Parse(d));
    static void At(DrawingContext dc,double x,double y,double sx=1,double sy=1)=>
        dc.PushTransform(new MatrixTransform(sx,0,0,sy,x,y));
    static readonly Geometry Petal=Geometry.Parse("M0 .5 C-2 -1 -7 -7 -.95 -10.1 L0 -8.4 1.15 -10.1 C6.7 -7.1 3 -1 0 .5Z");
    static readonly Geometry Drift=Geometry.Parse("M-4 -1 Q-1 -3.5 4 0 Q-.6 3 -4 1 L-3 0Z");
    internal void Flower(DrawingContext dc,double x,double y,double diameter,double tilt,bool pale=false)
    {
        At(dc,x,y,diameter/21,diameter/21);
        dc.PushTransform(new RotateTransform(tilt));
        Brush petals=p.Night?Brushes.White:Blend(90,pale?"#FFFFFF":"#FFCEDF",pale?"#FFDAE6":"#F683AE");
        var rim=PenOf(Tone("#DB628E","#4A4A4A"),.64);
        for(int i=0;i<5;i++){
            dc.PushTransform(new RotateTransform(72*i));
            dc.DrawGeometry(petals,rim,Petal);
            dc.Pop();
        }
        var heart=Tone("#A00943","#212121");
        dc.DrawEllipse(heart,null,new Point(),1.35,1.35);
        if(diameter>=9){
            var filament=PenOf(heart,.47);
            for(int i=0;i<5;i++){
                dc.PushTransform(new RotateTransform(72*i));
                dc.DrawLine(filament,new Point(),new Point(0,-3.85));
                dc.DrawEllipse(heart,null,new Point(0,-3.9),.64,.64);dc.Pop();
            }
        }
        dc.Pop();dc.Pop();
    }
    void Falling(DrawingContext dc,double x,double y,double angle,double size=1)
    {
        At(dc,x,y,size,size);
        dc.PushTransform(new RotateTransform(angle));
        dc.DrawGeometry(Tone("#EC88AB","#F5F5F5"),null,Drift);
        dc.Pop();dc.Pop();
    }
    void Branch(DrawingContext dc,double x,double y,double sx,double sy)
    {
        At(dc,x,y,sx,sy);
        var bark=Tone("#433441","#858585");
        var twig=Tone("#695265","#B6B6B6");
        Fill(dc,bark,"M-4 13 L13 16 31 11 45 14 59 10 82 8 109 0 126 -2 103 5 82 12 63 13 47 18 32 17 12 24 -4 28Z");
        Fill(dc,bark,"M5 22 Q31 26 47 35 L68 32 81 34 60 35 47 38 Q26 30 4 27Z");
        Line(dc,twig,1.55,"M23 18 Q41 17 58 0 M42 14 L39 4 M57 13 Q69 25 88 25 L106 31 M78 23 L90 16 111 13 132 18 M108 14 L123 8 142 9 M10 24 L20 37 21 53 M20 39 L32 47 M47 36 Q55 43 74 47 M87 25 L93 38");
        Line(dc,twig,1,"M35 30 L45 27 50 23 M77 24 L79 18 M98 15 L102 9 M119 16 L123 24 M50 36 L62 27 M60 44 L59 51");
        foreach(var (bx,by) in new[]{(141,9),(130,18),(105,30),(75,47),(21,54),(79,32),(33,48)})
            dc.DrawEllipse(Tone("#C04B71","#FFFFFF"),null,new Point(bx,by),2.1,2.9);
        foreach(var (cx,cy,d) in new[]{(5,9,24),(12,32,16),(25,10,15),(36,5,15),(52,5,18),(42,24,12),
            (60,27,12),(33,38,14),(57,47,9),(80,7,15),(66,2,14),(101,12,10),(120,19,9),(91,34,9),
            (9,19,16),(30,19,21),(52,17,12),(71,19,15),(87,24,12),(113,9,13),(130,9,7),(44,35,13),(15,44,12)})
            Flower(dc,cx,cy,d,cx*13,cy%2==0);
        dc.Pop();
    }

    // Wide, slightly concave flanks, a broken crater rim and fingers of snow.
    // Local coordinates run from the summit at (114, 0) to the water at y=72.
    void Fuji(DrawingContext dc,double left,double top,double sx,double sy)
    {
        At(dc,left,top,sx,sy);
        var outline=Geometry.Parse("M0 72 Q22 64 40 54 Q72 40 104 1 L110 1 114 0 119 1 124 .8 Q144 27 173 46 Q194 58 228 72Z");
        var face=p.Night?Blend(88,"#A5A5A5","#575757","#383838"):Blend(88,"#554F72","#8886A3","#CDC2D2");
        dc.DrawGeometry(face,PenOf(Tone("#79738D","#D2D2D2"),.85),outline);
        dc.PushClip(outline);
        Fill(dc,Tone("#625D7D","#292929"),"M114 0 L155 38 137 29 171 52 157 47 201 72H113L133 65 125 47 134 55 115 15 118 33 109 52 111 29Z");
        Fill(dc,Tone("#443E61","#151515"),"M121 0L204 48 230 72H215L184 61 196 68 166 56 144 40 154 44 139 29 157 39Z");
        Fill(dc,Tone("#BDBBD0","#909090"),"M24 71L98 17 85 36 96 28 75 50 80 42 43 68 68 47Z M90 63L110 18 105 43 101 45 100 54Z M56 71L96 34 88 48Z");
        Fill(dc,Brushes.White,"M60 24L101 -3H126L163 29 138 18 147 30 139 26 142 32 125 17 134 35 126 27 122 24 117 13 122 33 116 23 112 29 114 14 104 36 107 20 92 40 99 25 86 36 95 21 76 34Z");
        Fill(dc,Tone("#DDD9EA","#C5C5C5"),"M124 1L160 31 137 19 129 13 134 22 122 10 119 5 118 14 115 9 105 14 111 5Z");
        Line(dc,Tone("#FFE9F1","#EDEDED"),1.2,"M101 10L85 27 M98 22L72 44 M108 19L97 47 M118 17L128 43 M134 24L158 44");
        dc.Pop();dc.Pop();
    }
    void Gate(DrawingContext dc,double x,double y,double scale)
    {
        At(dc,x,y,scale,scale);
        var beam=Tone("#AE2851","#EAEAEA");
        var cap=Tone("#312539","#FFFFFF");
        Fill(dc,beam,"M8 5H11L10 30H6Z M26 5H29L31 30H27Z M3 11H34V13.3H3Z M17 5H20V12H17Z M1 2Q18 6 36 2L34 6H3Z");
        Fill(dc,cap,"M-1 0 Q18 4 38 0L36 3Q18 5.8 1 3Z M5.8 26H10.5V30H5.8Z M26.6 26H31.3V30H26.6Z");
        dc.Pop();
    }
    void Birds(DrawingContext dc,double x,double y,double scale)
    {
        At(dc,x,y,scale,scale);
        Line(dc,Tone("#433A50","#F3F3F3"),1.3,"M0 2Q5 1 8 5Q10 0 16 0 M21 11Q25 10 27 14Q29 10 33 9 M34 -3Q37 -4 39 -1Q41 -4 45 -4");
        dc.Pop();
    }

    void Sun(DrawingContext dc,double x,double y,double r)
    {
        var center=new Point(x,y);
        dc.DrawEllipse(Tone("#23F493AD","#13FFFFFF"),null,center,r*1.28,r*1.28);
        dc.DrawEllipse(Tone("#F68AA2","#F9F9F9"),null,center,r,r);
    }

    internal void Lake(DrawingContext dc,double w,double h)
    {
        dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h),Math.Min(13,h/8),Math.Min(13,h/8)));
        At(dc,0,0,w/390,h/126);
        var sky=p.Night?Blend(90,"#060606","#262626","#848484"):Blend(90,"#FCF4F9","#FFFFFF","#FADAE3");
        dc.DrawRectangle(sky,null,new Rect(0,0,390,126));
        Sun(dc,250,38,23);
        Birds(dc,126,29,.78);
        var haze=Tone("#D3FFFFFF","#58D9D9D9");
        Fill(dc,haze,"M220 42H262Q265 36 274 38Q282 31 294 39H318L312 41 299 42 304 44H263Z M31 57H71L87 53 97 55 124 57 72 60Z");
        Fill(dc,Tone("#DDD7E3","#686868"),"M0 60L27 56 50 62 76 50 88 51 120 64 141 60 193 76 271 66 292 50 312 55 356 44 390 58V95H0Z");
        Fuji(dc,65,16,1.095,1.04);
        Fill(dc,Tone("#D5FFFFFF","#51FFFFFF"),"M49 69L106 64 114 65 135 62 167 64 136 66 156 67 98 70Z M204 59L254 56 257 53 289 57 302 56 312 58 263 60 240 59Z");
        Fill(dc,Tone("#A29BB5","#494949"),"M0 54Q22 48 58 68L77 66 93 75 126 74 155 81 197 82 238 76 253 78 297 64 318 69 365 55 390 62V91H0Z");
        Fill(dc,Tone("#69647F","#272727"),"M0 51Q40 57 68 74L101 76 133 83Q194 89 262 83L293 75 315 76Q354 61 390 65V94H0Z");
        var water=p.Night?Blend(90,"#868686","#484848","#171717"):Blend(90,"#FFF7FA","#EAE4F0","#B0ABC7");
        dc.DrawRectangle(water,null,new Rect(0,89,390,38));
        Fill(dc,Tone("#839494B2","#5C161616"),"M101 89H270L253 92 257 94 215 96 229 98 206 100 197 107 178 106 173 103 149 100 158 98 131 94 145 93Z");
        var flash=Tone("#F587A6","#EEEEEE");
        for(int i=0;i<25;i++){
            double rx=55+(i*97)%291,ry=90+i*1.41;
            dc.DrawLine(PenOf(haze,i%3==0?1.2:.69),new Point(rx,ry),new Point(rx+13+i%6*6,ry));
            if(i%2==0)dc.DrawLine(PenOf(flash,1.15),new Point(233+i%7+Math.Sin(i)*7,ry),
                new Point(273-i%8*2,ry));
        }
        var shore=Tone("#383447","#121212");
        Fill(dc,shore,"M0 65L34 79 63 85 84 92 47 93 65 97 28 98 0 107Z M390 68L368 79 346 82 332 94 285 99 362 100 349 101 390 111Z");
        var pine=Tone("#40374A","#0D0D0D");
        for(int i=0;i<32;i++){
            double x=i<17?i*3.6:390-(i-17)*3.4;
            double height=18+Math.Sin(13*i)*11+Math.Sin(7*i)*5;
            At(dc,x,(i<17?85+i*.31:86),.72,height/32);
            Fill(dc,pine,"M0 -35L-4 -21 -2 -22 -6 -12 -3 -14 -9 0H9L3 -14 6 -12 2 -22 4 -21Z");
            dc.Pop();
        }
        Gate(dc,287,57,1.4);
        Line(dc,shore,2.2,"M288 99H342 M354 104H378 M91 96H116 M52 113H80");
        Branch(dc,-4,-2,1.04,1.01);
        Branch(dc,396,-3,-.66,.68);
        Falling(dc,91,53,47);Falling(dc,115,33,-28,.8);Falling(dc,138,76,26,.82);
        Falling(dc,366,47,63,.8);Falling(dc,351,39,-38);Falling(dc,326,45,60,.55);
        Falling(dc,61,103,9,1.14);Falling(dc,129,113,-18);Falling(dc,282,116,12,.7);
        dc.Pop();dc.Pop();
    }

    // A separate portrait arrangement at the foot of the vertical launcher.
    internal void Side(DrawingContext dc,double w,double h)
    {
        At(dc,0,0,w/24,h/125);
        dc.DrawRectangle(p.Night?Blend(90,"#070707","#1B1B1B","#535353"):
            Blend(90,"#FFFFFF","#FFF6FA","#FBDAE3"),null,new Rect(0,0,24,125));
        Line(dc,Tone("#605063","#A9A9A9"),.96,"M-1 7 Q4 23 12 27 L19 28 M7 22L4 31 M11 26L15 19");
        Flower(dc,5,17,10,24);Flower(dc,15.5,21,8,-6,true);Flower(dc,10,28,12,11);
        Flower(dc,4,34,6,-25,true);
        Falling(dc,16,46,-41,.72);Falling(dc,8,59,55,.56);
        Sun(dc,17,85,5.4);
        Fuji(dc,-11,87,.185,.282);
        Fill(dc,Tone("#69627E","#1D1D1D"),"M0 96L9 104 23 101 24 99V125H0Z");
        Fill(dc,Tone("#FDEFF7","#9D9D9D"),"M0 106H24V125H0Z");
        Fill(dc,Tone("#433B53","#141414"),"M0 103L9 108 6 111 13 112 8 115 24 110V125H0Z");
        Line(dc,p.Night?Brushes.White:p.Accent,.82,"M13 107H21 M15 109H19 M10 110H16");
        dc.Pop();
    }

    internal void Strip(DrawingContext dc,double start,double end,double height,bool right)
    {
        double w=end-start;
        if(w<38||height<1)return;
        dc.PushClip(new RectangleGeometry(new Rect(start,0,w,height)));
        At(dc,start,0,1,height/24);
        if(w>=86){
            var mist=p.Night?Blend(90,"#00070707","#16484848","#88888888"):Blend(90,"#00FFFFFF","#23F8B2C8","#DCFBD4DF");
            var bank=Geometry.Parse(FormattableString.Invariant($"M0 24 Q{w*.14} 8 {w*.33} 2 H{w*.63} Q{w*.91} 7 {w} 24Z"));
            dc.DrawGeometry(mist,null,bank);
            // Vary the framing on the two sides of the meters.
            double peak=right?w*.47:w*.51;
            double span=Math.Clamp(w*.39,59,106);
            if(!right||w<155)Sun(dc,peak+span*.23,9,7.6);
            if(!right||w>=220)Fuji(dc,peak-span*.5,2.2,span/228,.268);
            if(w>255)Birds(dc,peak+(right?59:-94),7,.51);
            for(int k=0;k<2;k++){
                var ridge=new StreamGeometry();
                using(var c=ridge.Open()){
                    c.BeginFigure(new Point(0,24),true,true);
                    for(double x=0;x<w;x+=2){
                        double t=x/w;
                        double rise=(6.1-k*2+Math.Sin(.067*x+2*k)*1.4+Math.Sin(t*31+k)*1.62+Math.Sin(x*.79)*.73)
                            *Math.Min(1,Math.Min(t,1-t)*6);
                        c.LineTo(new Point(x,24-rise),true,false);
                    }
                    c.LineTo(new Point(w,24),true,false);
                }
                dc.DrawGeometry(k==0?Tone("#AAA2B8","#5E5E5E"):Tone("#5D566C","#252525"),null,ridge);
            }
            var glint=Tone("#F8E4F0","#B6B6B6");
            Line(dc,glint,.85,FormattableString.Invariant($"M{peak-33} 20h48 M{peak-11} 22h37"));
            if(right&&w>140)Gate(dc,w*.28-9,5.1,.53);
        }
        // Keep full-sized flowers even where the system meters leave very little room.
        double scale=Math.Min(1,w/365);
        if(w>305){
            At(dc,right?w-1:1,0,right?-scale:scale,.86);
            Line(dc,Tone("#574158","#999999"),1.25,"M0 2 Q38 12 67 9 L89 15 119 13 M21 6L39 16 63 20 M57 9 L75 3 102 3 M86 14L97 21 M118 13L144 6");
            foreach(var (x,y,d) in new[]{(14,5,10),(27,9,17),(37,16,12),(48,7,12),(56,17,9),(76,7,15),(90,14,11),(111,12,15),(132,7,8)})
                Flower(dc,x,y,d,y*17,x%3==0);
            dc.Pop();
        }else if(w>135){
            At(dc,right?w:0,0,right?-.94:.94,.94);
            Line(dc,Tone("#574158","#999999"),1.3,"M0 2Q19 15 53 5 M17 8L30 18 44 17 M30 9L40 1");
            Flower(dc,10,6,10,23,true);Flower(dc,21,12,17,-9);
            Flower(dc,36,6,12,31,true);Flower(dc,44,16,8,4);
            dc.Pop();
        }else Flower(dc,right?w-9:9,9,14,21);
        if(w>210){
            double x=right?w*.83:w*.76;
            if(!right){
                Flower(dc,x,10,14,16);Flower(dc,x+13,15,9,-20,true);
                Falling(dc,x-23,6,40,.89);Falling(dc,x+38,10,24,.86);
            }
            Falling(dc,right?w*.155:w*.28,8,-34,.92);
            Falling(dc,right?w*.09:w*.31,13,32,.65);
        }
        dc.Pop();dc.Pop();
    }
}
