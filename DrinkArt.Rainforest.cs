using static MapleBar.Paint;

namespace MapleBar;

internal sealed partial class DrinkArt
{
    static void FrogMark(Scene a){
        a.Oval("0C92FF",12,13,11.2,7.9);
        a.Oval("001C32",12,15,9.5,4.4);
        a.Fill("00F0FF","M2 14Q12 22 22 14Q19 22 12 22Q4 22 2 14Z");
        foreach(int x in new[]{6,18}){
            a.Dot("00F0FF",x,7.8,5.2);a.Dot("07131D",x,7.8,4.25);
            a.Dot("C3FF12",x,7.8,3.25);a.Dot("02060A",x,8,2.25);
            a.Dot("FFFFFF",x-.8,6.9,.9);
        }
        a.Dot("010915",10.5,13,1);a.Dot("010915",13.5,13,1);
        a.Stroke("39FF14",1.1,"M6 15Q12 19 18 15");
    }

    static void Dew(Scene a,double x,double y,double r){
        a.Push(x,y,r);
        a.Oval("90001E29",.1,.26,1.09,.94);
        a.Oval(Blend(68,"#A4C1FFFF","#9E006472","#D942E8CD"),0,0,1,.87);
        a.Stroke("BFBBFFF4",.1,"M-.95 -.2Q-.4 -1.35 .71 -.59 M.3 .75Q.73 .65 .81 .4");
        a.Oval("F3FFFFFF",-.32,-.45,.26,.14);
        a.Pop();
    }
    static void Firefly(Scene a,double x,double y,double radius){
        a.Glow("9839FF14",x,y,6*radius,6*radius);
        a.Dot("AFFF16",x,y,radius);a.Dot("FCFFB4",x,y,.57*radius);
    }
    // One tapered blade with a lit edge. Overlapping fans frame the moon and water.
    static void JungleLeaf(Scene a,double x,double y,double scale,double angle,bool lit=false){
        a.Push(x,y,scale,angle);
        a.Fill(lit?Blend(70,"#D6FC24","#34BE57","#006A56","#003939"):
            Blend(70,"#087C66","#034D49","#021F28","#021019"),
            "M0 0Q-3 -16 11 -28L5 -18Q11 -27 17 -31Q27 -39 31 -56Q38 -31 32 -22L28 -29L30 -19Q28 -11 24 -9L24 -16Q21 -4 0 0Z");
        a.Stroke(lit?"A9B4FF6E":"843FEBCA",.95,"M0 0Q26 -22 31 -54 M13 -13L13 -20 M20 -22L28 -22 M8 -7L17 -8");
        a.Pop();
    }
    static void Liana(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        a.Stroke("041821",1.8,"M0 -5C-6 14 6 12 1 32Q-1 39 3 44");
        a.Fill("075144","M-1 8Q-14 10 -10 24Q-2 20 -1 8 M2 16Q11 10 13 19Q6 21 2 16 M2 26Q-5 25 -6 34Q1 34 2 26 M1 34Q11 32 9 43Q2 41 1 34");
        a.Pop();
    }

    static void DartFrog(Scene a,double x,double y,double scale){
        a.Push(x,y,scale);
        const string spots="010910";
        var blue=Blend(72,"#73FFF6","#02BFFF","#165BDF","#071E64");
        var leg=Blend(80,"#44F8FF","#0092FA","#0A3FD3","#061D52");

        // Rearward eye, far wrist and toes, seen beyond the chin.
        a.Fill("0A4A98","M10 23Q9 5 21 6Q31 7 32 18Z");
        a.Fill(Blend(100,"#008DD5","#052E75","#047ABD"),"M39 39Q28 50 23 61L11 72Q7 76 14 78Q29 75 39 59L51 46Z");
        a.Stroke("041733",3.7,"M25 60L31 62 M18 68L22 70 M30 53L37 56");
        a.Stroke("007ECB",2.8,"M15 74L2 76 M16 75L6 81 M15 76L16 82");
        a.Dot("21BFDA",2,76,2);a.Dot("037ECF",6,81,2.2);a.Dot("1AB4E6",16,82,2);

        // Dorsal arch and throat. The belly recedes behind the near legs.
        const string body="M1 33Q1 28 14 20C20 14 21 3 34 3Q42 2 49 8C77 3 108 11 123 37Q139 54 115 64Q90 73 55 58Q47 57 32 55Q13 50 3 40Q0 38 1 33Z";
        a.Fill(Blend(80,"#6DFFFF","#00CFFF","#0782FB","#073CC4","#041641"),body);
        a.Clip(body);
        a.Fill(Blend(90,"#0B5283","#17D8F2","#038EB8","#023654"),
            "M-2 35C16 44 36 31 56 38Q79 47 97 43L126 71L65 70L9 55Z");
        a.Fill(spots,"M0 32Q14 22 25 17L43 14Q53 27 71 23C82 22 85 31 96 31Q113 34 114 51Q87 51 77 41C57 28 55 40 37 33Q26 31 16 35Q4 38 0 32Z");
        a.Fill(spots,"M45 4Q42 12 49 16Q57 18 62 13T73 12Q81 19 88 11L77 -1Z M85 19Q91 13 100 18T109 27Q99 31 96 26T85 19");
        a.Fill("00DAF5","M51 32Q54 27 61 30L69 31Q65 37 59 34Z M73 27Q76 25 80 29L77 31Z");
        a.Oval(spots,68,19,3.9,2.3);a.Dot(spots,80,17,2.2);a.Dot(spots,43,32,1.45);
        a.Oval("014380",23,43,2.8,1.8);a.Oval("013467",37,46,3.8,2.2);
        a.Stroke("BC86FFFF",1.8,"M1 31Q20 25 22 15 M43 25Q55 22 70 23 M6 39Q16 42 35 37");
        a.Stroke("001722",1.35,"M1 36Q7 40 18 38Q29 35 38 36");
        a.Oval("000814",9.3,29.7,1.8,1.15);
        for(int i=0;i<55;i++)a.Dot("64B7FFFF",40+i*11%58,9+i*13%19+Math.Sin(i)*2,.23+i%4*.14);
        a.Pop();
        a.Stroke("86FEFF",1.7,"M2 31Q4 27 14 20C20 14 21 3 34 3Q42 2 49 8C74 4 101 10 116 28");
        a.Stroke("8C69FEFC",1.35,"M4 41Q12 50 32 54");
        // Raised black eye with a fine yellow-green iris and a reflected canopy.
        a.Dot("00ABF5",33,17,13);a.Dot("01101A",33,18,11.3);
        a.Oval(Blend(65,"#73E72A","#F3FC45","#78BF14","#417C1F"),32.4,17.9,9.2,9);
        a.Oval("01070B",32,18,7.45,7.2);
        a.Oval(Blend(85,"#6383A4","#021121"),31.3,15.4,5.9,3.5);
        a.Oval("F2FFFF",29,14.4,2.9,1.85);a.Dot("F0FFFF",34.6,16.7,1);
        a.Stroke("99FDF8",1.4,"M22 14Q27 2 39 7");

        // Folded hind limb: the calf points back from the tucked knee.
        a.Fill(leg,"M84 61Q112 43 133 49C151 52 147 61 140 67Q130 75 122 78L110 77L129 60L92 73Z");
        a.Fill(spots,"M117 64L122 71L127 68L124 62Z M135 50Q146 51 143 59L137 61L130 57Z");
        a.Stroke("047FDF",3.4,"M123 74L112 79L99 79 M119 77L108 85 M115 78L108 80L93 85");
        a.Dot("02CEFF",99,79,2.3);a.Dot("06AFFD",108,85,2.15);a.Dot("03C5FB",93,85,2.3);
        a.Fill(blue,"M82 57C85 41 103 22 119 30C129 34 137 45 137 51Q137 58 115 63Q101 65 91 73Q75 78 82 57Z");
        a.Stroke("68F9FF",1.6,"M82 58C85 41 103 22 119 30Q130 35 135 45");
        a.Fill(spots,"M88 48Q91 39 98 37Q103 35 106 40Q106 45 99 46Q96 51 88 48 M109 31Q116 29 122 36L123 41Q113 46 110 39Z M113 56Q118 44 129 48Q139 51 126 55L120 58Z M84 64Q86 53 93 56L94 63Q88 69 84 64Z");
        a.Oval(spots,104,53,4,3);a.Oval(spots,106,45,1.9,1.35);
        a.Stroke("009DDC",1.3,"M92 73Q105 65 116 63L130 58");
        // Weight-bearing foreleg and separate rounded toe pads.
        a.Fill(leg,"M49 33Q56 26 66 35L79 53Q84 62 74 68L53 81L42 78Q56 63 61 58Q48 55 46 44Q44 37 49 33Z");
        a.Fill(spots,"M48 38Q51 32 58 33Q62 37 58 42L51 44Z M61 47Q66 43 71 45L76 53Q74 59 66 55Z M63 60Q67 58 70 63Q73 67 62 70L57 67Z");
        a.Stroke("6EF6FF",1.4,"M49 33Q56 26 66 35L76 48 M60 59Q49 69 44 76");
        a.Stroke("15AEEB",3.3,"M51 77L42 79L29 77 M49 78L40 83L34 85 M50 78L48 86L43 89 M51 78L58 84L63 85");
        foreach(var toe in new[]{(29,77),(34,85),(43,89),(63,85)}){
            a.Oval("009CE1",toe.Item1,toe.Item2,3,2.2);a.Oval("94FFF5",toe.Item1-.6,toe.Item2-.6,1.7,.85);
        }
        a.Pop();
    }

    static void Rainforest(Scene a){
        a.Box(Blend(90,"#020815","#06324A","#078488","#041925"),0,0,390,126);
        a.Glow("9E00EBF5",131,35,89,81);
        a.Glow("8FC7FFF5",131,28,48,48);a.Dot("E1FFE6",131,28,19);
        a.Fill("2C80FFF6","M40 31Q126 29 153 32H191L159 34H62Z");
        a.Fill("166175","M0 15L80 28L97 21L124 53L166 29L190 39L238 7L307 53L390 14V99H0Z");
        a.Fill("054253","M0 2Q53 12 95 51L113 58Q141 65 152 49L179 36L208 48L236 36L331 44L390 11V100H0Z");
        a.Glow("9DE0FFCD",130,52,51,12);
        a.Fill("022631","M0 32Q78 44 98 54L117 54L122 67L153 71L164 55L176 58L197 48Q223 54 253 24L395 34V100H0Z");
        a.Box(Blend(90,"#048585","#026D76","#031C36"),0,89,390,38);
        // Two cascades break over a ledge with luminous spray.
        foreach(var f in new[]{(x:111,y:54,w:18),(x:133,y:57,w:4),(x:142,y:57,w:12)}){
            a.Push(f.x,f.y,f.w/18d);
            double h=(91-f.y)*18d/f.w;
            a.Box(Blend(90,"#C9FFF4","#2EEED7","#149BD4","#98FFF7"),0,0,18,h,2);
            for(int i=0;i<9;i++)a.Line("AECEFFFA",.9,i*2+1,0,i*2+1,h*(.2+(.62*i%1)*.76));
            a.Pop();
        }
        a.Glow("DD95FFF1",131,89,47,12);
        for(int i=0;i<37;i++){
            double x=104+i*17%54;
            a.Oval("A4AEFFF5",x,89-i%4,1+i%5,1+i%3);
            a.Box("984AFFCA",x-30+i%7*8,92+i*7%24,3+i%16,.75);
        }
        a.Fill("03232D","M0 40Q47 58 85 51L102 61V70L94 76L98 84L112 91H0Z M155 78L156 59L180 43L203 52L237 30L386 26V89H161Z");
        a.Fill("011D28","M85 92L99 83L108 84L113 89L122 90L124 94H85Z M144 90L151 87L157 81L175 78L182 92H145Z");
        a.Stroke("24C3BB",.9,"M99 83L108 84L113 89L121 90 M145 90L151 87L157 81");
        a.Stroke("B959F3D6",.8,"M92 94H126 M140 92H177 M148 94H161");
        a.Fill("03181E","M0 0H71Q55 17 38 22Q26 39 17 80L0 112Z M391 -1V119L343 53L356 20Q328 8 293 -1Z");
        foreach(int x in new[]{24,44,67,81,179,196,306,351})Liana(a,x,-2,.55+(x%8)*.08);
        for(int i=0;i<9;i++){
            JungleLeaf(a,4+i*5,107-i%3*19,1.18-i*.035,-63+i*16,i==5);
            JungleLeaf(a,388,87,.83+i*.065,-120+i*10,i==3);
        }
        for(int i=0;i<24;i++){
            int x=31+i*89%330;
            if(x<105||x>157)Firefly(a,x,8+i*31%79,i%5==0?1.35:.53);
        }
        a.Glow("3C39FF14",276,68,130,89);
        a.Fill(Blend(90,"#6EE02E","#08885C","#004B40","#011822"),
            "M98 128C153 90 243 84 324 89L312 95L335 89Q375 90 409 104V132Z");
        a.Stroke("A3FF4A",1.8,"M103 126Q176 80 321 89 M338 90Q375 90 400 101");
        a.Stroke("9A17B549",1,"M123 125Q220 104 394 107 M166 116L196 97 M207 112L238 94 M262 109L297 95 M304 108L341 97 M224 111L252 126 M319 108L351 126");
        a.Oval("AA001E26",263,100,96,6.5);
        DartFrog(a,180,12,1.06);
        Dew(a,170,111,4);Dew(a,180,108,1.8);Dew(a,316,111,3);Dew(a,290,119,1.6);
        for(int i=0;i<5;i++){
            JungleLeaf(a,57+i*9,138,.65+i*.08,-80+i*32,i==1);
            JungleLeaf(a,347+i*10,143,.72+i*.1,-85+i*17,i==2);
        }
        // Heliconia bracts at the water's edge.
        a.Stroke("72CD22",1.7,"M54 118Q63 77 51 49");
        a.Fill(Blend(65,"#FFE600","#FF993C","#FF245C"),"M57 80Q38 76 31 58Q47 60 57 80 M56 68Q58 51 71 45Q72 58 56 68 M54 60Q41 54 41 38Q53 45 54 60 M58 94Q61 78 79 71Q72 91 58 94");
        Dew(a,38,99,2.9);Firefly(a,82,81,1.6);Firefly(a,342,33,1.1);
    }

    static void JungleSide(Scene a){
        Firefly(a,16,7,1);Firefly(a,6,26,.7);Firefly(a,18,43,1.2);
        JungleLeaf(a,2,100,.75,2,true);JungleLeaf(a,25,102,.68,-67);
        a.Push(1,70,.9);FrogMark(a);a.Pop();
        for(int i=0;i<5;i++)JungleLeaf(a,14,132,.5+i*.056,-89+i*25,i==3);
        Dew(a,11,106,2);
    }
    static void JungleStrip(Scene a,double width,bool right){
        a.Box(Blend(90,"#020815","#004D58","#018386","#012A33"),0,0,width,24);
        double x=width*(right?.64:.32);
        a.Glow("BC13FFF7",x,10,25,23);a.Dot("DEFFCA",x,10,6);
        for(int i=0;i<width+30;i+=16){
            a.Oval("04505A",i,20+6*Math.Sin(i*.04),14,6);
            a.Oval("022230",i,23+5*Math.Sin((i+71)*.04),13,7.5);
        }
        a.Box("13B6AF",x-6,14,11,7);a.Box("96FFF4",x-4,14,2,7);a.Box("9BFFF3",x+1,14,1,7);
        a.Oval("7FF8D6",x,21,10,1);
        for(int i=0;i<width;i+=22){
            a.Box("A600F4E7",i,21+i%3,11,.55);
            if(Math.Abs(i-x)>21){
                JungleLeaf(a,i,25,.16+.09*Math.Sin(i),i%120-85,i%7==0);
                if(i%3==0)Liana(a,i,0,.13+i%6*.04);
                Firefly(a,i+6,4+i%13,.5+i%4*.13);
            }
        }
        if(width>=88){
            double frog=width*(right?.26:.71)-13;
            a.Oval("42934C",frog+12,21,26,2);
            DartFrog(a,frog,3,.202);
        }
    }
}
