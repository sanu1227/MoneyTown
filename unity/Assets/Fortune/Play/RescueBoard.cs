using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRescue;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The room may confirm an impact a couple of animation frames
        // early. F8 and the live banner share the same reveal boundary.
        RescueNote OpenCall(int leg)
        {
            var a=Trip.RescueAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        // Only a fresh shortcut follows the active helper. Once the user is
        // browsing a co-worker, switching tabs must keep that chosen seat.
        int RescueSeat(int fallback)
        {
            if(!Trip.Rescues || Trip.Boss) return fallback;
            if(Trip.Responding(game)) return game.Actor;
            var last=Trip.RescueAt(Trip.Leg);
            if(last.Seen && last.Key==Trip.Key && (game.Roll==last.Root || Replay)) return last.Owner;
            if(game.Phase!=Phase.Draw) return fallback;
            int ready=Trip.Responders();
            if((ready&(1<<fallback))!=0) return fallback;
            for(int i=0;i<game.Count;i++) if((ready&(1<<i))!=0) return i;
            return fallback;
        }

        RescueNote CallFor(int seat)
        {
            if(billLeg>=R.FirstLeg) {
                var a=OpenCall(billLeg);
                if(a.Seen && a.Owner==seat) return a;
            }
            for(int i=C.Legs-1;i>=R.FirstLeg;i--) {
                var a=OpenCall(i);
                if(a.Seen && a.Owner==seat) return a;
            }
            return default;
        }

        bool RescueAction(string id)
        {
            if(!ReadingNight || !OnNight || nightTab!=6 || !Trip.Rescues ||
                !id.StartsWith("nightCall",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(9),out int leg) && leg>=R.FirstLeg && leg<C.Legs) {
                var a=OpenCall(leg);
                if(a.Seen) { SeatInSheet(a.Owner); billLeg=leg; }
            }
            return true;
        }

        void RescueRow()
        {
            var chosen=CallFor(nightSeat);
            for(int leg=R.FirstLeg;leg<C.Legs;leg++) {
                var a=OpenCall(leg);
                float x=74+(leg-R.FirstLeg)*309;
                bool hot=Area("nightCall"+leg,x,731,296,85,a.Seen);
                bool on=a.Seen && chosen.Seen && a.Leg==chosen.Leg;
                ui.Box(x,731,296,85,on || hot?Sun:Ink,8);
                if(a.Seen) {
                    ui.RescueRing(a.Id,x+40,772,71,on?1:0,5);
                    ui.Words((leg+1)+"구역    "+(a.Owner+1)+"P 출동",x+79,734,203,36,19,on||hot?Ink:Aqua);
                    ui.Words(R.Result(a.Id,a.Result),x+78,769,204,39,22,on||hot?Indigo:White);
                } else {
                    bool over=leg<Trip.Leg || leg==Trip.Leg && (Trip.Boss || Trip.LastFight && Replay || game.Phase==Phase.Result);
                    string label=Trip.IsRehearsal && leg!=Trip.Leg?"연습 제외":over?"미출동":"대기";
                    ui.Words((leg+1)+"구역   "+label,x+5,733,286,80,22,Slate);
                }
            }
        }

        void RescuePanel(int id)
        {
            var a=CallFor(nightSeat);
            ui.RescueRing(id,820,362,108,a.Seen?1:0,7);
            ui.Words("수습반   "+(id+1).ToString("00")+" / "+R.Count,886,307,261,52,23,Aqua,Left);
            ui.Words(C.Suit[R.Suit(id)]+"   ×   "+NightWork.Dept[R.Dept(id)],1137,307,369,52,21,Milk,Right);
            ui.Words(R.Label(id),882,353,448,66,40,Sun,Left);
            ui.Words("출동할 때마다",1281,364,221,49,20,Slate,Right);
            void Option(int result,int row,float x,float width,string text) {
                float y=427+row*54;
                ui.Box(x,y,width,47,Ink,5);
                ui.Words(text,x+11,y+1,width-117,43,21,Milk,Left);
                ui.Words(R.Rate(result),x+width-107,y+1,96,43,21,RescueHue(result),Right);
            }
            Option(R.Regular,0,777,724,R.Rule(id,R.Regular));
            Option(R.Weapon,1,777,724,R.Result(id,R.Weapon)+"   ·   "+R.Rule(id,R.Weapon));
            Option(R.Again,2,777,724,R.Results[R.Again]+"   ·   "+R.Rule(id,R.Again));
            Option(R.Approved,3,777,357,"산재 승인   회복 99");
            Option(R.Deducted,3,1144,357,"자비 부담   피해 99");
            if(a.Seen) {
                ui.Words((a.Leg+1)+"구역 "+(a.Key%4+1)+"번째 길   "+a.Turn+"턴    "+RescueRate(a),
                    777,648,724,51,22,RescueHue(a.Result),Left);
                GearReceipt(0,777,Shorten(NameOf(a.Starter),5)+" 사고",CallValue(a.Anchor,a.Change) + "   X="+Mathf.Min(6,Mathf.Abs(a.Change)),705);
                GearReceipt(1,1024,"추첨",CallValue(a.Original,a.Raw),705);
                GearReceipt(2,1271,"실제 적용",CallValue(a.To,a.Delta),705);
                return;
            }
            var paid=OpenCall(Trip.Leg);
            string hint=Trip.Responding(game) && game.Actor==nightSeat?"수습하러 가는 중!":
                paid.Seen?"이번 구역은 "+Shorten(NameOf(paid.Owner),7)+" 출동 완료":"5·6구역 일반전에서 구역당 팀 1회";
            ui.Words(hint,777,650,724,45,23,Sun,Left);
            ui.Words("보통 표에서 동료가 팀을 때리거나 적을 회복하면 빈 2타에 출동해.\n3세트가 여럿이면 사고 친 사람을 빼고 한 명을 뽑아.\nX는 첫 타의 실제 변화량으로 최대 6. 99는 사고 친 직원 몫이야.",
                777,699,725,122,21,White,Left);
        }
    }
}
