using UnityEngine;
using Q=Sillyeok.ClauseTicket;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A quick double ring, not a character or a font glyph. The same
        // imprint appears on the contract, struck player and saved comic.
        void Seal(Board b,Vector2 p,float size,string mark,float turn,float opacity=1)
        {
            float x=p.x,y=p.y;
            b.Oval(x,y,size,size,SealingWax,size*.055f,opacity);
            b.Oval(x,y,size*.85f,size*.85f,SealingWax,size*.023f,opacity);
            for(int i=-1;i<=1;i++)
                for(int j=-1;j<=1;j+=2) {
                    float a=turn*Mathf.Deg2Rad;
                    float u=i*.115f,v=j*.29f;
                    b.Oval(x+size*(u*Mathf.Cos(a)+v*Mathf.Sin(a)),y+size*(v*Mathf.Cos(a)-u*Mathf.Sin(a)),
                        size*.054f,size*.054f,SealingWax,0,opacity);
                }
            b.Words(mark,x-size*.43f,y-size*.25f,size*.86f,size*.46f,
                (int)(size*.31f),0xcf163a,opacity:opacity,lettering:lettering,rotation:turn);
        }

        static void RubberStamp(Board b,Vector2 p,float size,int hue,float fade=1)
        {
            float x=p.x,y=p.y;
            b.Box(x-size*.14f,y-size*.37f,size*.28f,size*.51f,Ink,3,fade);
            b.Box(x-size*.07f,y-size*.31f,size*.14f,size*.45f,hue,2,fade);
            b.Oval(x,y-size*.31f,size*.52f,size*.45f,Ink,0,fade);
            b.Oval(x,y-size*.31f,size*.4f,size*.34f,hue,0,fade);
            b.Oval(x-size*.078f,y-size*.372f,size*.12f,size*.084f,White,0,fade*.9f);
            b.Box(x-size*.43f,y+size*.025f,size*.86f,size*.29f,Ink,size*.048f,fade);
            b.Box(x-size*.372f,y+size*.072f,size*.744f,size*.13f,hue,size*.018f,fade);
            b.Box(x-size*.366f,y+size*.26f,size*.732f,size*.086f,SealingWax,1,fade);
        }

        void ClauseScene(TurnState t,float age)
        {
            bool still=feedback==0;
            float tick=still?101:age;
            bool official=Trip.SignHere && t.Number==1;
            int i=t.Stub-Q.First,hero=game.Players[t.Star].Hero;
            float stamp=still?0:1-Smooth((tick-ProgrammeOpen)/7);
            float sign=still?0:Hop((tick-ProgrammeOpen)/10);
            float response=still?0:Hop((tick-67)/15);
            float sway=still?0:Mathf.Sin(tick*.23f);
            int hue=ClauseHues[i];
            // Dim the court, preserving team health and bottom turn order.
            ui.NextGroup();
            ui.Box(-12,79,1624,651,Ink,0,.8f);
            ui.Box(28,101,1544,600,Ink,18);
            ui.Box(34,107,1532,588,0x323060,16);
            ui.Box(40,113,1520,576,Ink,15);
            ui.Box(43,118,1514,65,Indigo,9);
            ui.Badge(62,122,212,57,Sun,7);
            ui.Words("제 197 조",65,121,207,56,27,Ink);
            ui.Words("파도랜드   /   깨알 약관",303,119,600,59,26,White,Left);
            int possible=official?Unread+1:0;
            string odds=official?"약관 체험   ·   보스 "+(Trip.Leg+1)+" / 6   ·   "+(possible==1?"마지막 한 장":"1 / "+possible):
                "정규 추첨   ·   10억 분의 1   /   "+Q.Rate;
            ui.Words(odds,794,119,732,60,26,Sun,Right);
            if(tick<ProgrammeOpen) {
                ui.Words("여기, 서명 한 번만 해 주세요.",129,192,1342,97,51,Milk,lettering:lettering);
                int tickNumber=(int)(tick/4);
                for(int j=0;j<6;j++) {
                    int k=5-j;
                    float hx=173+j*249;
                    bool used=official && ((Trip.Signed&~(1<<i))&(1<<j))!=0;
                    float off=used?16:-22*Hop((tick+5*k)%19/19);
                    float y=305+off;
                    Paper(hx-100,y,200,218,used?Indigo:Milk,8);
                    ui.Words(Q.Number(Q.First+j),hx-93,y+6,186,55,28,used?White:Ink);
                    Dashes(hx-77,y+63,154,Ink);
                    if(used) ui.Words("완료",hx-93,y+70,186,135,45,Aqua,lettering:lettering);
                    else ui.Prop(ClauseArt[j],new Vector2(hx,y+136),113,113,8*Mathf.Sin(tickNumber+j));
                }
                ui.Words("작은 글씨까지 다 읽으셨죠?",105,545,1390,107,40,Sun);
                return;
            }

            // The parties stand outside the invoice so their lines can be
            // read side by side. Both lines persist in reduced motion.
            ui.Oval(249,532,277,29,Indigo);
            ui.Oval(1340,530,322,34,Indigo);
            ui.Crew(hero,sign>.2f?5:1,250,525,225,false,sign*38+4*sway,-5*sign,White,1,2);
            ui.Rival(Trip.Enemy,1334,528-response*37-sway*3,335,219,true,1,6*response-3,White,2);
            Paper(444,202,714,340,Milk,12);
            ui.Box(469,217,199,47,Ink,7);
            ui.Words(Q.Number(t.Stub),474,217,189,44,25,Sun);
            ui.Words("폐장조 근로 계약서",694,216,427,46,24,Indigo,Right);
            Dashes(475,282,650,Ink);
            ui.Words(Q.Names[i],481,285,642,117,73+(int)(stamp*10),Ink,lettering:lettering);
            Dashes(476,403,650,Ink);
            ui.Prop(ClauseArt[i],new Vector2(525,467),90,90,-8+3*sway);
            string lead=t.Stub==Q.Captain?"반장":t.Stub==Q.Doctor?"환자":"직원";
            ui.Words(lead+"    "+Shorten(NameOf(t.Star),7),595,418,373,48,25,Ink,Left);
            ui.Words(Q.RivalLast(t.Stub)?"직원 먼저   ›   적이 마무리":"적 먼저   ›   직원 차례",596,466,380,48,23,Indigo,Left);
            ui.NextGroup();
            Seal(ui,new Vector2(1044,461),126+70*stamp,"승인",-13);
            if(stamp>.03f) RubberStamp(ui,new Vector2(1044,390-(1-stamp)*151),160,hue,stamp);
            ui.Balloon(62,200,365,117,227,344,true);
            ui.Words(Q.Employee[i],101,207,287,93,30,Ink,lettering:lettering,rotation:2);
            if(tick>=67) {
                ui.Balloon(1173,200,364,117,1361,346,true,hue);
                ui.Words(Q.Reply[i],1212,206,286,96,30,Ink,lettering:lettering,rotation:-2);
            } else ui.Words("…",1213,207,274,86,60,hue);
            ui.Box(53,555,1494,122,hue,10);
            ui.Words(Q.Rules[i],70,556,1458,66,32,Ink);
            string tail=t.Stub==Q.Refund?"회복 후 실제 증감 합계를 비교해. 동점은 반반.":
                t.Stub==Q.Report?"직원이 낸 카드로 팀 체력이 1이라도 줄면 증거 확보.":
                "장비와 구역 효과가 표적이나 위력을 바꿀 수 있어.";
            ui.Words(tail,95,620,1410,47,22,Indigo);
        }

        string ClauseLine(TurnState t)
        {
            bool rival=game.Actor<0;
            if(t.Step==TurnStep.Showing) return Q.RivalLast(t.Stub)?"직원 먼저":"적 먼저";
            switch(t.Stub) {
                case Q.ClockOut: return rival?"스스로 퇴근   −80":"도장 추가   −20";
                case Q.Captain: return "반장   "+Shorten(NameOf(t.Star),6)+"   −20";
                case Q.Refund: return "실제 증감    팀 "+Plus(Q.Gain(t,true))+"   적 "+Plus(Q.Gain(t,false));
                case Q.Doctor: return rival?"적이 치료   +80":"팀 체력만큼   −"+game.Team;
                case Q.Copy: return t.Proof==0?"첫 표적은 반반":"복사   ›   "+(t.Proof==1?"적":Shorten(NameOf(t.Proof-2),6))+"   −40";
                default: return t.Proof!=0?"증거 확보   ›   적에 −80":"증거 없음   ›   팀에 −80";
            }
        }
    }
}
