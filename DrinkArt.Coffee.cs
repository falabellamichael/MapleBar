using System.Windows.Media;
using static MapleBar.Paint;

namespace MapleBar;

internal sealed partial class DrinkArt
{
    static void Pine(Scene a,double x,double y,double size,string color){
        a.Push(x,y,size);
        a.Fill(color,"M0 -22L-3 -15 -1.6 -15.5 -5.3 -9 -3 -10 -7 -4 -4 -5 -8 -1 -1 -2 -1 0 1 0 1 -2 7 -1 4 -5 6 -4 3 -10 5 -9 1.8 -15 3 -14Z");
        a.Pop();
    }
    static void Bean(Scene a,double x,double y,double size,double angle){
        a.Push(x,y,size,angle);
        a.Oval("52231308",1,2,6.9,4.8);
        a.Oval(Blend(125,"#DB8440","#7D3619","#36150F"),0,0,7,5);
        a.Stroke("491E10",1.6,"M-6 0C-2 -4 1 3 6 -.2");
        a.Stroke("F5BC78",.65,"M-6 -.4C-1 -4 2 2 5 -1 M-4 -3L-2 -3.5");
        a.Pop();
    }
    static void Capp(Scene a,double x,double y,double size){
        a.Push(x,y,size);
        // Cold cup with coffee and cream, a domed lid and a striped straw.
        const string glass="M-30 0L-22 74Q0 80 22 74L30 0Z";
        a.Fill(Blend(0,"#96704A","#FFF3DC","#DDBD91","#F0DCB9","#94693F"),glass);
        a.Clip(glass);
        a.Fill("9E8B643E","M-31 19Q-8 42 0 20T30 10V18Q10 9 0 33T-31 26Z M-29 48Q-12 53 -6 43C9 31 11 50 25 35L24 60Q1 43 -9 57T-27 65Z");
        a.Fill("A9FFF1D2","M-28 32Q-9 17 0 32Q11 45 26 17Q15 50 3 41Q-8 28 -28 42Z M-28 67Q-7 50 7 60T27 65L23 77H-23Z");
        a.Fill("9A825936","M-29 0H30L28 9Q23 5 22 14Q18 17 19 28Q15 32 14 18Q13 7 5 9Q-6 16 -13 10Q-23 6 -20 23Q-19 34 -23 26L-27 13Z");
        a.Stroke("ADFFFFFF",3,"M-26 6L-19 71 M25 6L20 61");
        a.Stroke("B7FFFAD6",1,"M-20 11L-19 29 M20 43L19 55 M-19 72Q0 76 19 72");
        a.Pop();
        a.Stroke("F8FBED",1.5,glass);
        a.Dot("FFF6E7",0,38,17);a.Ring("FCF6E4",.9,0,38,19,19);
        a.Leaf(0,38,25,0,true);
        a.Fill("86F0FFFF","M-30 -1C-30 -41 30 -41 30 -1Z");
        a.Stroke("FFFFFF",1.7,"M-30 -1C-30 -41 30 -41 30 -1");
        a.Push(11,-11,1,16);
        a.Box("AF1519",-3,-42,6,44,1);
        for(int i=0;i<6;i++){a.Push(0,-40+7*i);a.Fill("FFF6E5","M-3 0L3 3V6L-3 3Z");a.Pop();}
        a.Box("60FFF6DE",-2.4,-41,1.6,40);a.Pop();
        a.Fill(Blend(90,"#FFFFFF","#F7EBD4","#C8A374"),"M-29 0Q-26 -9 -22 -10Q-23 -15 -15 -16Q-15 -20 -8 -21Q-6 -21 -8 -26Q2 -25 6 -20Q15 -19 17 -13Q26 -12 25 -7Q30 -4 28 0Z");
        a.Stroke("FFF9ED",4,"M-22 -8Q-3 -15 14 -10 M-11 -16Q-1 -21 11 -16 M-12 -4Q12 -6 20 -2");
        a.Stroke("B08A58",2.2,"M-24 -5Q-18 -10 -4 -8T21 -4 M-13 -14Q4 -21 6 -11T21 -7");
        a.Stroke("FFFFFF",2,"M-26 -10Q-21 -21 -10 -24");
        a.Box(Blend(90,"#FAFFFF","#B2D7C9","#FAFFFF"),-33,-1.5,66,6,2.5);
        a.Pop();
    }
    static void Lakeside(Scene a){
        a.Box(Blend(90,"#9DD7D6","#FFEDD0","#FFD294"),0,0,390,78);
        a.Dot("FFFADE",183,37,26);a.Glow("A8FFFBD5",183,37,53,49);
        a.Fill("B8FFFDF3","M0 18L38 16Q42 11 53 13Q65 5 76 14L122 16L72 19Z M162 25L195 23Q209 15 229 22L260 24Z");
        Birds(a,"665442",122,17,.8);
        a.Fill("DDA577","M0 55L32 27 64 38 92 22 161 58 208 37 228 51 257 26 343 33 390 57V80H0Z");
        a.Fill("7C9990","M0 56L74 45 102 33 115 41 140 26 166 48 183 57 221 47 259 38 302 64 345 38 390 56V80H0Z");
        a.Fill("FFEDD0","M105 48L140 26 166 48 142 34 148 44 136 35 123 46 124 40Z M72 45L102 33 115 41 101 37 96 41 96 38Z");
        a.Fill("567E75","M0 39Q96 70 164 58T321 54L390 41V76H0Z");
        a.Box(Blend(90,"#8CC3A7","#4C9E9A","#0C6769"),0,70,390,56);
        a.Fill("86FCE4B6","M138 70H215L196 75 213 77 178 79 214 82 169 83 192 86 154 90 191 92 132 91 170 87 145 83 167 79 151 76 184 73Z");
        for(int i=0;i<94;i++)a.Box(i%3==0?"ACFFE1AD":"70E8F8D7",i*73%391,71+i*17%46,1+i*3%24,.45+i%4*.18);
        for(int i=0;i<33;i++)Pine(a,i*5,72,.35+Math.Pow(1-i/34d,2)*(1+i*7%11*.13),"214E4B");
        for(int i=0;i<26;i++)Pine(a,225+7*i,72,.25+.027*i+(i*7%13)*.059,"285656");
        a.Fill("164746","M0 64L162 72 113 78 12 95 0 94Z M390 65L222 72 390 89Z");
        a.Push(88,72);
        a.Box("804424",-27,-19,52,23);a.Box("C4793B",-10,-19,28,23);
        a.Fill("A92F1B","M-33 -17L-21 -32H17L30 -17Z");
        a.Fill("FFD597","M-13 -16L4 -33 21 -16Z");a.Fill("85351E","M-8 -16L4 -29 16 -16Z");
        a.Stroke("FFF9D7",1.8,"M-33 -17H-13L4 -33 21 -16H30");
        a.Box("663920",-17,-38,4,9);a.Box("FFD589",.5,-22,7,6);
        for(int i=0;i<5;i++)a.Box("FFE599",-23+10*i,-12,6,8,1);
        a.Box("623D2B",-30,1,83,3);for(int i=0;i<7;i++)a.Box("3F4132",-25+12*i,4,2,5);
        a.Pop();
        Pine(a,13,102,4,"133D39");Pine(a,38,90,2.5,"1F4941");
        a.Fill("BF4123","M159 99Q187 105 213 96Q209 105 199 106H172Q163 106 159 99Z");
        a.Stroke("FFF1CC",1.4,"M159 99Q187 105 213 96");
        a.Line("72432B",2,188,96,204,108);
        a.Fill(Blend(80,"#ECC583","#BA7043","#6E321F"),"M125 126L260 98H390V126Z");
        a.Stroke("774429",1.4,"M211 126L295 98 M296 126L340 98 M365 126L385 98");
        a.Oval("793D2014",302,117,56,6);
        Capp(a,294,48,.93);
        Ice(a,258,111,1.12,-12);Ice(a,241,119,.74,17);Ice(a,332,115,1,14);
        Bean(a,219,119,.79,-15);Bean(a,345,110,.75,21);
        a.Stroke("5B452B",3.1,"M390 4Q359 14 323 16 M372 12Q352 29 355 45");
        foreach(var (x,y,r,angle) in new[]{(367,27,32,-34),(343,11,25,197),(383,49,32,34),(360,45,20,194),(334,39,11,-14),(227,51,10,43)})
            a.Leaf(x,y,r,angle,x%3==0);
    }

static void Cup(Scene a,double x,double y,double size){
        a.Push(x,y,size);
        a.Oval("8B180D0A",4,41,66,9);
        a.Oval(Blend(90,"#E4AC66","#FFF4C9","#BA6D3C","#724123"),0,34,62,14);
        a.Oval(Blend(90,"#855233","#FFF5D9","#FEC677"),0,32,61,12);
        a.Ring("B07247",1,0,32,52,9);
        a.Oval("A2461D0F",8,34,36,6);
        a.Box(Blend(0,"#AC6932","#FFE6B1","#A0522C"),-19,29,38,7,3);
        a.Stroke("BC723A",8,"M38 3C66 -8 66 23 29 24");
        a.Stroke("FFF2C9",5.7,"M38 1C66 -10 66 21 29 23");
        a.Fill(Blend(10,"#A45124","#FCCC86","#FFF7DA","#E3AC61","#9C511F"),
            "M-40 -6C-39 18 -31 32 -13 34H13Q37 31 40 -6Z");
        a.Stroke("FFFFFF",1.9,"M-36 2Q-34 15 -29 20");
        a.Oval("FFF4CC",0,-6,40,13);a.Oval("673115",0,-6,36,10.7);
        a.Oval(Blend(88,"#81350F","#D57D34","#943E0D"),0,-5,34,9);
        a.Ring("F5B458",1,0,-4,31,7.5);
        a.Fill("FFEDBF","M-21 -6Q-20 -11 -9 -8Q-3 -13 6 -9Q21 -11 20 -6Q16 0 0 1Q-20 -1 -21 -6Z");
        a.Stroke("CD722B",1.4,"M-18 -8Q-17 -3 0 -2Q14 -3 16 -8 M-13 -9Q-11 -4 0 -4Q10 -5 10 -9 M-7 -9Q-6 -6 0 -6Q6 -6 6 -10");
        a.Fill("FFF5D7","M-2 -12Q-5 -1 3 4Q0 -8 2 -12Z");
        a.Stroke("A3FFE7B0",2.3,"M-6 -22C-24 -37 20 -40 1 -60 M5 -18C-5 -32 21 -33 13 -47");
        a.Stroke("6BFFF4C6",1.5,"M-15 -26C-33 -36 0 -43 -10 -53");
        a.Pop();
    }
    static void Dome(Scene a,double x,double y,double size){
        a.Push(x,y,size);
        a.Box("52251B",-20,-21,40,28);
        a.Fill(Blend(0,"#B5622E","#F49648","#A04421","#6B2719"),"M-20 -22Q-20 -40 0 -52Q20 -40 20 -22Z");
        a.Stroke("FFC975",1.4,"M-20 -22Q-20 -39 0 -52Q20 -38 20 -22M-10 -22Q-10 -40 0 -52Q10 -38 10 -22M0 -22V-52");
        a.Box("421E13",-22,-23,44,5);a.Box("EDAC5E",-22,-20,44,1.3);
        a.Box("72341A",-3,-58,6,7);
        a.Stroke("51231A",1.5,"M0 -59V-66M-2 -64H2");a.Dot("612517",0,-59,3.2);
        for(int i=-2;i<3;i++){
            a.Box("F6A048",i*8-1.9,-15,3.8,9,1.9);a.Box("FFF3AF",i*8-1.4,-12,2.8,5);
        }
        a.Box("3B201C",24,-39,10,43);a.Box("E3843C",23,-33,12,1.3);
        a.Fill("612B1C","M23 -39L29 -52 35 -39Z");
        a.Box("FFB855",27,-29,4,7,2);
        a.Pop();
    }
    static void Lamp(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        a.Box("26171A",-2,-52,4,52);a.Box("2B1A1B",-4,-16,8,16,2);
        a.Box("492221",-6,-4,12,5,1);
        a.Fill("201116","M-11 -67L0 -78 11 -67 7 -46 -7 -46Z");
        a.Box("251618",-1,-81,2,7);a.Dot("31151C",0,-81,2);
        a.Glow("ADFF9A26",0,-57,19,24);
        a.Fill("FFF2A0","M-8 -65H8L5 -49H-5Z");
        a.Stroke("7B3B22",1.8,"M-4 -66L-3 -49M4 -66L3 -49M-10 -60H10");
        a.Pop();
    }
    static void Waterfront(Scene a){
        a.Box(Blend(90,"#281B2A","#713B36","#D16B32","#FFBF57"),0,0,390,81);
        a.Glow("71FFB350",130,42,86,55);
        Specks(a,92,390,47,"F4FFD898",28);
        a.Dot("FFE4A1",144,40,25);a.Glow("62FFDD77",144,41,45,38);
        a.Fill("6CFFBA69","M13 31L130 36 78 37Z M92 48L156 43H240L147 46Z");
        Birds(a,"592A1C",120,31,.56);
        a.Fill("8A4230","M0 60L40 48 97 53 133 60 191 50 225 56 280 45 390 66V88H0Z");
        for(int i=0;i<30;i++){
            double h=10+i*19%21,x=i*13;
            a.Box(i%2==0?"6E3224":"512427",x,83-h,13.4,h);
            a.Push(x,83-h);a.Fill("40201C","M-1 0L5 -4 14 0Z");
            for(int j=0;j<3;j++)a.Box((j+i)%3==1?"492219":"FFBF61",2+j*4,3,2,5,1);a.Pop();
        }
        Dome(a,77,75,.97);
        a.Fill("361C19","M0 44H18L47 59V81H0Z M184 79L183 53 190 48 198 53V81Z");
        for(int i=0;i<10;i++){
            double x=174+i*6,h=18+i*13%21;
            a.Oval("35221A",x,73-h*.42,3.4,h*.6);
        }
        a.Box(Blend(90,"#EC9543","#743D29","#45251C","#2B161A"),0,80,390,46);
        for(int i=0;i<145;i++){
            double x=i*41%330,y=81+i*13%47;
            a.Box(x is >94 and <165?"D4FFCF72":i%3==2?"ACF98945":"944B2423",x,y,2+i*7%18,.45+i%3*.38);
        }
        // Three arches and their broken reflections on the river.
        a.Fill("351A17","M0 74Q108 63 232 73V90H204Q179 61 155 88H146Q113 59 80 88H72Q43 63 22 90H0Z");
        a.Stroke("F49D50",1.6,"M0 74Q108 63 232 73 M22 88Q43 62 72 87 M80 86Q113 57 146 86 M155 86Q179 60 204 88");
        for(int i=0;i<11;i++){
            double x=9+20*i,y=68+Math.Pow(i-5,2)*.21;
            a.Line("3D201D",1,x,y,x,y-6);a.Dot("FFDA74",x,y-7,1.5);a.Glow("A9FFB347",x,y-7,6,6);
        }
        a.Fill("351B17","M0 76L75 126H0Z");
        Lamp(a,21,94,1.05);Lamp(a,49,98,.58);
        a.Box("2A1411",374,0,16,126);
        for(int i=0;i<9;i++){
            int x=190+i*23;
            a.Push(x,0);
            string color=i%2==0?"55201A":"E7AD65";
            a.Fill(color,"M5 -1H29L23 9V13Q11 25 0 13V9Z");
            a.Fill("5148120E","M0 9H23V13Q11 25 0 13Z");
            a.Pop();
        }
        a.Fill(Blend(78,"#311910","#93582D","#421C11","#251411"),"M95 126L232 90H390V126Z");
        a.Stroke("AE7444",.8,"M135 126L247 90 M224 126L299 90 M325 126L369 90");
        a.Glow("88FF9128",293,71,87,67);
        Cup(a,290,67,1.08);
        Bean(a,204,113,1.4,23);Bean(a,217,119,1.13,-22);Bean(a,226,107,1,48);
        Bean(a,373,113,1.19,-32);Bean(a,357,119,.91,16);
        a.Star("FFFFDF",258,63,3.8);
    }
}
