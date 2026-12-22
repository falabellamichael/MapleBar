using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static MapleBar.Paint;

namespace MapleBar;

// Draw the skyline and shopping street in separate compositions. All light
// sources, windows and reflections are static, including the tiny edge scenes.
internal static class TokyoArt
{
    static readonly Brush Midnight=Ink("#090A26"),Indigo=Ink("#222254"),Violet=Ink("#A48AFF"),
        Rose=Ink("#FF55AB"),Ice=Ink("#57E6FF"),Gold=Ink("#FFBF7F"),Coral=Ink("#FF695D"),Milk=Ink("#FFF5EF");
    static readonly Brush[] Lights=[Ice,Violet,Rose,Milk,Violet,Gold];
    static readonly Typeface Japanese=new(new FontFamily("Yu Gothic, Meiryo, MS Gothic"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    static DrawingGroup? city;
    static Pen Edge(Brush color,double size)=>new(color,size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    static void Box(DrawingContext dc,Brush color,double x,double y,double w,double h)=>dc.DrawRectangle(color,null,new Rect(x,y,w,h));
    static void Dot(DrawingContext dc,Brush color,double x,double y,double r)=>dc.DrawEllipse(color,null,new Point(x,y),r,r);
    static void Shape(DrawingContext dc,Brush color,string path)=>dc.DrawGeometry(color,null,Geometry.Parse(path));
    static void Stroke(DrawingContext dc,Brush color,double size,string path)=>dc.DrawGeometry(null,Edge(color,size),Geometry.Parse(path));
    static void Line(DrawingContext dc,Brush color,double size,double x,double y,double u,double v)=>
        dc.DrawLine(Edge(color,size),new Point(x,y),new Point(u,v));
    static void At(DrawingContext dc,double x,double y,double sx,double sy)=>
        dc.PushTransform(new MatrixTransform(sx,0,0,sy,x,y));
    static void Glow(DrawingContext dc,Brush source,double x,double y,double rx,double ry,double power=.65)
    {
        var c=((SolidColorBrush)source).Color;
        dc.PushOpacity(power);
        dc.DrawEllipse(new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)),null,new Point(x,y),rx,ry);
        dc.Pop();
    }
    static void Moon(DrawingContext dc,double x,double y,double scale)
    {
        Glow(dc,Violet,x,y,2.45*scale,2.45*scale,.78);
        Dot(dc,Blend(88,"#FFFAFF","#D6CAFF","#B395FF"),x,y,scale);
        dc.PushOpacity(.16);
        Dot(dc,Violet,x-scale*.42,y-scale*.3,scale*.23);
        Dot(dc,Violet,x+scale*.34,y+scale*.3,scale*.32);
        dc.Pop();
    }
    static void Stars(DrawingContext dc,double width,double height,int count)
    {
        var r=new Random(101);
        for(int i=0;i<count;i++){
            var x=r.NextDouble()*width;var y=r.NextDouble()*height;
            Dot(dc,i%4==0?Milk:Violet,x,y,r.NextDouble()*.48+.22);
            if(i%17==0){
                Line(dc,Milk,.55,x-1.25,y,x+1.25,y);
                Line(dc,Milk,.55,x,y-1.7,x,y+1.7);
            }
        }
    }
    // Place the signs independently from the mirrored architecture, so that
    // lettering on both sides of the street reads in its normal direction.
    static void Sign(DrawingContext dc,string text,double x,double y,double size,Brush neon)
    {
        double w=size+5,h=size*text.Length+6;
        Glow(dc,neon,x+w/2,y+h/2,w*1.5,h,.47);
        var box=new Rect(x,y,w,h);
        dc.DrawRoundedRectangle(Midnight,Edge(neon,2.1),box,2,2);
        dc.DrawRoundedRectangle(null,Edge(Milk,.57),box,2,2);
        for(int i=0;i<text.Length;i++){
            var glyph=new FormattedText(text[i].ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                Japanese,size,neon,1).BuildGeometry(new Point());
            var b=glyph.Bounds;
            At(dc,x+(w-b.Width)*.5-b.Left,y+3+size*i+(size-b.Height)*.5-b.Top,1,1);
            dc.DrawGeometry(neon,Edge(neon,.24),glyph);
            dc.Pop();
        }
    }

    static void Shopfronts(DrawingContext dc,bool right)
    {
        At(dc,right?390:0,0,right?-1:1,1);
        var shutters=Blend(85,"#222751","#171331","#0C0C24");
        var windows=Blend(86,"#3C3F85","#202953","#30225F");
        var edge=Ink("#55539F");
        double[] edges=[0,53,89,118,141,158,176];
        for(int i=5;i>=0;i--){
            double a=edges[i],b=edges[i+1],z=1-a/205;
            double top=88-z*(98+((i+(right?1:0))%3)*21);
            double floor=90+z*17;
            var light=Lights[(i*2+(right?1:0))%Lights.Length];
            Box(dc,shutters,a,top,b-a,floor-top);
            Box(dc,Midnight,a,top,b-a,2*z);
            Box(dc,windows,a,top,(b-a)*.21,floor-top);
            for(double row=top+5*z;row<87-20*z;row+=14*z){
                Box(dc,Midnight,a+z,row,b-a-2*z,z*11.5);
                for(double xx=a+3*z;xx<b-5*z;xx+=7.6*z)
                    Box(dc,((int)xx+i)%4==1?edge:windows,xx,row+z,5.3*z,8*z);
                Line(dc,edge,.53,a,row+11*z,b,row+10*z);
            }
            double door=90-19*z;
            Box(dc,Midnight,a,door,b-a,floor-door);
            for(double xx=a+2*z;xx<b-6*z;xx+=9*z){
                Box(dc,Blend(90,"#11113A",i%2==0?"#4E3264":"#2D4E82","#17183F"),xx,door+3*z,7.6*z,27*z);
                Line(dc,light,z*.7,xx,door+4*z,xx,door+15*z);
            }
            Line(dc,Midnight,7*z,a,door,b,door+2*z);
            Line(dc,light,2.7*z,a,door,b,door+2*z);
            Line(dc,Milk,.7*z,a,door,b,door+2*z);
            Line(dc,edge,1.1*z,a,floor,b,floor-2*z);
            Box(dc,Midnight,b-3*z,top,3*z,floor-top-2*z);
            if(i%2==0)Line(dc,light,z*1.4,b-2*z,top+6*z,b-2*z,door-6*z);
        }
        Stroke(dc,Midnight,1.1,"M12 1Q57 48 146 49 M83 0Q122 38 177 47 M27 15Q71 57 160 61");
        Stroke(dc,Ink("#8379BA"),.45,"M12 3Q57 50 146 51 M83 3Q122 41 177 49");
        for(int i=0;i<4;i++){
            var x=6+i*12;
            Glow(dc,Coral,x,81,10,13,.76);
            dc.DrawEllipse(Blend(90,"#FF4481","#FFB768","#F8447B"),null,new Point(x,81),4,5.6);
            Box(dc,Midnight,x-2.7,75,5.4,1.86);
            Line(dc,Milk,.8,x-1.8,79,x-1.8,82);
        }
        dc.Pop();
    }
    static void Avenue(DrawingContext dc)
    {
        Box(dc,Blend(90,"#272566","#16143F","#0C0E2B"),0,89,390,37);
        var r=new Random(25);
        foreach(var (x,w,color) in new[]{(24,35,Rose),(91,48,Ice),(138,17,Violet),(186,25,Rose),
            (218,16,Gold),(244,21,Ice),(297,45,Rose),(369,33,Violet)}){
            Glow(dc,color,x,110,w*1.7,19,.53);
            for(int i=0;i<20;i++){
                double y=91+r.NextDouble()*35;
                double cx=195+(x-195)*(.6+(y-91)/62)+(r.NextDouble()-.5)*w;
                dc.PushOpacity(r.NextDouble()*.62);
                Box(dc,color,cx,y,r.NextDouble()*w*.84+1,r.NextDouble()*1.2+.38);
                dc.Pop();
            }
        }
        Shape(dc,Ink("#1D1C44"),"M0 91H171L12 126H0Z M390 91H222L382 126H390Z");
        Stroke(dc,Ink("#BA9AB8FF"),1,"M3 126L174 91 M387 126L217 91");
        Stroke(dc,Ink("#895DE2FF"),1.4,"M46 124L116 108 M235 96L267 103");
        for(int i=0;i<38;i++){
            double x=r.Next(390),y=r.Next(95,126);
            Box(dc,i%4==0?Violet:Indigo,x,y,r.Next(3,24),.63);
        }
    }

    static DrawingGroup Street()
    {
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            Box(dc,Blend(90,"#101046","#3834A0","#8A4CC0","#FE6D9F","#502661"),0,0,390,96);
            Glow(dc,Violet,202,65,110,67);
            Stars(dc,390,59,95);Moon(dc,174,26,13);
            Stroke(dc,Ink("#79E497FF"),1.4,"M102 31L149 34H184 M208 20L260 17 M238 24L296 23 M120 42H159");
            Skyline(dc,390,91,40,78,false);
            Tower(dc,212,6,80);
            Skyline(dc,390,92,22,5,false);
            Glow(dc,Rose,200,89,37,16,.65);
            Avenue(dc);
            Shopfronts(dc,false);Shopfronts(dc,true);
            Sign(dc,"ラーメン",9,6,13,Rose);Sign(dc,"東京",59,18,16,Ice);
            Sign(dc,"バー",99,30,10,Gold);Sign(dc,"寿司",127,56,8,Rose);
            Sign(dc,"ゲーム",354,1,16,Ice);Sign(dc,"カラオケ",312,23,11,Rose);
            Sign(dc,"夜",277,31,14,Violet);Sign(dc,"喫茶",249,53,8,Ice);
            foreach(double x in new[]{122,163,231,269}){
                Line(dc,Midnight,1.8,x,94,x,58);
                Line(dc,Midnight,1.8,x,58,x+(x<195?6:-6),58);
                double light=x+(x<195?6:-6);
                Glow(dc,Gold,light,60,10,15);Dot(dc,Milk,light,59,1.7);
            }
            // A solitary umbrella and its broken reflection give the street scale.
            Glow(dc,Violet,181,98,22,13,.45);
            Shape(dc,Midnight,"M180 86H185L187 99 184 100 185 106H182L181 99 179 106H176L178 98H176Z");
            Dot(dc,Midnight,181,85,2.9);
            Stroke(dc,Midnight,1.3,"M184 95L181 77");
            Shape(dc,Blend(89,"#FFD1BD","#FC457B","#872350"),"M170 84 Q172 76 181 76 Q190 76 193 84 Q186 82 182 84 Q176 82 170 84Z");
            Stroke(dc,Milk,.69,"M170 84Q172 76 181 76 Q190 76 193 84 M181 76Q176 78 175 83");
            Stroke(dc,Midnight,.95,"M165 106H189 M172 108H182 M178 111H188 M174 112H183 M175 115H186");
            Stroke(dc,Rose,1.4,"M176 119H190 M169 121H184");
        }
        scene.Freeze();
        return scene;
    }
    internal static void District(DrawingContext dc,double w,double h)
    {
        dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h),Math.Min(13,h/8),Math.Min(13,h/8)));
        At(dc,0,0,w/390,h/126);
        dc.DrawDrawing(city??=Street());dc.Pop();dc.Pop();
    }
    internal static void Strip(DrawingContext dc,double start,double end,double height,bool right)
    {
        double w=end-start;
        if(w<32||height<=0)return;
        dc.PushClip(new RectangleGeometry(new Rect(start,0,w,height)));
        At(dc,start,0,1,height/24);
        double fade=Math.Min(.23,33/w);
        var mask=Blend(0,"#00FFFFFF","#FFFFFF","#FFFFFF","#00FFFFFF").Clone();
        mask.GradientStops[1].Offset=fade;mask.GradientStops[2].Offset=1-fade;
        dc.PushOpacityMask(mask);
        Box(dc,Blend(90,"#111136","#342D85","#8D51C5","#FF77B9"),0,0,w,24);
        Stars(dc,w,12,(int)(w/8));
        Glow(dc,right?Ice:Rose,w*.5,16,w*.27,14,.7);
        if(!right&&w>86)Moon(dc,w*.39,8,5.3);
        if(right&&w>110){
            double star=w*.76;
            Line(dc,Blend(10,"#8BF8FF","#00BAA2FF"),.95,star,7,star+24,1);
            Dot(dc,Milk,star,7,1.12);
        }
        Skyline(dc,w,23,12,right?29:13,true);
        double tx=w*(right?.48:.55);
        if(right){
            // Thin cables and cyan deck of a suspension bridge.
            double len=Math.Min(132,w*.79);
            At(dc,tx-len/2,0,len/120,1);
            Stroke(dc,Midnight,3,"M28 7V23 M92 7V23 M0 20H120");
            Stroke(dc,Ice,Math.Clamp(109/len,.85,1.75),"M28 7V23 M92 7V23 M0 20H120 M0 18Q19 14 28 8Q60 27 92 8Q101 14 120 18");
            Dot(dc,Rose,28,6,1.1);Dot(dc,Rose,92,6,1.1);
            dc.Pop();
        }else{
            Glow(dc,Rose,tx,12,14,13);
            At(dc,tx-12,-1,1,1);
            Mark(dc);dc.Pop();
        }
        Box(dc,Midnight,0,21.5,w,2.5);
        Box(dc,Blend(0,"#14264D","#36EBFF","#E95FFC","#6850DF","#579CFC"),0,21.5,w,.8);
        dc.Pop();dc.Pop();dc.Pop();
    }
    internal static void Side(DrawingContext dc,double w,double h)
    {
        dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
        At(dc,0,0,w/24,h/125);
        Box(dc,Blend(90,"#00222052","#2E287D","#8946AA","#FF618B"),0,0,24,125);
        Stars(dc,24,69,22);Moon(dc,9,40,5.6);
        Tower(dc,13,54,63);
        Skyline(dc,24,123,21,37,true);
        Box(dc,Ice,0,122,24,.7);
        Box(dc,Midnight,0,123,24,2);
        dc.Pop();dc.Pop();
    }
    internal static void Mark(DrawingContext dc)
    {
        Glow(dc,Rose,12,12,11,11,.46);
        Stroke(dc,Blend(90,"#FFE798","#FF7A9D","#F06CFF"),2.15,
            "M12 1V5 M11.5 5Q11 14 4 22 M12.5 5Q13 14 20 22 M8 16H16 M8 18L16 22 M16 18L8 22");
        Stroke(dc,Ice,2,"M9 9.5H15 M6.5 15.5H17.5");Dot(dc,Milk,12,2,1.2);
    }
    static void Tower(DrawingContext dc,double x,double y,double height)
    {
        At(dc,x,y,height/84,height/84);
        Glow(dc,Coral,0,48,31,46,.45);
        Glow(dc,Rose,0,18,10,23);
        Stroke(dc,Coral,2,"M0 0V19 M-1 19L-3 37Q-6 64 -22 84 M1 19L3 37Q6 64 22 84");
        Stroke(dc,Gold,1.7,"M-1 19L3 37 -6 51 10 65 -17 77 M1 19L-3 37 6 51 -10 65 17 77");
        Stroke(dc,Gold,1.8,"M-19 82Q0 52 19 82 M-13 71H13 M-5 44H5 M-8 57H8 M-9 62H9");
        Stroke(dc,Milk,1.1,"M0 2V6 M0 9V13 M-2 29H2 M-4 39L-5 46 M4 39L5 46 M-11 65L-16 75 M11 65L16 75");
        Box(dc,Coral,-4,24,8,4);Box(dc,Milk,-4,25,8,1.55);
        Box(dc,Midnight,-9,48,18,6);Box(dc,Gold,-9,48,18,1.7);
        Box(dc,Coral,-9,53,18,2);
        for(int i=-7;i<8;i+=2)Box(dc,Milk,i,50,1,1.7);
        Dot(dc,Rose,0,0,2);Dot(dc,Milk,0,0,1);
        dc.Pop();
    }
    static void Skyline(DrawingContext dc,double width,double floor,double height,int seed,bool small)
    {
        var rng=new Random(seed);
        double unit=small?1:2.6;
        Brush[] wall=[Ink("#343269"),Ink("#222356"),Ink("#191743"),Ink("#101331"),Midnight];
        for(int layer=0;layer<2;layer++){
            for(double x=0;x<width;){
                double bw=unit*(3+rng.Next(8));
                double top=floor-height*((layer==0?.38:.09)+rng.NextDouble()*(layer==0?.61:.56));
                var c=wall[rng.Next(3)+layer*2];
                Box(dc,c,x,top,bw,floor-top);
                if(rng.Next(3)==0)Box(dc,c,x+bw*.3,top-unit,bw*.48,unit);
                if(rng.Next(5)==0){
                    Line(dc,c,unit*.5,x+bw*.5,top,x+bw*.5,top-3*unit);
                    Dot(dc,Rose,x+bw*.5,top-3*unit,.51*unit);
                }
                var neon=Lights[rng.Next(Lights.Length)];
                if(rng.Next(4)==0)Box(dc,neon,x+.5,top,bw-1,unit*.48);
                for(double a=x+unit;a<x+bw-unit;a+=2.3*unit)
                    for(double b=top+unit*1.3;b<floor-unit;b+=unit*2.1)
                        if(rng.NextDouble()<.42)Box(dc,rng.Next(5)==0?neon:Violet,a,b,unit*1.17,unit*.66);
                x+=bw;
            }
        }
    }
}
