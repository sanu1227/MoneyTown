using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTandem;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] ActHues={Milk,0xff9e83,Sun,0xd8b1ff,Aqua,0xff93b3};

        bool HasPair(Impact h) => OnNight && h!=null && h.Partner>=0 && Trip.TandemAt(Trip.Leg).Matches(h);

        // The advance heal can share the tick of a duet but has its own cause.
        bool PeakPair(NightHighlight h,out TandemNote a)
        {
            a=OnNight && !h.Before && h.Partner>0?Trip.TandemAt(h.Key/4):default;
            return a.Seen && a.Key==h.Key && a.At==h.At;
        }

        static string ActRate(TandemNote a) => T.Outcomes[a.Result]+"   "+T.Rate(a.Result);
        static string PairLabel(TandemNote a) => T.Names[a.Id];

#if FESTIVAL_PROBE
        int previewRoll;
#endif
        // Finish reading the previous strike before sharing the next
        // script. Reserve the last eleven ticks even after a long chain.
        bool CastIntro(HitBeat beat,float wind)
        {
            if(game.Between || wind<=0 || game.Partner<0 || !Trip.CanPair(game) ||
                wind>11 && beat.Hit!=null && beat.Age<14) return false;
            int lead=game.Actor,mate=game.Partner;
            int id=T.Id(Trip.Kits[lead],Trip.Kits[mate],Trip.Leg);
            if(id<0) return false;
#if FESTIVAL_PROBE
            previewRoll=game.Roll;
#endif
            ui.Badge(419,88,762,58,Ink,10);
            ui.Clapper(id,464,111,82,1,5);
            ui.Words(Pair(lead,mate),513,91,220,49,23,White);
            ui.Words(T.Names[id]+"    ·    대본 추첨 중",746,91,403,49,23,Sun);
            return true;
        }

        void PairHeadline(HitBeat beat)
        {
            var a=Trip.TandemAt(Trip.Leg);
            int k=a.Result,tint=ActHues[k];
            if(SimpleFight) { bonusChance="짝꿍 "+T.Rate(k); return; }
            float bump=feedback>0?Hop(Mathf.Clamp01(beat.Age/4)):0;
            ui.Box(470,148,660,50,Ink,9);
            ui.Box(481,152,226,40,tint,6);
            ui.Clapper(a.Roles,512,166,72+bump*12,0,-6+bump*12);
            ui.Words(T.Title,555,150,138,43,22,Ink);
            ui.Words(ActRate(a),710,150,210,43,21,tint);
            string note=k==T.Swap?T.Names[a.Roles]:k==T.Payday?"짝꿍 회복 77":k==T.Prop?"본인 피해 77":
                k==T.Reverse?"회복 ↔ 피해":k==T.Twice?"위력 × 2":"특성대로!";
            ui.Words(note,926,150,188,43,21,White);
        }

        void FlyClapper(HitBeat beat,Vector2 from,Vector2 to)
        {
            float t=beat.FlightProgress;
            var a=Trip.TandemAt(Trip.Leg);
            float hop=Hop(t),side=from.x<800?1:-1;
            var p=Vector2.Lerp(from,to,t);
            p.y-=Mathf.Max(75,PathBend(beat,from,to)*.6f)*hop;
            if(a.Lead==a.To) p.x+=side*116*hop;
            float fade=beat.Landed?.66f*(1-beat.Age/1.2f):1;
            ui.Clapper(beat.Landed?a.Roles:a.Id,p.x,p.y,111+21*beat.Shock,Mathf.Min(1,3*(1-t)),side*hop*23,fade);
        }
    }
}
