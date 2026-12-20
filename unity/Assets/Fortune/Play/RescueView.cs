using UnityEngine;
using static Sillyeok.Board;
using R=Sillyeok.NightRescue;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int dispatchRoll,rescueHeadline;
#endif
        static readonly string[] DispatchLines={
            "“사과는 하늘에다 할게.”","“테이프 좀 잡아 줘.”","“다들 면허 있어요?”","“차가운 쪽이 앞이야.”",
            "“일단 끌고 나와!”","“방금 건 지웠지?”","“물에서 코드 뽑지 마!”","“누구 체력이에요?”",
            "“취소를 두 번 눌렀어.”","“여러분, 저쪽입니다!”","“병원비로 한 판만.”","“내가 아픈 것 같아.”",
            "“얼음 더 넣어 줘?”","“어라, 내 열쇠도!”","“쿠션 위로 떨어져!”","“안 맵게 해 달랬잖아.”"
        };
        static string RescueTalk(RescueNote a) => a.Result==R.Deducted?"“월급에서 깐다고요?”":
            a.Result==R.Approved?"“진단서 한 장에 이만큼?”":a.Result==R.Again?
            (a.Anchor<0?"“손님, 더 드세요!”":"“이렇게 맞았다고?”"):
            a.Result==R.Weapon?"“일단 이걸로 막아 봐!”":DispatchLines[R.Suit(a.Id)];
        static int RescueHue(int result) => result==R.Deducted || result==R.Again?Coral:
            result==R.Approved?Aqua:result==R.Weapon?0xcda4ff:Sun;
        static string RescueRate(RescueNote a) => R.Result(a.Id,a.Result)+"   "+R.Rate(a.Result);
        static string CallValue(int to,int delta) => (to<0?"적 ":"팀 ")+Plus(delta);

        bool RescueBanner(HitBeat beat)
        {
            if(!Street || !Trip.Rescues || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && R.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!Trip.Responding(game) || Present-game.Latest.At<10)) return false;
            bool landed=flight && beat.Landed;
            var a=flight?Trip.RescueAt(Trip.Leg):default;
            int who=flight?a.Owner:game.Actor,other=flight?a.Starter:game.Latest.From;
            int id=R.Id(Trip.Kits[who]);
            if(id<0) return false;
            int hue=landed?RescueHue(a.Result):Sun;
            string label=landed?R.Result(id,a.Result):R.Title;
            string odds=landed?R.Rate(a.Result):"출동!";
            string name=Shorten(NameOf(who),6),friend=Shorten(NameOf(other),6);
            string value=landed?StrikeTarget(h)+"   "+StrikeValue(h):"";
            int tone=landed && h.Blunder?Coral:landed?Aqua:White;
            if(BackRowAtSign()) {
                ui.Badge(431,88,738,46,Ink,10);
                ui.Box(438,93,263,36,hue,5);
                ui.RescueRing(id,464,110,46,landed?1:0,6);
                ui.Words(label+"   "+odds,489,91,205,39,21,Ink);
                ui.Words(landed?name+"   →   "+value:friend+" 사고   →   "+name+" 출동",711,88,441,44,22,tone);
            } else {
                ui.Badge(431,93,738,91,Ink,16);
                ui.Badge(442,102,216,72,hue,9);
                ui.RescueRing(id,482,134,81,landed?1:0,7);
                ui.Words(label,524,103,128,37,22,Ink);
                ui.Words(odds,522,137,130,34,20,Ink);
                ui.Words(landed?name+"   "+RescueTalk(a):friend+" 사고   →   "+name+" 출동",
                    666,97,480,43,22,White);
                ui.Words(landed?value:"“비켜 봐, 내가 수습할게!”",666,139,480,39,landed?25:22,tone);
            }
#if FESTIVAL_PROBE
            if(landed) rescueHeadline=h.At;
            else if(!flight) dispatchRoll=game.Roll;
#endif
            return true;
        }

        void LaunchRing(float tick)
        {
            if(!Street || feedback==0 || ShowingHistory || !Trip.Responding(game)) return;
            float age=tick-game.Latest.At-7;
            if(age<=0) return;
            int seat=game.Actor;
            var p=BagSpot(seat);
            float t=Smooth(age/8),lift=feedback>1?Hop(Mathf.Clamp01(age/16)):0;
            ui.RescueRing(R.Id(Trip.Kits[seat]),p.x,p.y-lift*18,83*t+lift*11,0,6-19*(1-t),t);
        }
        void FlyRing(HitBeat beat,Vector2 to)
        {
            var h=beat.Hit;
            var p=BagSpot(h.From);
            float t=beat.FlightProgress,arc=Hop(t),side=p.x>800?-1:1;
            var centre=Vector2.Lerp(p,to,t);
            if(h.From==h.To) centre.x+=arc*side*53;
            centre.y-=arc*(feedback>1?87:33);
            ui.RescueRing(h.Source-1-R.Start,centre.x,centre.y,84+16*arc+21*beat.Shock,
                beat.Landed?1:0,6+side*arc*22,beat.Landed?1-Smooth(beat.Age/1.2f):1);
        }
    }
}
