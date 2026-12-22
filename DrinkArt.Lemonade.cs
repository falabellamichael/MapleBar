using static MapleBar.Paint;

namespace MapleBar;

internal sealed partial class DrinkArt
{
    static void LemonMark(Scene a){
        a.Push(11,14,.45,24);
        a.Stroke("72470B",5,"M-23 0Q-16 -21 4 -17Q16 -15 23 0Q10 23 -11 15Q-20 11 -23 0Z");
        WholeLemon(a,0,0,1,0);a.Pop();
        a.Fill("10633D","M11 7Q10 -1 22 1Q19 10 11 7Z");
        a.Stroke("FFFDE3",1.3,"M5 12Q7 9 10 10");
    }
    static void WholeLemon(Scene a,double x,double y,double scale,double angle){
        a.Push(x,y,scale,angle);
        a.Fill(Blend(62,"#FFFF98","#FFEE1F","#FFC20D","#F48309"),
            "M-25 1Q-26 -2 -21 -4C-13 -22 10 -21 20 -6Q27 -3 24 2L20 5Q8 21 -9 16Q-18 13 -21 5Z");
        a.Fill("AEFFFFAB","M-18 -5Q-10 -18 5 -14Q-7 -13 -18 -5");
        a.Stroke("6BC78505",.9,"M19 2L22 2 M14 6L16 7 M-13 9L-11 10");
        for(int i=0;i<14;i++)a.Dot("92E59713",i*17%23-10,2+i*7%10,.48);
        a.Pop();
    }
    static void Slice(Scene a,double x,double y,double r,double tilt=0){
        a.Push(x,y,r/20,tilt);
        a.Dot("EC9208",0,0,20.7);a.Dot("FFDC0A",0,0,20);
        a.Dot("FFFFD5",0,0,17.6);
        var pulp=Blend(60,"#FFED4D","#FFE346","#FFC516");
        for(int i=0;i<9;i++){
            a.Push(0,0,1,i*40);
            a.Fill(pulp,"M0 -2L-4.5 -14Q-5 -15 -3 -15.5Q0 -16.6 4 -15.4Q5 -15 4.4 -13.6L.8 -2Z");
            a.Stroke("9FFFFFB3",.8,"M-2 -12L0 -5 M1 -14V-8");
            if(i%3==1)a.Oval("FFFFDF",.7,-7,.7,1.65);
            a.Pop();
        }
        a.Dot("FFFEEE",0,0,2.2);a.Pop();
    }
    static void CitrusLeaf(Scene a,double x,double y,double scale,double angle){
        a.Push(x,y,scale,angle);
        a.Fill(Blend(60,"#0A6242","#198750","#7DB622"),"M0 0Q0 -23 37 -14Q23 10 0 0Z");
        a.Fill("61004D35","M0 0Q9 -9 37 -14Q8 -25 0 0Z");
        a.Stroke("95C3EE69",.95,"M0 0Q10 -9 32 -13 M14 -7L17 -12 M20 -9L25 -7");
        a.Pop();
    }
    static void CitrusBloom(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        for(int i=0;i<5;i++){
            a.Push(0,0,1,i*72);a.Oval("FFFFFA",0,-4,2.6,4.1);a.Pop();
        }
        a.Dot("FFB507",0,0,2.2);a.Pop();
    }
    static void LemonGlass(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        const string glass="M-34 0Q-34 -6 0 -6Q34 -6 34 0L27 67C26 76 -26 76 -27 67Z";
        a.Fill(Blend(10,"#EAFFFFFF","#80DCFFF4","#B2EFFFFB","#DAA7DDE0"),glass);
        a.Clip(glass);
        a.Box(Blend(87,"#FFF787","#FFEA22","#FFCF00","#F8AB08"),-35,7,70,61);
        a.Oval("FFF991",0,7,33,5);
        Slice(a,8,39,23,16);Slice(a,-24,58,16,7);
        a.Push(8,24,1,15);a.Box("99417E47",-2,-47,5,89);a.Pop();
        Ice(a,-10,21,1.12,-22);Ice(a,22,17,.78,23);Ice(a,-22,39,.83,7);
        a.Box(Blend(0,"#E2FFFFFF","#54FFFFEE","#08FFFFBC","#28FFFDEA","#A6FFFFFF"),-33,0,66,66);
        for(int i=0;i<30;i++){
            double cx=(i*31)%49-24,cy=14+i*23%48;
            a.Dot("70C18408",cx+.3,cy+.5,.6+i%4*.33);
            a.Dot("CCFFFFE1",cx,cy,.56+i%4*.32);
        }
        a.Stroke("FAFFFFFF",2.35,"M-27 4L-21 60 M27 10L22 56 M-24 65Q1 72 25 65");
        a.Pop();
        a.Stroke("DBFFFFFA",1.85,glass);
        a.Ring("EFFFFFFF",1.6,0,0,34,5.7);
        a.Push(13,5,1,19);
        a.Box("00876A",-3,-49,6,53,1);
        for(int i=0;i<7;i++){a.Push(0,-44+i*7);a.Fill("FFFFF5","M-3 -2L3 1V4L-3 1Z");a.Pop();}
        a.Oval("004C41",0,-48.5,2.5,.8);a.Pop();
        CitrusLeaf(a,0,3,.83,-98);CitrusLeaf(a,0,2,.68,-45);
        Ice(a,-2,2,.77,18);Ice(a,18,4,.71,-11);
        Slice(a,-28,-6,18.3,13);
        a.Stroke("FFFFFF",1.3,"M-32 1Q-20 6 4 5.5");
        a.Pop();
    }

    static void Villa(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        a.Box("FFF7D7",0,0,13,11);a.Box("FFB45D",9,0,4,11);
        a.Fill("CE582D","M-1 0L2 -3H11L14 0Z");
        a.Box("185B62",2,2,1.6,2.5);a.Box("185B62",5.7,2,1.6,2.5);
        a.Box("883F20",3.5,7,2.5,4,1);a.Pop();
    }
    static void Sail(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        a.Fill("FFFFF9","M-1 -22V-3H-10Q-9 -10 -1 -22Z M1 -15L9 -3H1Z");
        a.Fill("FFD221","M1 -15L9 -3H6Z");
        a.Fill("075068","M-12 -1H11L7 2H-8Z");
        a.Oval("94FFFFDC",0,3,15,.55);a.Box("8FF9FFCD",-4,5,11,.7);
        a.Pop();
    }
    static void CitrusCoast(Scene a){
        a.Box(Blend(90,"#5ED9EB","#BCF6EB","#FFFFBC"),0,0,390,70);
        a.Glow("F9FFF583",161,34,87,82);a.Dot("FFFFED",161,34,20);
        a.Fill("C4FFFFF8","M70 33Q98 29 104 30Q116 23 124 31L150 33Z M170 20Q188 18 195 17Q205 11 213 17L245 20Z M192 44L235 40L259 44Z");
        Birds(a,"1F6366",184,32,.82);
        a.Fill("81CBB2","M0 21L100 51L113 45L136 55L156 59L172 66L203 58L233 47L246 50L271 36L390 12V70H0Z");
        a.Fill("2BA991","M183 68L208 62L222 51L235 54L277 38L390 48V74Z");
        a.Box(Blend(90,"#059EA7","#27CED1","#83EAD7","#0FADBC"),0,67,390,35);
        a.Glow("BFF9FF91",161,83,44,21);
        for(int i=0;i<21;i++){
            double y=68+i*1.55;
            a.Box("9CFFFFD6",161-Math.Sin(i*52)*(6+i)-i*.84,y,3+i*1.34,.84);
            a.Box("91D7FFFC",i*47%356,y,5+i%5*3,.55);
        }
        a.Fill("C39353","M0 26L82 56L103 70L113 71L136 86L92 91L62 101H0Z");
        a.Fill("417844","M0 31L85 57L126 78L137 85L73 77L31 104H0Z");
        for(int i=0;i<8;i++)a.Oval("165C3F",43+i*9,44+i*4,1.5+i%2,7+i*5%6);
        for(int i=0;i<6;i++)Villa(a,42+i*10,44+i*4,.7+i%3*.12);
        for(int i=0;i<7;i++)Villa(a,44+i*11,57+i*3,.9-i%3*.09);
        a.Fill("145941","M0 39Q35 68 54 66L64 74L93 77L107 86L95 88L52 93L38 103H0Z");
        a.Stroke("A4FFFDCE",1.2,"M138 86L100 89 M111 91L58 95 M222 70L240 70");
        Sail(a,201,85,.98);Sail(a,146,76,.47);
        a.Star("FFFFE3",169,90,3.2);a.Star("FFFFE3",225,78,2);
        a.Fill("156A50","M303 87L339 72L360 41L391 27V104H289Z");
        for(int i=0;i<7;i++)CitrusLeaf(a,381,89,.9+i*.06,-161+i*15);

        // Overhanging lemon bough above the terraced village.
        a.Stroke("684618",5,"M-8 18Q26 1 122 -6 M16 10L28 30");
        a.Stroke("618126",2,"M33 9L47 27 M62 2L78 14 M88 0L108 13");
        CitrusLeaf(a,41,8,1.1,144);CitrusLeaf(a,76,12,.86,157);
        WholeLemon(a,24,44,1.04,79);WholeLemon(a,80,23,.83,56);
        CitrusLeaf(a,27,20,1,208);CitrusLeaf(a,25,22,.86,32);
        CitrusLeaf(a,49,0,.88,79);CitrusLeaf(a,74,7,.74,10);
        CitrusLeaf(a,96,0,.98,55);CitrusLeaf(a,114,-4,.73,34);
        CitrusBloom(a,35,18,.9);CitrusBloom(a,97,7,.67);
        CitrusLeaf(a,-3,84,.93,-48);CitrusLeaf(a,-1,87,1.05,-10);
        CitrusLeaf(a,0,102,1.4,3);CitrusBloom(a,15,87,.72);

        // Sunlit terrace, shadows and a cut wheel of lemon in front of the glass.
        a.Box(Blend(88,"#FFFDEE","#FFE69A","#FFDE7D"),0,99,390,28);
        a.Fill("49DB901B","M0 105L390 103V104L0 107Z M0 117L390 115V117L0 119Z");
        a.Oval("58D78318",289,115,97,6.8);a.Oval("6FD9830D",253,117,55,2.5);
        LemonGlass(a,275,47,.98);
        CitrusLeaf(a,343,103,1.23,-26);CitrusLeaf(a,345,103,1.14,12);
        WholeLemon(a,343,94,1.1,16);CitrusLeaf(a,348,78,.98,-7);
        Slice(a,317,103,19.4,-9);CitrusBloom(a,366,110,.88);
        Ice(a,229,109,.93,17);Ice(a,209,114,.68,-12);
        a.Star("FFFFFF",303,67,4);a.Star("FFFFFF",255,26,3.5);
        for(int i=0;i<6;i++)CitrusLeaf(a,i*8-4,134,1+i%3*.2,-93+i*20);
        WholeLemon(a,78,129,.88,-16);CitrusBloom(a,32,114,1.04);CitrusBloom(a,47,119,.62);
    }
    static void CitrusSide(Scene a){
        CitrusLeaf(a,4,23,.48,-25);CitrusBloom(a,8,21,.73);
        Slice(a,14,45,6.7);a.Star("A66F06",5,61,2.3);
        a.Fill("1DC9C3","M0 95Q11 98 24 87V125H0Z");
        a.Box("FFDE79",0,110,24,15);
        LemonGlass(a,13,85,.29);CitrusLeaf(a,2,120,.49,-20);
        WholeLemon(a,14,117,.37,24);CitrusBloom(a,5,117,.48);
    }
    static void CoastStrip(Scene a,double width,bool right){
        a.Box(Blend(90,"#90E7F0","#E9F8C6","#FFF386"),0,0,width,17);
        double sun=width*(right?.64:.35);
        a.Glow("F7FFFF99",sun,10,31,21);a.Dot("FFFFE9",sun,10,7);
        for(int i=0;i<width+40;i+=32)
            a.Oval("42AD8F",i,20+2.2*Math.Sin(i*.07),24,7);
        a.Box(Blend(90,"#059CAB","#5AECDB"),0,16,width,8);
        for(int i=0;i<4;i++)a.Box("C6FFFFB4",sun-4+i%2*4-i*2,16+2*i,8+3*i,.8);
        for(int i=0;i<width;i+=21)a.Box("A1FFFEC8",i,17+i%6,9,.72);
        if(width<98){
            if(width>=68)Slice(a,width*(right?.31:.68),13,8);
            return;
        }
        Sail(a,sun+(right?-21:21),20,.59);
        double tree=width*(right?.24:.74);
        CitrusLeaf(a,tree,-1,.73,144);CitrusLeaf(a,tree,-1,.92,43);
        WholeLemon(a,tree,11,.47,62);CitrusBloom(a,tree-9,6,.55);
        if(width<218)return;
        Birds(a,"146264",sun-34,6,.41);
        double town=width*(right?.87:.12);
        a.Oval("1B8454",town,19,26,5.5);
        for(int i=0;i<5;i++)Villa(a,town-20+8*i,9+Math.Abs(i-2)*1.8,.66);
        if(width>375){
            Sail(a,sun+(right?52:-52),19,.32);
            double glass=width*(right?.10:.89);
            a.Oval("FFF28E",glass,23,30,3);LemonGlass(a,glass,9,.19);Slice(a,glass+9,18,4.7);
        }
    }
}
