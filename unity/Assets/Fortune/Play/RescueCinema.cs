using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRescue;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Keep the small cards readable at 800x450. F8 shows the exact
        // recipient and the complete formula beside the outfit.
        static readonly string[] RescueShort={
            "적 피해 4","맞은 아군 또는 본인 회복 4","적 피해 3 · 팀 피격 시 6","맞은 아군 또는 나 회복 X+2",
            "적 피해 X×2","같은 쪽에 반대로 X","적 피해 2 · 적 회복 시 7","사고 친 직원 회복 3 · 자폭 시 7",
            "같은 쪽에 반대로 X×2","적 피해 인원수×2","홀수면 적 −7 · 짝수면 팀 +7","본인 회복 인원수×2",
            "팀 피격 시 +5 · 적 회복 시 −3","반대편으로 위력 2 추가","동료 피격 시 +6 · 그 외 적 −3","3 이하 적 −6 · 4 이상 팀 +6"
        };
        void CinemaRescues()
        {
            for(int i=0;i<3;i++) {
                string name=i==0?"근무복  1~8":i==1?"근무복  9~16":"무기 난입과 대형 사고";
                Button("turnFilmArea"+i,name,55+388*i,151,373,62,i==district?Sun:Milk,24);
            }
            ui.Words("5구역 첫길    /    3세트 출동",1215,152,325,60,22,Aqua,Right);
            for(int i=0;i<8;i++) {
                int item=district*8+i,index=TurnSample.RescueStart+item;
                int id=TurnSample.Uniform(item),result=TurnSample.Response(item);
                int friend=TurnSample.Caller(item),hero=TurnSample.Performer(index);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                int hue=RescueHue(result);
                Paper(x,y,357,278,hot?Sun:Milk,11);
                ui.Box(x+6,y+6,345,121,Ink,6);
                ui.Box(x+10,y+10,335,111,Indigo,5);
                ui.Portrait(false,friend,x+11,y+17,100,false);
                ui.Portrait(true,hero,x+235,y+14,105,true);
                float pop=hot && feedback>0?.5f+.5f*Mathf.Sin(Clock*8):0;
                ui.RescueRing(id,x+178,y+52-6*pop,93+10*pop,pop,7-pop*7);
                ui.Box(x+85,y+90,188,33,Ink,6);
                ui.Words(Roster.Names[friend]+" 사고  ›  "+Roster.Names[hero],x+90,y+89,178,34,18,Aqua);
                ui.Words(item==20?"오발 재방송":item==21?"적 회복 재방송":R.Result(id,result),x+17,y+127,320,50,29,Ink);
                string rule=hot?C.Zone[TurnSample.Venue(index)]+"   ·   한 턴 보기   ›":
                    result==R.Regular?RescueShort[R.Suit(id)]:R.Rule(id,result);
                ui.Words(rule,x+12,y+171,332,43,21,Indigo);
                ui.Box(x+16,y+217,325,46,Ink,7);
                ui.Words(result==R.Regular?C.Suit[R.Suit(id)]:result==R.Weapon?NightWork.Dept[R.Dept(id)]:R.Results[result],
                    x+28,y+217,179,45,20,hue,Left);
                ui.Words(R.Rate(result),x+207,y+217,118,45,23,hue,Right);
            }
        }

        void RescueResult()
        {
            var a=Trip.RescueAt(Trip.Leg);
            if(!a.Seen) return;
            int friend=a.Starter,owner=a.Owner;
            bool good=a.Delta!=0 && (a.To<0)==(a.Delta<0);
            ui.Box(246,99,1107,144,Ink,8);
            ui.RescueRing(a.Id,345,162,148,1,-7);
            ui.Words(R.Result(a.Id,a.Result),431,111,493,76,41,Sun,Left);
            ui.Words("출동 시   "+R.Rate(a.Result),935,119,359,64,29,RescueHue(a.Result),Right);
            ui.Words(NameOf(owner)+"   "+RescueTalk(a),434,179,852,50,25,White,Left);
            ui.Box(296,263,475,147,Indigo,9);
            ui.Portrait(false,game.Players[friend].Hero,300,270,136,false);
            ui.Words(NameOf(friend)+"의 사고",443,275,304,53,25,Milk,Left);
            ui.Words(CallValue(a.Anchor,a.Change),444,328,163,62,33,Coral,Left);
            ui.Words("X = "+Mathf.Min(6,Mathf.Abs(a.Change)),604,336,138,52,24,White,Right);
            ui.Words("›",772,269,55,118,53,Berry);
            ui.Box(829,263,475,147,Indigo,9);
            ui.Portrait(good,game.Players[owner].Hero,833,270,136,false);
            ui.Words(NameOf(owner)+" 출동",976,275,304,53,25,Milk,Left);
            ui.Words(CallValue(a.To,a.Delta),976,328,290,62,33,good?Aqua:Coral,Left);
            ui.Words(C.Suit[R.Suit(a.Id)]+"   ×   "+NightWork.Dept[R.Dept(a.Id)]+"     /     "+R.Rule(a.Id,a.Result),
                295,417,1005,57,24,Indigo);
            string target=a.To<0?StreetTarget(a.Unit-1):NameOf(a.To)+(a.Delta>0?" 회복":" 피격")+"  ·  팀";
            string extra=a.Spill>0?"   ·   "+a.Spill+"마리도 −1씩":a.Overflow>0?"   ·   초과 회복 "+a.Overflow:
                a.Blocked>0?"   ·   방어 "+a.Blocked:a.Aid>0?"   ·   먼저 회복 +"+a.Aid:"";
            ui.Words("추첨   "+CallValue(a.Original,a.Raw)+"     ›     "+target+" 체력   "+a.Prior+" → "+a.Left+extra,
                295,473,1005,66,27,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   출동 기록",1054,586,244,63,Aqua,22);
        }
    }
}
