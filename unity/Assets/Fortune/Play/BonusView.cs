using UnityEngine;
using static Sillyeok.Board;
using B=Sillyeok.NightBonus;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] GiftQuips={
            "“불붙인 건 하나였는데.”","“쟤 식권도 받아요?”","“한 대 더요? 누구를?”","“멍든 데 붙이래요.”",
            "“반품이 왜 내 쪽으로 와!”","“오늘은 나도 좀 먹자.”","“내 몫도 있었어?”","“저 이거 안 시켰어요.”",
            "“아까 그 손님 또 왔어.”","“물 없이 드세요.”","“영수증도 두 장 나왔네.”","“방금 건 취소할게요.”",
            "“옆으로 좀 넘겨줘.”","“반씩 먹자며!”","“네 것도 찍어 왔어.”","“얘가 대신 계산한대요.”"
        };
        static string BonusTalk(BonusNote a) => a.Result==B.Sellout?"“창고에 있던 걸 다 던졌어?”":
            a.Result==B.Refund?"“보스도 회원이었어?”":a.Result==B.Wholesale?"“한 박스가 한 개래요.”":
            a.Result==B.Exchange?B.Place(a.Id)==0?"“주소가 한 칸 밀렸어!”":
            B.Place(a.Id)==1?"“약 봉지가 똑같이 생겼잖아!”":"“두 봉지 묶음이래.”":GiftQuips[a.Id%16];
        static string BonusRate(BonusNote a) => B.Result(a.Id,a.Result)+"   "+B.Rate(a.Result);
        static int BonusHue(int result) => result==B.Sellout?Aqua:result==B.Refund?Coral:
            result==B.Wholesale?0xcda4ff:result==B.Exchange?0xffb45c:Sun;

#if FESTIVAL_PROBE
        int bonusPreview,bonusHeadline;
#endif

        // Use the endpoints, not the animated pose, to keep the heading
        // stable for the full throw when someone is in the back lane.
        bool BackRowAtSign()
        {
            foreach(var p in game.Players) {
                if(Mathf.Min(p.Y,p.StartY)>356) continue;
                if(Mathf.Min(p.X,p.StartX)<1260 && Mathf.Max(p.X,p.StartX)>340) return true;
            }
            return false;
        }

        // Before contact the bag knows the outfit, never the coupon.
        // Delay the banner until the opening weapon's number can be read.
        bool BonusBanner(HitBeat beat)
        {
            var n=Trip;
            if(!n.Bonuses || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && B.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!n.Wrapping(game) || Present-game.Latest.At<10)) return false;
            int owner=flight?h.From:game.Actor;
            int id=B.Id(n.Kits[owner]);
            if(id<0) return false;
            bool landed=flight && beat.Landed;
            var a=landed?n.BonusAt(n.Leg):default;
            int hue=landed?BonusHue(a.Result):Sun;
            string name=landed?B.Result(id,a.Result):"2+1 사은품";
            string odds=landed?B.Rate(a.Result):"개봉 중";
            string message=landed?NameOf(owner)+"   "+BonusTalk(a):NameOf(owner)+"   ·   "+B.Label(id);
            string line=landed?StrikeTarget(h)+"   "+StrikeValue(h):
                B.TargetNames[B.Pair(id)]+"   /   "+B.Effects[B.Extra(id)]+"   ·   "+B.Extras[B.Place(id)]+" 24%";
            int tone=landed && h.Blunder?Coral:landed?Aqua:Milk;
            if(BackRowAtSign()) {
                ui.Badge(431,88,738,46,Ink,10);
                ui.Box(438,93,263,36,hue,5);
                ui.LuckyBag(id,464,110,44,landed?1:0,6);
                ui.Words(name+"   "+odds,489,91,205,39,21,Ink);
                string label=landed?NameOf(owner)+"   →   "+line:
                    NameOf(owner)+"   ·   "+B.Label(id)+"   /   "+B.Extras[B.Place(id)]+" 24%";
                ui.Words(label,711,88,441,44,22,tone);
            } else {
                ui.Badge(431,93,738,91,Ink,16);
                ui.Badge(442,102,216,72,hue,9);
                ui.LuckyBag(id,483,135,83,landed?1:0,6);
                ui.Words(name,524,103,128,37,22,Ink);
                ui.Words(odds,522,137,130,34,20,Ink);
                ui.Words(message,666,97,480,43,22,White);
                ui.Words(line,666,139,480,39,landed?25:20,tone);
            }
#if FESTIVAL_PROBE
            if(landed) bonusHeadline=h.At;
            else if(!flight) bonusPreview=game.Roll;
#endif
            return true;
        }
        Vector2 BagSpot(int seat)
        {
            var f=Body(seat);
            float side=f.Chest.x>800?-1:1;
            return f.Chest+new Vector2(side*(f.Size*.39f+38),Mathf.Max(-76,243-f.Chest.y));
        }
        void FoldBag(float tick)
        {
            if(!HasMix || feedback==0 || ShowingHistory || !Trip.Wrapping(game)) return;
            float age=tick-game.Latest.At-7;
            if(age<=0) return;
            int owner=game.Actor;
            int id=B.Id(Trip.Kits[owner]);
            var p=BagSpot(owner);
            float t=Smooth(age/8),lift=feedback>1?Hop(Mathf.Clamp01(age/16)):0;
            ui.LuckyBag(id,p.x,p.y-lift*15,84*t+lift*12,0,(t-1)*17+6,t);
        }
        void FlyBonus(HitBeat beat,Vector2 to)
        {
            int seat=beat.Hit.From;
            var origin=BagSpot(seat);
            float t=beat.FlightProgress,arc=Hop(t),side=origin.x>800?-1:1;
            var p=Vector2.Lerp(origin,to,t);
            p.y-=arc*(feedback>1?84:32);
            if(seat==beat.Hit.To) p.x+=side*arc*55;
            float pop=beat.Landed?Smooth(beat.Age*4):0;
            ui.LuckyBag(beat.Hit.Source-B.Start-1,p.x,p.y,84+18*arc+19*beat.Shock,pop,
                6+side*arc*22,beat.Landed?1-Smooth(beat.Age/1.2f):1);
        }
    }
}
