using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void TurnNotice(float y)
        {
            if(game.Turn==null) return;
            if(Area("turnGuide",42,y,1516,38)) ui.Box(37,y-3,1526,44,Sun,6);
            ui.Box(40,y,1520,37,Ink,9,.97f);
            ui.Box(47,y+2,216,33,Sun,8);
            ui.Words("F2   턴 추첨표",57,y,196,36,19,Ink);
            ui.Words("대박 2%     쪽박 2%     기묘 2%      /      "+TurnTable.RideName(game)+" 20%      /      보통 74%",
                272,y,864,36,20,Milk);
            ui.Words("한 턴에 한 번   ·   전원 같은 결과",1131,y,399,36,19,Aqua,Right);
        }

        // Keep the actual stub hidden while spinning. Only the room ever picks it.
        void RevealStub(TurnState t)
        {
            bool rolling=t.Step==TurnStep.Spinning;
            float age=Mathf.Max(0,Present-t.At);
            bool ride=t.Kind==Surprise.Ride;
            if(rolling || t.Kind==Surprise.Normal) {
                float y=92+(feedback>0 && rolling?Mathf.Pow(1-Smooth(age/5),2)*9:0);
                ui.Badge(637,y,326,58,rolling?Milk:Sun,14);
                int blanks=feedback>0?(int)(age*2)%3:0;
                string label=rolling?"추첨 중"+(blanks==0?"  ·":blanks==1?"  · ·":"  · · ·"):
                    t.Stub.ToString("000")+"   /   보통";
                ui.Words(label,660,y+1,280,52,28,Ink);
                return;
            }
            if(ride) {
                bool good=TurnTable.GoodRide(t.Stub);
                int hue=good?Mint:Coral;
                float y=(Street?132:87)+(feedback==0?0:11*(1-Smooth(age/5f)));
                ui.Badge(395,y,810,98,Ink,20);
                ui.Box(406,y+4,224,86,hue,17);
                ui.Words(TurnTable.RideName(game),418,y+6,194,43,25,Ink);
                ui.Words(t.Stub.ToString("000")+"   ·   10%",420,y+47,193,36,21,Ink);
                ui.Words(TurnTable.Rule(game,t.Stub),638,y+6,522,48,25,White);
                ui.Words(TurnChanges(t,good?"우리 쪽으로!":"상대 쪽으로!"),638,y+50,522,35,20,hue);
                return;
            }
            float close=feedback==0?0:Smooth((age-37)/8f);
            float pop=feedback==0?0:Mathf.Exp(-age*.37f)*Mathf.Cos(age*.82f);
            float top=106+29*pop-14*close;
            int color=DrawColors[(int)t.Kind];
            float alpha=(1-close)*.32f;
            ui.Box(0,0,1600,731,Ink,0,alpha);
            if(feedback==2 && age<10) ui.Rays(new Vector2(800,top+79),age/10,.64f*(1-age/10));
            if(feedback>0) {
                for(int i=0;i<16;i++) {
                    float side=i%2==0?1:-1;
                    float travel=age*(5+i%3);
                    var point=new Vector2(800+side*(410+21*(i%7)+travel),
                        top+12+19*(i%8)-travel*.7f+age*age*.12f);
                    if(point.y>685) continue;
                    if(i%3==0) ui.Star(point,43+18*Mathf.Sin(age*.42f+i),i*17+age*4,.92f);
                    else ui.Box(point.x,point.y,13,27,i%3==1?color:Milk,0,.85f,i*37+age*11);
                }
            }
            bool health=t.FoeChange!=0 || t.TeamChange!=0;
            bool both=t.TeamChange!=0 && t.FoeChange!=0;
            float x=health?166:356, width=health?1334:934;
            ui.Box(x+12,top+9,width,207,Ink,31);
            ui.Box(x,top,width,207,color,31);
            ui.Box(x+9,top+7,width-18,193,Ink,29);
            ui.Box(x+25,top+14,216,179,color,26);
            ui.Foil(t.Stub,x-33,top+104,1.08f+.21f*pop,feedback>0?age:0);
            ui.Words(TurnTable.Categories[(int)t.Kind],x+76,top+22,145,69,42,Ink);
            ui.Words(t.Stub.ToString("000")+" / 200",x+76,top+86,142,44,23,Ink);
            ui.Words("0.5%",x+71,top+121,139,62,35,Ink);
            for(int j=0;j<10;j++) ui.Box(x+253-j*2.6f,top+16+j*17,4,9,Milk,0,.75f);
            float body=health?573:630;
            ui.Words(TurnTable.Name(game,t.Stub),x+261,top+8,body,81,51,color);
            string rule=t.Stub==12?"우리 카드가 모두 "+NameOf(t.Star)+"에게 몰린다":TurnTable.Rule(game,t.Stub);
            ui.Words(rule,x+253,top+85,body,57,29,Milk);
            string hint=t.PowerChange!=0?"합동기   "+(game.Charge-t.PowerChange)+"   ›   "+game.Charge:
                t.Stub==11?"위력 1과 8이 나올 확률은 각각 50%":
                t.Stub==1 && Street?"다음 무리에는 적용되지 않아":
                t.Stub==6?"회복 카드의 대상이 적으로 바뀜":
                t.Stub==9?"현재 전투 중인 적만 교환":
                t.Stub==1 || t.Stub==2 || t.Stub==5?"추첨 즉시 적용":"이번 턴에만 적용";
            ui.Words(hint,x+246,top+143,body,42,23,Aqua);
            if(!health) return;
            float right=x+856+(feedback==0?0:24*(1-Smooth((age-2)/7)));
            if(t.TeamChange!=0) ChangeTicket(true,right,top+(both?16:61),game.Team,t.TeamChange,age);
            if(t.FoeChange!=0) ChangeTicket(false,right,top+(both?108:61),game.Enemy,t.FoeChange,age);
        }

        void ChangeTicket(bool team,float x,float y,int current,int delta,float age)
        {
            int color=(delta>0)==team?Mint:Coral;
            ui.Badge(x,y,429,82,Milk,14);
            ui.Box(x+10,y+6,119,66,Ink,12);
            ui.Words(team?"팀 체력":"적 체력",x+16,y+6,105,65,23,Milk);
            ui.Words((current-delta).ToString(),x+134,y+3,88,67,31,Indigo);
            ui.Words("›",x+211,y-2,35,73,45,Ink);
            ui.Box(x+252,y+6,166,66,color,10);
            ui.Words(current.ToString(),x+251,y+4,91,65,39,Ink);
            ui.Words(Plus(delta),x+331,y+6,76,65,23,Ink);
            if(feedback>0) ui.Box(x+15,y+71,396*Smooth((age-3)/13),5,Ink,2);
        }

        string TurnChanges(TurnState t,string fallback)
        {
            string text="";
            if(t.FoeChange!=0) text+="적 체력 "+Plus(t.FoeChange)+"   ";
            if(t.TeamChange!=0) text+="팀 체력 "+Plus(t.TeamChange)+"   ";
            if(t.PowerChange!=0) text+="합동기 "+Plus(t.PowerChange);
            return text==""?fallback:text.TrimEnd();
        }

        // This describes an independent, fixed number of draws. A real
        // game's length depends on its events; never call it a win forecast.
        static string RareChance(int draws)
        {
            double per=TurnTable.Rare/(double)TurnTable.Tickets;
            double percent=100*(1-System.Math.Pow(1-per,draws));
            return percent>99.9?">99.9%":percent.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
        }

        void TurnGuide()
        {
            var t=game.Turn;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.88f);
            ui.Box(41,29,1516,840,Ink,16);
            ui.Box(45,28,1510,7,Sun);
            ui.Words("턴 추첨표",79,43,311,85,47,Sun,Left);
            string clock=game.Phase==Phase.Result?"결산":network?game.Picking?"선택 "+t.Seconds+"초 남음":"온라인 진행 중":"잠시 멈춤";
            bool ended=game.Phase==Phase.Result;
            string hint=ended?t.Draws+"장 뽑을 때 희귀 사건이 한 번 이상 나올 확률  "+RareChance(t.Draws):
                "매 턴 200장 중 한 장    ·    같은 번호도 또 나와";
            ui.Words(hint,367,56,659,58,ended?23:26,White,Left);
            ui.Words(clock,1030,60,241,49,21,Aqua,Right);
            Button("turnGuide","F2   닫기",1299,52,211,61,Milk,24);
            for(int i=0;i<3;i++) {
                float x=74+488*i;
                int color=DrawColors[i+1];
                ui.Box(x,141,470,62,color,10);
                ui.Words(TurnTable.Categories[i+1]+"   2%",x+20,140,229,61,29,Ink,Left);
                ui.Words("한 장당 0.5%",x+242,144,207,56,22,Ink,Right);
                for(int j=0;j<4;j++) {
                    int k=4*i+j+1;
                    float y=208+92*j;
                    ui.Box(x,y,470,88,Indigo,6);
                    int copies=0;
                    foreach(int card in t.Rare) if(card==k) copies++;
                    if(copies!=0) {
                        ui.Box(x+2,y+6,6,75,color,3);
                        ui.Box(x+364,y+8,91,31,color,5);
                        ui.Words(copies>1?copies+"장":"뽑음",x+364,y+7,91,31,17,Ink);
                    }
                    ui.Words(k.ToString("000"),x+14,y+4,64,42,20,color);
                    ui.Words(TurnTable.Names[k],x+84,y+2,364,42,24,White,Left);
                    ui.Words(TurnTable.Rules[k],x+18,y+43,430,39,19,Milk,Left);
                }
            }
            ui.Box(74,588,1447,99,Milk,10);
            ui.Box(79,593,366,89,Aqua,9);
            ui.Words(TurnTable.RideName(game)+"   20%",95,595,333,47,25,Ink);
            ui.Words("구역 장치   ·   각 10%",95,637,333,38,19,Ink);
            ui.Words("013~032    "+TurnTable.RideRule(game,true),469,595,607,41,21,Ink,Left);
            ui.Words("033~052    "+TurnTable.RideRule(game,false),469,637,607,41,21,Ink,Left);
            ui.Box(1084,598,4,75,Indigo,0,.3f);
            ui.Words("053~200    보통 74%",1103,595,393,47,24,Ink);
            ui.Words("추가 사건 없이 행동",1103,637,393,37,19,Indigo);
            ui.Words("이번 판   "+t.Draws+"턴     /     대박 "+t.Totals[1]+"   쪽박 "+t.Totals[2]+"   기묘 "+t.Totals[3]+"   장치 "+t.Totals[4],
                79,697,1080,53,24,Sun,Left);
            ui.Words(t.SpecialCount>4?"뽑음 표시와 아래 기록은 최근 네 장":"기본 행동과 합동기에 카드 효과 적용",1040,699,476,49,19,Slate,Right);
            if(t.SpecialCount==0) {
                ui.Words("희귀 사건이 나오면 여기에 최근 네 장이 남아.   장비와 특성은 카드 효과 다음에 발동해.",80,752,1430,77,23,Milk,Left);
            } else for(int i=0;i<4 && t.Rare[i]!=0;i++) {
                float x=76+i*365;
                int card=t.Rare[i];
                ui.Box(x,752,350,83,Indigo,7);
                int where=t.Where[i];
                string label=OnNight?NightCatalog.Zone[Trip.Zones[where/4]]+"  "+(where%4==3?"보스":(where%4+1)+"길"):
                    Roster.Rounds[where];
                ui.Words(label+"  ·  "+t.When[i]+"턴",x+19,752,308,34,18,Slate,Left);
                ui.Words(card.ToString("000")+"   "+TurnTable.Names[card],x+19,782,308,47,24,DrawColors[(int)TurnTable.Kind(card)],Left);
            }
        }
    }
}
