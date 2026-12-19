using System;
using Surface=Sillyeok.StreetMap.Surface;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A passing vehicle uses one real enemy basic attack, never an extra
    // combatant. Only the lane is known during approach. The status lands
    // after equipment has redirected, blocked or amplified the contact.
    public static class NightRoad
    {
        public const int Lead=23, Faces=8;
        public static readonly string[] Vehicles={
            "경품 수레","동전 펀치","토끼 발사대","탈주 목마","구슬 대포",
            "오리 구조대","산소통 수레","해적 튜브","고드름 썰매","역주행 보트",
            "야식 수레","우산 수거차","반송 상자","급행 택배","빙수 썰매",
            "거울 썰매","유령 마차","팝콘 수레","뻐꾸기 열차","실험용 스프링",
            "행진 수레","폭죽 드론","속보 헬기","앰프 발사대","풍선 비행선",
            "무인 셔틀","막배 튜브","화물 객차","구름 열기구","종이 전투기"
        };
        public static readonly string[] Reactions={
            "자석","풍선 3개","설탕","서리","감전","소금","안전판"
        };
        public static readonly string[] Rules={
            "다음 첫 타를 끌어당겨","풍선이 터져 다른 표적에 피해 2","다음 회복 +3",
            "다음 피해 +2 또는 회복 지연","행동 후 다른 표적에 방전","다음 피해 +2","방어막 +2"
        };
        public static readonly string[] Directions={"정주행","역주행","양쪽 동시"};
        public static readonly string[] Chances={"맞은 쪽 100%","맞은 쪽 75%  /  반대 25%","맞은 쪽 50%  /  반대 25%  /  양쪽 25%"};
        public static readonly string[] Quips={
            "이거 끌려가는데?","누가 세 개나 불었어?","설탕은 빼 달랬죠.","팥은 안 주나요?",
            "충전기는 제가 아닌데요.","짜다. 월급도 짜고.","전 안전한데 차는요?"
        };
        public const int Pad=6;
        public static int Effect(int zone,int street) => street==0?Pad:(int)StreetMap.Floor(zone);
        public static int Direction(int street,int face)
        {
            if((uint)street>=3 || (uint)(face-1)>=Faces) throw new ArgumentOutOfRangeException();
            return street==0?0:street==1?face>6?1:0:face<=4?0:face<=6?1:2;
        }
        public static int Weight(int street,int kind)
        {
            int count=0;
            for(int i=1;i<=Faces;i++) if(Direction(street,i)==kind) count++;
            return count;
        }
        public static bool Eligible(Frame s) => s.Turn!=null && s.Turn.Kind==Surprise.Normal &&
            !GoldTicket.Applies(s.Turn) && s.Cause==Technique.Basic && s.Actor<0 && s.Streak==0;
    }

    [Serializable]
    public struct RoadPass
    {
        public int Root, Unit, Start, Aim;
        public int At, To, Delta, Face, Across, Applied;
        public bool Seen => Root>0;
        public bool Hit => At>0;
        public bool HasEffect => Face>0;
        public int First(int road) => NightRoad.Direction(road,Face)==1?Across:To;
        public int Second(int road) => NightRoad.Direction(road,Face)==2?Across:-2;
        public bool Matches(Impact h) => Hit && h!=null && h.At==At && h.Root==Root && h.Order==0 &&
            h.Cause==Technique.Basic && h.From<0 && h.To==To && h.Original==Aim && h.Delta==Delta;
        internal bool Empty => Root==0 && Unit==0 && Start==0 && Aim==0 && Sealed;
        internal bool Sealed => At==0 && To==0 && Delta==0 && Face==0 && Across==0 && Applied==0;
    }

    public sealed partial class NightState
    {
        public bool Traffic;
        [NonSerialized] internal bool RoadReel;
        public RoadPass[] Passes=Array.Empty<RoadPass>();
        public RoadPass Crossing => Traffic && !Boss?Passes[Round]:default;
        public bool Approaching => Crossing.Seen && !Crossing.Hit;
        internal bool MarkRoad(Frame s,int aim)
        {
            if(!Traffic || Boss || Passes[Round].Seen || !NightRoad.Eligible(s)) return false;
            Passes[Round]=new RoadPass {Root=s.Roll,Unit=Pack.Acting,Start=s.Now,Aim=aim};
            return true;
        }

        internal bool ValidRoad(Frame s)
        {
            if(!Traffic) return Passes==null || Passes.Length==0;
            if(!Carries || Passes==null || Passes.Length!=3) return false;
            int last=0,roll=0;
            for(int i=0;i<3;i++) {
                var p=Passes[i];
                if(!p.Seen) {
                    if(!p.Empty) return false;
                    continue;
                }
                var goal=C.Goals[4*Zone+i];
                if(i>Round || WinnerAt(4*Leg+i)<0 || p.Root<=roll || p.Root>s.Roll ||
                    p.Start<=last || p.Start>s.Now || (uint)p.Unit>=UnitCount(goal) || !Actor(p.Aim) ||
                    (i==Round && (p.Start<s.Since && !p.Hit || s.Phase==Phase.Draw ||
                    Pack.Joined[p.Unit]<0 || Pack.Joined[p.Unit]>p.Start))) return false;
                if(!p.Hit) return p.Sealed && i==Round && s.Phase==Phase.Fight && !s.Between &&
                    s.Roll==p.Root && NightRoad.Eligible(s) && Pack.Acting==p.Unit &&
                    s.TargetAt-s.PhaseTicks<=NightRoad.Lead+8 && AllLaterEmpty(i);
                if(p.At<p.Start+NightRoad.Lead || p.At>s.Now || !Actor(p.To) ||
                    p.Delta< -s.MaxTeam || p.Delta>s.MaxTeam || (uint)p.Face>NightRoad.Faces) return false;
                if(p.HasEffect) {
                    int dir=NightRoad.Direction(i,p.Face);
                    if((uint)p.Applied>(dir==2?3:1) || (dir==0 ? p.Across!=-2 :
                        !Actor(p.Across) || (p.To<0)==(p.Across<0))) return false;
                } else if(p.Applied!=0 || p.Across!=0) return false;
                if(i==Round) {
                    bool ended=s.Phase==Phase.Replay || s.Phase==Phase.Result;
                    if((ended && s.Latest.At==p.At)==p.HasEffect) return false;
                    bool found=false;
                    for(int j=0;j<s.Hits.Count;j++) {
                        var h=s.Hits[j];
                        if(h.At==p.At) {
                            if(!p.Matches(h) || Pack.Trail[j].By!=p.Unit) return false;
                            found=true;
                        }
                    }
                    if(!found && (s.Hits.Count!=12 || s.Hits[0].At<=p.At)) return false;
                }
                last=p.At; roll=p.Root;
            }
            return true;
        }
        bool AllLaterEmpty(int index)
        {
            for(int i=index+1;i<3;i++) if(!Passes[i].Empty) return false;
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag road;
        internal void RoadSeed(uint seed) { road=new DrawBag(seed^0x834b209du); }

        void PassVehicle(Impact h)
        {
            if(!n.Approaching || n.Crossing.Root!=h.Root || h.Order!=0) return;
            ref var pass=ref n.Passes[n.Round];
            pass.At=h.At; pass.Delta=h.Delta; pass.To=h.To;
            if(!Alive) return;
            pass.Face=1+road.Pick(NightRoad.Faces);
            int kind=NightRoad.Direction(n.Round,pass.Face);
            pass.Across=kind==0?None:h.To<0?road.Pick(Count):Foe;
            int effect=NightRoad.Effect(n.Zone,n.Round);
            if(ApplyRoad(pass.First(n.Round),effect)) pass.Applied|=1;
            if(kind==2 && ApplyRoad(pass.Across,effect)) pass.Applied|=2;
        }

        bool ApplyRoad(int who,int effect)
        {
            var st=Status(who);
            switch(effect) {
                case (int)Surface.Walk: Magnet(Foe,who); return st.Magnet;
                case (int)Surface.Spring: Balloon(Foe,who,3,C.Pop); return true;
                case (int)Surface.Drift: Season(Foe,who,true); return st.Sugar;
                case (int)Surface.Ice: Ice(Foe,who); return st.Ice;
                case (int)Surface.Belt: Electricity(Foe,who); return st.Charge;
                case (int)Surface.Wind: Season(Foe,who,false); return st.Salt;
                case NightRoad.Pad:
                    int before=st.Shield;
                    Shield(who,2);
                    return st.Shield>before;
                default: throw new ArgumentOutOfRangeException(nameof(effect));
            }
        }
    }
}
