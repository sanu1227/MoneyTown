using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int Honey=0xffcb49,Caramel=0x963702;

        // Four prints of the same carnival ticket. All four are playable in
        // the cinema even if the owner of this PC has never seen one in a run.
        void GoldGallery(bool cinema,bool book=false)
        {
            for(int i=0;i<GoldTicket.Count;i++) {
                int code=GoldTicket.First+i;
                float x=(cinema || book?53:74)+(cinema || book?751:728)*(i%2);
                float y=(book?286:cinema?165:138)+(book?246:cinema?283:195)*(i/2);
                float w=cinema || book?739:715,h=book?232:cinema?269:184;
                bool hot=book?Area("nightSealGold"+i,x,y,w,h):cinema && Area("turnFilmPick"+(TurnSample.GoldStart+i),x,y,w,h);
                if(hot) {
                    y-=5;
                    ui.Box(x-5,y-5,w+10,h+13,Aqua,13);
                }
                Paper(x,y,w,h,hot?White:Milk,11);
                float side=h-32;
                ui.Box(x+16,y+11,side+6,h-22,Ink,7);
                ui.Box(x+22,y+18,side-7,h-36,Honey,6);
                ui.Portrait(i==0 || i==2,i,x+18,y+14,side,false);
                ui.Badge(x+18,y+h-59,side,46,Ink,5);
                ui.Words(GoldTicket.Number(code),x+22,y+h-60,side-8,45,22,Honey);
                float left=x+side+45,body=w-side-75;
                ui.Words(GoldTicket.Names[i],left,y+17,body*.64f,55,cinema?34:31,Ink,Left);
                ui.Words(GoldTicket.Rate,left+body*.59f,y+17,body*.42f,55,24,Caramel,Right);
                ui.Words(GoldTicket.Rules[i],left,y+71,body,54,22,Indigo,Left);
                if(book) {
                    bool seen=(Stamps.Gold&(1<<i))!=0;
                    ui.Badge(left,y+145,body,59,hot?Aqua:seen?Caramel:Ink,5);
                    ui.Words((seen?"목격 완료":"미발견")+"    /    한 턴 시연   ›",left+8,y+147,body-16,50,22,hot?Ink:Milk);
                } else if(cinema) {
                    ui.Words("“"+GoldTicket.Quips[i]+"”",left,y+126,body,55,21,Berry,Left);
                    ui.Badge(left,y+191,body,54,hot?Aqua:Ink,5);
                    ui.Words("이 표로 한 턴 보기    ›",left+9,y+191,body-18,50,22,hot?Ink:Sun);
                } else {
                    bool drawn=(game.Turn.GoldMask&(1<<i))!=0 && !(WaitingForFace && game.Turn.Kind==Surprise.Gold);
                    ui.Words(drawn?"이번 판에 뽑음":"이 경기의 보통 표에도 효과 유지",left,y+124,body,43,19,
                        drawn?Berry:DeepSea,Left);
                }
            }
            if(book) {
                ui.Words("원정에서 뽑은 표만 남아.   /   네 가지 모두 칭호나 성장에 필요하지 않아.",84,784,1431,62,23,Milk);
            } else if(cinema) {
                ui.Badge(55,735,1489,70,Ink);
                ui.Words("매 턴 0.00004%    /    다른 사건이 뜨면 한 턴 쉬고, 다음 경기에서 사라져.",84,739,1431,58,25,Honey);
            } else {
                ui.Words("199번 중 4 / 50,000    ·    턴당 합계 0.00004%    ·    다른 사건이 뜨는 턴은 쉬고 다음 경기에서 사라져.",
                    78,524,1441,55,21,Honey);
            }
        }

        void GoldScene(TurnState t,float age)
        {
            int card=t.Stub-GoldTicket.First;
            int seat=t.Order[0]<0?t.Order[1]:t.Order[0];
            if(t.StandIn>0) seat=t.StandIn-1;
            int hero=game.Players[seat].Hero,other=game.Players[(seat+1)%game.Count].Hero;
            bool still=feedback==0;
            float time=still?100:age;
            float fly=1-Smooth(time/10);
            float entry=Smooth((time-GoldOpen)/6);
            float bang=still?0:Mathf.Exp(-Mathf.Abs(time-33)*.27f);
            int hue=time<GoldOpen?Honey:card==1?0xff9399:card==2?Aqua:Honey;
            if(time>131) {
                ui.Badge(255,94,1090,78,Ink);
                ui.Words(TurnTable.Name(game,t.Stub)+"    /    "+GoldTicket.Repeat[card],278,95,1045,71,26,Honey);
                return;
            }
            ui.Box(0,0,1600,731,Ink,0,.82f);
            if(feedback==2 && age>30 && age<45) ui.Rays(new Vector2(1068,368),Smooth((age-30)/15),.45f);
            float x=89-350*fly;
            ui.Box(x+12,80,558,589,Ink,25);
            ui.Box(x,62,558,589,Milk,25);
            ui.Box(x+9,71,540,571,Honey,22);
            ui.Box(x+34,95,499,82,Ink,9);
            ui.Words("폐장조    /    특별 발행",x+46,96,475,78,32,Honey);
            ui.Words("금박 표",x+27,186,505,95,72,Ink,lettering:lettering);
            ui.Words(time<GoldOpen?"199-?":GoldTicket.Number(t.Stub),x+28,262,499,128,92,Ink);
            ui.Words("1,000만 분의 1",x+37,390,480,65,41,Caramel);
            for(int j=0;j<21;j++) ui.Box(x+25+j*24,474,15,4,Ink);
            ui.Oval(x+7,476,42,42,Ink);
            ui.Oval(x+550,476,42,42,Ink);
            ui.Words(GoldTicket.Rate,x+18,488,507,82,58,Ink);
            ui.Words("이 경기의 남은 보통 턴에도 적용",x+18,566,495,54,23,Ink);
            float bx=671+440*fly;
            ui.Box(bx,78,856,576,Ink,19);
            ui.Box(bx+5,83,846,566,hue,18);
            ui.Box(bx+14,91,828,552,Indigo,16);
            if(!still) for(int j=0;j<(feedback==2?19:7);j++) {
                float px=bx+39+(j*279f+time*1.5f)%758;
                float py=126+(j*107f+time*(2+j%4))%421;
                if(j%4==1) ui.Star(new Vector2(px,py),31+Mathf.Sin(time*.29f+j)*10,time*3+j*37,.82f);
                else ui.Box(px,py,10,18,j%2==0?Milk:hue,0,.88f,j*49+time*4);
            }
            if(time<GoldOpen) {
                ui.Words("금박 당첨",bx+81,143,684,151,81,Honey);
                for(int i=0;i<4;i++) {
                    int frame=(i+(int)(time/3))%4;
                    ui.Portrait(true,frame,bx+47+i*194,306,178,false);
                }
                ui.Words("지금 이게 진짜 떴어?",bx+77,497,696,86,37,Milk);
                return;
            }
            float spring=still?0:Mathf.Sin(time*.3f)*3;
            float lead=325+28*bang;
            ui.Portrait(card==0 || card==1,hero,bx+45-49*(1-entry),463-lead+spring,lead,false);
            ui.Portrait(card!=1 && card!=2,other,bx+601+45*(1-entry),175-spring,202,true);
            ui.Balloon(bx+275,126,381,104,bx+625,268,true);
            ui.Words(card==3?"쟤 우리 편인데?":card==2?"그거 누르지 마!":card==1?"왜 내 월급을?!":"내일부터 출근해!",
                bx+282,128,364,95,36,Ink,lettering:lettering);
            ui.Badge(bx+114,361,626,109,Ink);
            ui.Words(TurnTable.Name(game,t.Stub),bx+120,361,612,99,60,hue);
            ui.Badge(bx+42,485,767,126,Milk,8);
            string lines=card==3?"대역 당첨   ·   "+NameOf(seat):GoldTicket.Quips[card];
            ui.Words(lines,bx+64,484,720,59,25,Berry);
            ui.Words(GoldTicket.Rules[card],bx+63,540,723,63,27,Ink);
        }
    }
}
