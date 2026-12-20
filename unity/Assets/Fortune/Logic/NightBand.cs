using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Only the second street has a foreman. The armband belongs to a unit,
    // not a lane. A replacement never inherits it.
    public static class NightBand
    {
        public const int Picnic=1,Stroll=2,Late=3,Overnight=4,Inferno=5;
        public const int Middle=1, Faces=256, Blast=192, Cake=256;
        public static readonly string[] Jobs={"완장 없음","간식 당번","충전 당번","호위 반장","불사 반장","폭탄 당번"};
        public static readonly string[] Rules={
            "기본 규칙으로 진행",
            "퇴장하면 팀 체력 20% 회복",
            "퇴장하면 합동기 3칸 충전",
            "다른 적의 첫 직격 피해 3까지 방어",
            "적 하나가 직격에 쓰러질 때 체력 1로 버팀",
            "퇴장하면 75% 폭발 · 256개 중 케이크 하나"
        };
        public static readonly string[] Orders={
            "보통은 완장을 찬 적이 없어.",
            "완장이 쓰러지면 최대 체력의 20%만큼 회복해. 마지막 적이어도 받아.",
            "완장이 쓰러지면 합동기를 3칸 채워. 세 번째 길까지 이어져.",
            "완장이 살아 있으면 다른 적이 처음 직접 맞을 때 피해를 3까지 막아.",
            "완장이 살아 있으면 처음 직접 맞고 쓰러질 적이 체력 1로 버텨. 본인도 가능해.",
            "상자 256개 중 폭탄 192개, 꽃가루 63개, 생일 케이크 한 개."
        };
        public static bool Guards(int level) => level==Late || level==Overnight;
        public static bool Treats(int level) => level==Picnic || level==Stroll || level==Inferno;
        // Reserve the key bit pattern first. A key carrier will always have to
        // leave before this street can be cleared.
        public static int Select(StreetGoal goal,int marks,int setup)
        {
            if(goal==StreetGoal.Boss || (uint)setup>=1000000000) throw new ArgumentOutOfRangeException();
            var bag=new DrawBag(unchecked((uint)setup*2654435761u+0x9a6081b5u));
            return goal==StreetGoal.Keys?C.PickBit(bag,marks):bag.Pick(NightState.FrontSize(goal));
        }
        public static int Protect(int level,bool self,int hp,int harm)
        {
            if(harm<=0 || hp<=0) return 0;
            if(level==Late && !self) return Math.Min(harm,3);
            if(level==Overnight && harm>=hp) return harm-hp+1;
            return 0;
        }
        public static int Amount(int level,int now,int max,int face)
        {
            if(level==Stroll) return Math.Min(3,max-now);
            if(level==Picnic) return Math.Min(max/5,max-now);
            if(level!=Inferno || (uint)(face-1)>=Faces) throw new ArgumentOutOfRangeException();
            // Even when the last enemy explodes there can be no double KO.
            if(face<=Blast) return -Math.Min(max/4,now-1);
            return face==Cake?max-now:0;
        }
        public static string Outcome(int level,int face)
        {
            if(level==Inferno) return face==Cake?"생일 케이크":face>Blast?"꽃가루 대포":face>0?"꽝! 폭탄":Jobs[level];
            return Jobs[level];
        }
    }

    [Serializable]
    public struct BandNote
    {
        // Signed IDs use one-based unit numbers. Pin=0 means no second street.
        public int Pin,At,Root,By,To,Before,Power,Change,Face;
        public int Unit => Pin-1;
        public bool Assigned => Pin!=0;
        public bool Used => At>0;
        internal bool Pending => At==0 && Root==0 && By==0 && To==0 && Before==0 && Power==0 && Change==0 && Face==0;
        internal bool Matches(Impact hit) => Used && hit.At==At && hit.Root==Root && hit.From==By &&
            hit.To<0 && hit.Cause!=Technique.Overtime;
        internal void Sign(Impact hit,int unit,int before,int power,int change,int face=0)
        {
            At=hit.At; Root=hit.Root; By=hit.From; To=unit;
            Before=before; Power=power; Change=change; Face=face;
        }
    }

    public sealed partial class NightState
    {
        [NonSerialized] internal bool BandReel;
        public bool Armbands;
        public BandNote[] Bands=Array.Empty<BandNote>();
        public bool OnDuty => Armbands && Round==NightBand.Middle && Bands.Length>0;
        public BandNote Band => OnDuty?Bands[Leg]:default;
        public bool Standing => OnDuty && Pack.Life[Band.Unit]>0 && !Band.Used;
        internal void AssignBand()
        {
            if(OnDuty) Bands[Leg]=new BandNote { Pin=1+NightBand.Select(Goal,Marks,Setup) };
        }

        internal int ProtectUnit(Frame s,Impact hit,int unit,int amount)
        {
            if(amount>=0 || !Standing) return amount;
            int hp=Pack.Life[unit];
            int stop=NightBand.Protect(s.Turn.Level,unit==Band.Unit,hp,-amount);
            if(stop>0) Bands[Leg].Sign(hit,unit,hp,-amount,stop);
            return amount+stop;
        }

        internal bool ValidBands(Frame s)
        {
            if(!Armbands) return Bands==null || Bands.Length==0;
            if(!Clauses || s.Turn==null || Bands==null || Bands.Length!=(s.Turn.Level==0?0:6)) return false;
            int level=s.Turn.Level,prev=0;
            for(int i=0;i<Bands.Length;i++) {
                var b=Bands[i];
                if((Visited&(1<<(4*i+NightBand.Middle)))==0) {
                    if(b.Assigned || !b.Pending) return false;
                    continue;
                }
                var goal=C.Goals[4*Zones[i]+NightBand.Middle];
                bool live=i==Leg && OnDuty;
                if((uint)b.Unit>=FrontSize(goal) || live && b.Unit!=NightBand.Select(goal,Marks,Setup)) return false;
                if(!b.Used) {
                    if(!b.Pending) return false;
                    if(live && NightBand.Treats(level) && Pack.Down[b.Unit]>=0 &&
                        !(s.Latest?.Cause==Technique.Overtime && s.Latest.At==Pack.Down[b.Unit])) return false;
                    continue;
                }
                if(b.At<=prev || b.At>s.Now || b.Root<1 || b.Root>s.Roll || !Actor(b.By) ||
                    (uint)b.To>=UnitCount(goal) || live && s.Phase==Phase.Draw) return false;
                prev=b.At;
                if(NightBand.Guards(level)) {
                    if(b.Face!=0 || b.Before<1 || b.Before>10*s.Count || b.Power<1 || b.Power>1024 ||
                        b.Change<1 || b.Change!=NightBand.Protect(level,b.Unit==b.To,b.Before,b.Power) ||
                        live && (Pack.Down[b.Unit]>=0 && Pack.Down[b.Unit]<b.At || b.Before>UnitHP(b.To))) return false;
                } else {
                    int cap=level==NightBand.Stroll?s.Capacity:s.MaxTeam;
                    if((level==NightBand.Inferno?(uint)(b.Face-1)>=NightBand.Faces:b.Face!=0) ||
                        b.Power!=0 || b.Before>cap || b.Before<(level==NightBand.Stroll?0:1) ||
                        b.Change!=NightBand.Amount(level,b.Before,cap,b.Face) || live && Pack.Down[b.Unit]!=b.At) return false;
                }
                if(!live) continue;
                bool found=false;
                for(int j=0;j<s.Hits.Count;j++) {
                    var h=s.Hits[j];
                    if(h.At!=b.At) continue;
                    var c=Pack.Trail[j];
                    if(!b.Matches(h) || c.To!=b.To) return false;
                    if(NightBand.Guards(level)) {
                        if(c.MainChange(h.Delta)!=Math.Max(-b.Before,b.Change-b.Power)) return false;
                    } else if(c.To!=b.Unit && (c.Spill&(1<<b.Unit))==0) return false;
                    found=true;
                }
                if(!found && (s.Hits.Count<12 || s.Hits[0].At<=b.At)) return false;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag crates;
        internal void CrateSeed(uint seed) { crates=new DrawBag(seed^0x43fc1793u); }
        void DropBand(Impact h)
        {
            if(!n.OnDuty || h.To>=0 || h.Cause==Technique.Overtime || n.Band.Used ||
                n.Pack.Down[n.Band.Unit]!=h.At) return;
            int level=s.Turn.Level;
            if(!NightBand.Treats(level)) return;
            int face=level==NightBand.Inferno?1+crates.Pick(NightBand.Faces):0;
            bool power=level==NightBand.Stroll;
            int before=power?s.Charge:s.Team;
            int change=NightBand.Amount(level,before,power?s.Capacity:s.MaxTeam,face);
            var trail=n.Pack.Trail;
            n.Bands[n.Leg].Sign(h,trail[trail.Count-1].To,before,0,change,face);
            if(power) Charge(change);
            else {
                s.Team+=change;
                if(s.Turn.Position>=0) s.Turn.Team[s.Turn.Order[s.Turn.Position]+1]+=change;
            }
        }
    }
}
