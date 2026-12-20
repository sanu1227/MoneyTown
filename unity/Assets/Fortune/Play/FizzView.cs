using UnityEngine;
using static Sillyeok.Board;
using F=Sillyeok.NightFizz;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int fillingAt,pouredAt;
#endif
        static readonly string[] Sips={
            "“체리가 왜 날아가?”","“다음 분, 주스요!”","“뼈는 붙었어.”","“레몬 두 번 짰어.”",
            "“빈 컵은 받아 가세요.”","“옆 테이블 거예요.”","“빨대에서 전기 나와.”","“녹기 전에 드세요!”",
            "“환불은 탄산으로.”","“컵도 반납이에요!”","“씨 몇 개 삼켰어?”","“빨대는 인원수대로!”",
            "“안에 돌이 들어 있네.”","“철분이 너무 많은데?”","“그건 씹는 거야!”","“퇴근 전에 한 모금.”"
        };
        static string Sip(FizzNote a) => a.Result==F.Rupture?"“밸브 그쪽 아니야!”":
            a.Result==F.Fountain?"“잠깐, 수도꼭지가 안 잠겨!”":
            a.Result==F.Ice?(a.Blocked>0?"“뚜껑으로 막았어!”":"“얼음도 돈 받아?”"):
            a.Result==F.Lid?(F.Cup(a.Id)==3?"“주소 또 바뀌었어?”":F.Cup(a.Id)==2?"“컵을 왜 뒤집어!”":
                F.Cup(a.Id)==1?"“이름 안 썼잖아.”":"“두 잔 시킨 적 없는데!”"):Sips[F.Flavor(a.Id)];
        static string SodaName(int id,int result) => result==F.Regular?F.Label(id):
            result==F.Lid?F.Lids[F.Cup(id)]:F.Names[result];
        static string SodaRate(FizzNote a) => SodaName(a.Id,a.Result)+"   "+F.Rate(a.Result);
        static int SodaHue(int result) => result==F.Rupture?Coral:result==F.Fountain?Sun:result==F.Lid?
            0xffa9db:result==F.Ice?0xa2dcff:Aqua;
        static string MeterChange(int change) => change==0?"":"    합동기 "+Plus(change);

        bool DrinkBanner(HitBeat beat)
        {
            if(!Street || !Trip.Drinks || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && F.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!Trip.Pouring(game) || Present-game.Latest.At<10)) return false;
            bool landed=flight && beat.Landed;
            var a=flight?Trip.DrinkAt(Trip.Leg):default;
            int seat=flight?a.Owner:game.Actor;
            int id=F.Id(Trip.Kits[seat]);
            int hue=landed?SodaHue(a.Result):Sun;
            string name=Shorten(NameOf(seat),6);
            string label=landed?SodaName(id,a.Result):"리필 중";
            string odds=landed?F.Rate(a.Result):F.Cups[F.Cup(id)];
            string value=landed?StrikeTarget(h)+"  "+StrikeValue(h)+MeterChange(a.Gain):
                "회복 "+game.Latest.Overflow+" 초과   ›   "+F.Label(id);
            int tone=landed && h.Blunder?Coral:landed?Aqua:White;
            if(BackRowAtSign()) {
                ui.Badge(431,88,738,46,Ink,10);
                ui.Box(438,93,263,36,hue,5);
                ui.SodaCup(id,464,110,45,landed?1:0,7);
                ui.Words(label+"   "+odds,489,91,205,39,21,Ink);
                ui.Words(name+"   ›   "+value,710,88,444,44,22,tone);
            } else {
                ui.Badge(431,93,738,91,Ink,16);
                ui.Badge(442,102,216,72,hue,9);
                ui.SodaCup(id,483,135,82,landed?1:0,7);
                ui.Words(label,523,103,132,37,22,Ink);
                ui.Words(odds,523,137,132,34,20,Ink);
                ui.Words(name+"   "+(landed?Sip(a):"“남은 건 포장해 주세요.”"),666,97,480,43,22,White);
                ui.Words(value,666,139,480,39,landed?24:22,tone);
            }
#if FESTIVAL_PROBE
            if(landed) pouredAt=h.At;
            else if(!flight) fillingAt=game.Latest.At;
#endif
            return true;
        }

        void FillCup(float tick)
        {
            if(!Street || feedback==0 || ShowingHistory || !Trip.Pouring(game)) return;
            float age=tick-game.Latest.At-7;
            if(age<=0) return;
            int seat=game.Actor;
            var p=BagSpot(seat);
            float t=Smooth(age/8);
            float bounce=feedback>1?Hop(Mathf.Clamp01(age/16)):0;
            ui.SodaCup(F.Id(Trip.Kits[seat]),p.x,p.y-bounce*16,92*t+bounce*9,bounce,9-20*(1-t),t);
        }
        void ThrowCup(HitBeat beat,Vector2 to)
        {
            var h=beat.Hit;
            var p=BagSpot(h.From);
            float t=beat.FlightProgress,arc=Hop(t),side=p.x>800?-1:1;
            var centre=Vector2.Lerp(p,to,t);
            if(h.From==h.To) centre.x+=arc*side*52;
            centre.y-=arc*(feedback>1?91:32);
            ui.SodaCup(h.Source-1-F.Start,centre.x,centre.y,90+13*arc+15*beat.Shock,
                beat.Landed?1:0,7+side*arc*26,beat.Landed?1-Smooth(beat.Age/1.2f):1);
        }
    }
}
