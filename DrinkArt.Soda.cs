using System.Windows.Media;
using static MapleBar.Paint;

namespace MapleBar;

internal sealed partial class DrinkArt
{
    static void Palm(Scene a,double x,double y,double size,string ink){
        a.Push(x,y,size);
        a.Fill(ink,"M-3 0Q4 -22 0 -44Q8 -23 3 0Z");
        a.Push(0,-41);
        a.Fill(ink,"M0 0Q-17 -16 -26 7L-17 0 -18 3 -8 -2 -13 2Z M0 0Q-14 -4 -12 18L-8 11 -7 14 -5 6 -4 8Z M0 0Q-3 -18 -21 -12L-11 -10 -14 -9 -7 -7 -10 -7Z M0 0Q2 -18 18 -16L11 -12 15 -13 7 -9 9 -9Z M0 0Q13 -14 25 1L15 -3 18 0 7 -3 10 -1Z M0 0Q15 -5 15 15L8 7 10 12 4 5 5 9Z");
        a.Pop();a.Pop();
    }
    static void Fizz(Scene a,double x,double y,double r){
        a.Ring("8CFFC69A",.6,x,y,r,r);
        a.Dot("F7FFEDDB",x-r*.4,y-r*.55,Math.Max(.45,r*.23));
    }
    static void Bottle(Scene a,double x,double y,double size,double tilt){
        a.Push(x,y,size,tilt);
        const string glass="M-6 3H6L7 14Q7 25 12 33Q17 39 16 54Q10 76 14 87Q18 105 13 109Q0 112 -13 109Q-18 105 -14 87Q-10 76 -16 54Q-17 39 -12 33Q-7 25 -7 14Z";
        a.Fill(Blend(0,"#8AD9DD","#172E31","#4A1719","#0A0E14","#7D9896","#DCFFFF"),glass);
        a.Stroke("FFD4AA",.85,glass);
        a.Clip(glass);
        a.Box(Blend(0,"#ED6422","#62150A","#1A0D0A","#411006","#AC5215"),-15,20,30,86);
        a.Oval("D57823",0,20,6,1.6);
        a.Oval("3E1206",0,21,5,.7);
        for(int i=-2;i<=2;i++){
            a.Push(i*5.4,0);
            a.Stroke("79FFA843",1.15,"M0 34Q-2 40 0 48M0 69Q-1 86 0 101");
            a.Pop();
        }
        a.Stroke("D3FFEFCB",1.6,"M-4 7L-4 14 M-6 26Q-7 31 -10 34Q-14 40 -13 51 M-11 70Q-9 80 -12 93L-12 100");
        a.Stroke("A6FFEBDC",.85,"M4 6L5 22 M12 36L14 47 M10 75L12 96 M-11 107Q1 109 12 106");
        a.Box(Blend(0,"#A80016","#F4322B","#EA001E","#940011"),-17,45,34,21);
        a.Fill("FFF7E6","M-16 60 C-6 53 1 71 15 56 C7 70 -2 62 -16 61Z");
        a.Lettering("Coca-Cola","Brush Script MT, Segoe Script","FFF6ED",-13.7,48,27,10.4);
        a.Pop();
        a.Box(Blend(90,"#FF9170","#EB0017","#820E15"),-7.4,0,14.8,5,1.5);
        for(int i=-6;i<=6;i+=2)a.Line("FFB5A1",.65,i,1.7,i-.45,4.4);
        a.Stroke("FFF4DD",1,"M-6 6Q0 7 6 6");
        a.Pop();
    }

    static void Coupe(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        a.Oval("BF190C1A",0,4,43,3.6);
        a.Fill(Blend(90,"#FF8062","#EC1020","#890818"),"M-41 -12L-25 -10L-15 -18Q-12 -20 1 -20L15 -11L34 -8Q41 -7 40 -1L33 3H-41Z");
        a.Fill("261427","M-22 -10L-13 -17 -7 -17 -6 -10Z M-4 -10V-17H1L12 -10Z");
        a.Stroke("FFE5C1",1.1,"M-41 -12L-23 -10 14 -10 M-22 -11L-14 -18 1 -18 15 -10 M-40 -8L-12 -3 33 -6 M-42 1L39 1");
        foreach(int wheel in new[]{-25,24}){
            a.Dot("210D19",wheel,0,6.6);a.Dot("FFDFC5",wheel,0,4.3);a.Dot("735466",wheel,0,3);a.Dot("FFF9EC",wheel-1,-1,1.45);
        }
        a.Box("FFE0C4",35,-6,5,4,1);a.Box("FFAEA2",-41,-10,3,4,1);
        a.Glow("CBFFAB5F",40,-4,10,9);
        a.Pop();
    }
    static void Diner(Scene a){
        a.Box(Blend(90,"#110E23","#69152D","#FF4629","#FFAC56"),0,0,390,85);
        a.Glow("B4F41937",125,48,113,74);
        Specks(a,86,390,49,"DBFFE2C9",41);
        a.Dot("FFD48D",200,47,23);a.Glow("A7FFD482",200,47,45,44);
        for(int i=0;i<5;i++)a.Box("A8DE3821",170,49+i*4,56,i*.4+.35);
        a.Fill("813043","M0 38L32 26 66 46 112 36 138 58 185 50 234 66 300 30 390 42V88H0Z");
        a.Fill("481729","M0 46L42 33 89 62 128 55 164 71 213 59 250 66 390 54V90H0Z");
        for(int i=0;i<39;i++){
            double h=4+(i*13%17);
            a.Box("311529",10*i,79-h,10.2,h);
            for(int n=0;n<i%4;n++)a.Box("DE7653",10*i+2+n*2.6,81-h,1.3,1.9);
        }
        a.Box(Blend(90,"#A82731","#431126","#1A0C19","#3C1018"),0,79,390,47);
        a.Fill("361021","M0 79H190L0 117Z");
        a.Fill("FFE0AB","M188 81L73 126H50Z M185 81L0 104V101Z");
        a.Fill("FD6254","M190 81L95 126H82Z");
        for(int i=0;i<44;i++){
            double x=103+i*61%294,y=81+i*17%44;
            a.Box(i%3==0?"6BFFA359":"77DD2533",x,y,4+i*7%26,.5+i%3*.25);
        }
        // Porcelain roadside sign, edged with bulbs.
        a.Box("301120",104,32,6,57);a.Box("FA7751",108,36,1,52);
        a.Glow("AEFA1629",108,43,55,55);
        a.Dot("31081A",106,43,34.5);a.Ring("FFA07F",1,106,43,33,33);
        a.Dot("EC0923",106,43,30);a.Ring("FFEBB6",1,106,43,29,29);
        for(int i=0;i<28;i++){
            double t=i*Math.PI/14;a.Dot("FFF1CC",106+31.5*Math.Cos(t),43+31.5*Math.Sin(t),.73);
        }
        a.Push(106,42,1,-10);
        a.Lettering("Coca-Cola","Brush Script MT, Segoe Script","FFF9DF",-27,-11,54,20);
        a.Fill("FFF7E2","M-21 11C-3 3 5 22 22 8C9 26 -2 9 -21 11Z");a.Pop();
        Palm(a,6,89,1.72,"170F1A");Palm(a,33,83,1.14,"240D1B");
        Palm(a,158,81,.76,"291127");Palm(a,171,80,.61,"291127");Palm(a,380,76,1.77,"180F1B");
        // Chrome roof, glowing red tube and alternating tiles along the counter.
        a.Box("3B0D1B",237,45,157,49);
        a.Box(Blend(90,"#F85A42","#961529","#501426"),238,69,154,21);
        for(int i=0;i<11;i++){
            int x=241+i*14;
            a.Box(Blend(100,"#FFB960","#FFEEE3","#FF7957"),x,50,11,19,1.7);
            a.Box("913444",x,53,11,.9);a.Box("691728",x,64,11,1.2);
            a.Box("C0472690",x+1,65,3,4);a.Box("962331",x+7,62,3,7,1.4);
        }
        for(int i=0;i<40;i++)a.Box("FFEED5",238+4*i,73+i%2*4,4,4);
        a.Box("150F1C",227,38,168,11,5);
        a.Box("F32035",230,37,168,4,2);
        a.Box("FFD4AD",231,37,168,1.4,1);
        a.Box("FF6672",230,44,169,2,1);
        a.Box("FFE7B0",239,47,161,1.2);
        a.Glow("82FF2642",296,28,67,24);
        a.Lettering("D I N E R","Bahnschrift, Arial","EB3444",254,17,86,19);
        a.Lettering("D I N E R","Bahnschrift, Arial","FFF2BD",254,16,86,19);
        a.Star("FFDBA8",246,24,8);a.Star("FFDBA8",348,23,5);
        a.Box("55101E",350,50,27,14,3);a.Lettering("OPEN","Arial Black","FFB28A",353,54,21,6);
        a.Box("F45B58",238,85,155,2);a.Box("EAC7AC",236,90,160,2);
        a.Glow("65FD0E32",300,106,122,20);
        Coupe(a,288,97,1.13);
        a.Fill("39111E","M0 105Q85 122 153 126H0Z");
        a.Oval("8A160713",48,118,36,6);
        Bottle(a,63,10,1,8);
        Ice(a,28,112,1.25,-18);Ice(a,70,116,.9,15);
        Fizz(a,75,64,2.1);Fizz(a,34,66,3.3);Fizz(a,38,55,1.3);Fizz(a,41,85,2.4);Fizz(a,78,90,3.9);
        a.Star("FFFFEA",46,43,4);a.Star("FFEDD2",24,104,5);a.Star("FFF6D2",324,85,4);
    }

static void Globe(Scene a,double x,double y,double size){
        a.Push(x,y,size);
        a.Dot("FFFFFF",0,0,11.5);
        a.Fill("F51D31","M-10.4 -1C-9.6 -13.4 6 -14 10 -3.2C3 -6.2 -3 3.4 -10.4 -1Z");
        a.Fill("005AC9","M10.4 .25C10 12 -5.8 14.4 -10 3C-4.5 5.2 3.3 -3.1 10.4 .25Z");
        a.Pop();
    }
    static void Can(Scene a,double x,double y,double size,double tilt){
        a.Push(x,y,size,tilt);
        a.Fill(Blend(0,"#607EB4","#FFFFFE","#88A6C7","#F9FFFF","#5271A5"),
            "M-19 0H19L23 8V86L19 94Q0 97 -19 94L-23 86V8Z");
        a.Box(Blend(0,"#001E68","#096CEF","#0053BD","#042474","#125ADF"),-23,6,46,82,4);
        a.Fill("8F81EDFF","M-20 8L-16 7V84L-20 86Z");
        a.Box("61FFFFFF",-14,9,.7,75);
        a.Oval("E8F9FC",0,1,20.3,2.2);a.Oval("778CB4",0,.65,18,1.3);
        a.Oval("D7E8F9",3,0,6,1.2);
        a.Stroke("F6FFFF",1.1,"M-18 92Q0 95 18 92 M-18 4Q0 7 18 4");
        a.Fill("DFFFFFFF","M-23 61C-4 83 6 50 23 62V67C4 58 -5 92 -23 65Z");
        a.Fill("EB193C","M-23 67C-5 93 5 59 23 69V74C3 62 -8 106 -23 67Z");
        Globe(a,0,30,1.22);
        a.Lettering("PEPSI","Arial Black, Arial","FFFFFF",-17,46,34,9.8);
        var random=new Random(25);
        for(int i=0;i<44;i++){
            double dx=random.Next(-21,22),dy=random.Next(10,86);
            if(Math.Abs(dx)<16&&dy is >14 and <56)continue;
            double r=.44+random.NextDouble()*.94;
            a.Dot("50121B57",dx+.35,dy+.6,r);a.Dot("80B6FAFF",dx,dy,r);
            a.Dot("F2FFFFFF",dx-r*.42,dy-r*.51,r*.48);
        }
        a.Star("FFFFFF",-19,8,4);
        a.Pop();
    }
    static void Wheel(Scene a,double x,double y,double r){
        a.Push(x,y,r/32);
        a.Ring("1260AE",1.6,0,0,31,31);a.Ring("FFFFFF",1,0,0,28,28);
        a.Ring("237ABC",.8,0,0,21,21);
        for(int i=0;i<16;i++){
            double t=i*Math.PI/8,dx=31*Math.Cos(t),dy=31*Math.Sin(t);
            a.Line("F4FFFF",.87,0,0,dx,dy);
            a.Box(i%2==0?"F5263E":"075BB1",dx-2.4,dy-1.2,4.8,4.6,1.35);
            a.Box("F7FFFF",dx-1.6,dy-.5,3.2,1.4,.6);
        }
        a.Stroke("1556AA",2.2,"M-14 35L0 0 14 35 M-8 22H8");
        a.Dot("FF3941",0,0,5);a.Dot("FFFFFF",0,0,2.1);a.Pop();
    }
    static void Parasol(Scene a,double x,double y,double size){
        a.Push(x,y,size,-9);
        a.Line("815D4E",1.9,0,-4,0,34);
        a.Fill("FFFDF3","M-31 3 Q-18 -9 0 -11 Q22 -9 31 3V6Q23 11 16 6Q8 11 0 6Q-8 11 -16 6Q-23 11 -31 6Z");
        a.Fill("F32638","M-31 3Q-18 -9 0 -11Q-13 -5 -16 3V6Q-24 11 -31 6Z M0 -11Q12 -8 16 3V6Q8 11 0 6Z");
        a.Line("9B553F",1.6,0,-11,0,-13);a.Pop();
    }
    static void Boardwalk(Scene a){
        a.Box(Blend(90,"#68CAFF","#BAEEFF","#FFF7D9"),0,0,390,79);
        a.Glow("EBFFFECE",224,40,72,56);
        a.Dot("FFFFF3",222,42,22);
        a.Fill("C3FFFFFF","M0 20H37Q48 7 56 15Q65 12 71 20H117L79 24H0Z M132 43H162 Q168 35 178 40 Q184 34 195 43H226L192 46H151Z M254 19H336Q352 4 364 17L390 17V24Z");
        Birds(a,"155587",152,16,.87);
        a.Fill("8AC6D0","M0 67Q40 47 101 68L130 59 150 63 179 54 202 65 247 50 290 64 390 47V84H0Z");
        a.Fill("358FB6","M0 65L47 60 98 72 148 67 215 74 270 59 306 67 366 50 390 62V80H0Z");
        a.Box(Blend(90,"#087AB6","#48CEE1","#D7FAF3","#409CD6"),0,74,390,52);
        Wheel(a,80,44,33.5);
        for(int i=0;i<28;i++){
            double x=5+i*6,top=64-14*Math.Cos(i*.24)*Math.Cos(i*.24);
            a.Line("467BA2",1,x,top,x,76);a.Line("FCFFFF",.65,x,top,x+6,76);
            a.Line("EB2D3E",1.8,x,top,x+6,64-14*Math.Pow(Math.Cos((i+1)*.24),2));
        }
        a.Box("164785",0,72,182,4,1);
        for(int i=0;i<18;i++)a.Box("18477F",i*10,76,2.5,7);
        a.Fill("F7FFFF","M202 76L212 51V76Z M215 57L225 76H215Z M248 75L254 63V75Z");
        a.Fill("F3263C","M200 77H227L223 80H204Z M213 51L221 54H213Z");
        for(int i=0;i<80;i++){
            a.Box(i%4==0?"A125A8DC":"9EFFFFFF",i*73%393,81+i*17%43,2+i%16,.5+i%3*.26);
        }
        a.Fill("FBDFAB","M0 80Q115 86 152 126H0Z");
        a.Fill("FFF9DF","M0 86Q54 79 155 126H0Z");
        Parasol(a,32,83,1.24);Parasol(a,89,96,.72);
        Palm(a,5,100,1.81,"084579");Palm(a,365,92,1.47,"06518B");Palm(a,390,95,2.14,"07356B");
        // An icy wave curls around the base of the can.
        a.Fill("EFFFFF","M75 126 C150 123 244 96 272 70 Q291 104 344 79Q357 68 370 75L390 61V126Z");
        a.Fill("2ABCE3","M89 126C189 121 240 95 267 82Q286 110 325 91C358 71 364 92 390 65V126Z");
        a.Fill("0564C7","M146 126Q208 123 269 94Q329 119 390 77V126Z");
        a.Fill("FBFBFF","M170 126Q207 106 278 111Q339 117 390 90V110Q337 121 281 115Q207 110 184 126Z");
        a.Fill("F62038","M210 126Q269 112 317 120Q366 120 390 109V126Z");
        Ice(a,251,92,1.1,-21);Ice(a,324,84,1.62,18);
        Can(a,301,11,1.04,12);
        Ice(a,248,113,1.42,10);Ice(a,310,111,1.5,-11);Ice(a,337,113,.88,21);
        Ice(a,347,61,.56,22);Ice(a,262,55,.52,-19);
        a.Star("FFFFFF",261,104,7);a.Star("FFFFFF",320,89,6);a.Star("FFFFFF",253,69,4);
        for(int i=0;i<12;i++)a.Dot("EAFFFFFF",234+(i*29%129),61+i*17%38,.6+i%3*.55);
    }
}
