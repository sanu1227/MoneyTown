using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Once per district after the first. On a quiet street duet the latest
    // traits of the two performers turn the SAME swing into a short act.
    public static class NightTandem
    {
        public const int Count=16, Faces=10000, Results=6, Emergency=77;
        public const int Script=0, Reverse=1, Twice=2, Swap=3, Payday=4, Prop=5;
        public const string Title="즉석 콤비";
        public static readonly string[] Names={
            "쌍발 폭죽","적진 왕진","불꽃 앙코르","포탄 특송",
            "우정 테스트","둘이서 양호실","관객 한 명","옆자리 퀵",
            "박수 대신 폭탄","순회 진료","더블 캐스팅","찾아가는 공연",
            "반송 대포","수상한 문병","복불복 콘서트","주소 불명"
        };
        public static readonly string[] Targets={"적","짝꿍","원래 표적","본인·적 각 50%"};
        public static readonly string[] Effects={"피해 6 또는 8","회복 6 또는 8","원래 효과 두 배","적 피해 · 아군 회복"};
        public static readonly string[] Outcomes={"대본대로","반대로","두 배","배역 교환","회장님 카드","진짜 대포"};
        public static readonly string[] Rules={
            "두 사람의 특성대로 실행해.","회복과 피해가 뒤바뀌어.","위력이 두 배가 돼.",
            "앞뒤 특성을 바꿔서 읽어.","짝꿍에게 회복 77!","내게 피해 77!"
        };
        public static readonly int[] Weights={7000,2000,800,198,1,1};
        public static string Rate(int outcome) =>
            (Weights[outcome]/100m).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static int Pick(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            for(int i=0;i<Results;i++) {
                if(face<Weights[i]) return i;
                face-=Weights[i];
            }
            throw new InvalidOperationException();
        }

        // Trait 1 arrives at the first boss, 2 at the third boss, 3 on
        // entry to district five. Never read a later trait for an old act.
        public static int Slot(int leg) => leg<1 || leg>=6?-1:leg<3?4:leg==3?5:6;
        public static int Role(NightKit kit,int leg)
        {
            int slot=Slot(leg);
            if(slot<0 || !C.Fits(slot,kit.Items[slot])) return -1;
            return NightWork.Department(kit.Items[slot]/C.PerFamily);
        }
        public static int Id(NightKit lead,NightKit mate,int leg)
        {
            int a=Role(lead,leg),b=Role(mate,leg);
            return a<0 || b<0?-1:4*a+b;
        }
        public static int Roles(int id,int result) => result==Swap?4*(id%4)+id/4:id;
        public static bool Toss(int id,int result) => result<Payday && Roles(id,result)/4==3;
        public static int Target(int id,int result,int lead,int mate,int original,bool away)
        {
            if(result==Payday) return mate;
            if(result==Prop) return lead;
            switch(Roles(id,result)/4) {
                case 0: return -1;
                case 1: return mate;
                case 2: return original;
                default: return away?-1:lead;
            }
        }
        public static int Value(int id,int result,int target,int amount)
        {
            if(result==Payday) return Emergency;
            if(result==Prop) return -Emergency;
            int power=Math.Abs(amount);
            int effect=Roles(id,result)%4;
            int value=effect==0?-power-2:effect==1?power+2:effect==2?amount*2:target<0?-power:power;
            return result==Reverse?-value:result==Twice?2*value:value;
        }
    }

    [Serializable]
    public struct TandemNote
    {
        public int Key,Turn,Root,At,Lead,Mate,Id,Result;
        public int Aim,Base,Original,Raw,To,Delta,Unit,Spill;
        // Health after redirection and defence. Each secondary victim
        // lost exactly one point, so the main target has a separate delta.
        public int Left,Blocked,Overflow,Aid;
        public int Prior => Left-Delta-Spill;
        public int Leg => Key/4;
        public bool Seen => At>0;
        public int Roles => NightTandem.Roles(Id,Result);
        public int Planned => NightTandem.Value(Id,Result,Original,Base);
        public bool Matches(Impact h) => Seen && h!=null && h.At==At && h.Root==Root && h.Order==0 &&
            h.Cause==Technique.Duet && h.From==Lead && h.Partner==Mate && h.Original==Original &&
            h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.Delta==Delta && h.To==To && h.Combo==0 && h.Source==0 && h.Tape==0;
        public int Stage(NightState n) => NightState.StreetArt(n.Zones[Leg]*4+Key%4,Unit-1);
    }

    public sealed partial class NightState
    {
        public bool Tandems;
        public TandemNote[] PairLog=Array.Empty<TandemNote>();

        public TandemNote TandemAt(int leg)
        {
            if(Tandems) foreach(var a in PairLog) if(a.Leg==leg) return a;
            return default;
        }

        public bool CanPair(Frame s) => Tandems && Leg>0 && !Boss && Dispensed &&
            s.Phase==Phase.Fight && s.Cause==Technique.Duet && s.Streak==0 &&
            s.Turn?.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && s.Roll!=StuntRoll &&
            !TandemAt(Leg).Seen;

        internal void NotePair(TandemNote note,Impact h,int team)
        {
            note.To=h.To; note.Delta=h.Delta;
            note.Original=h.Original; note.Raw=h.Raw;
            note.Blocked=h.Blocked; note.Overflow=h.Overflow; note.Aid=h.Aid;
            note.Left=team;
            if(h.To<0) {
                var line=Pack.Trail[Pack.Trail.Count-1];
                note.Unit=line.To+1;
                note.Left=Pack.Life[line.To];
                note.Spill=C.Bits(line.Spill);
            }
            int count=PairLog.Length;
            Array.Resize(ref PairLog,count+1);
            PairLog[count]=note;
        }

        internal bool ValidPairs(Frame s)
        {
            if(!Tandems) return PairLog==null || PairLog.Length==0;
            if(!Transfers || s.Turn==null || PairLog==null || PairLog.Length>Leg) return false;
            int leg=0,last=0,roll=0;
            foreach(var a in PairLog) {
                if((uint)a.Key>Key || a.Leg<=leg || a.Key%4==3 || WinnerAt(a.Key)<0 ||
                    a.At<=last || a.At>s.Now || a.Root<=roll || a.Root>s.Roll || a.Turn<1 || a.Turn>s.Turn.Draws ||
                    (uint)a.Lead>=s.Count || (uint)a.Mate>=s.Count || a.Lead==a.Mate ||
                    !Actor(a.Aim) || !Actor(a.To) || !Actor(a.Original) ||
                    (uint)a.Id>=NightTandem.Count || (uint)a.Result>=NightTandem.Results ||
                    a.Id!=NightTandem.Id(Kits[a.Lead],Kits[a.Mate],a.Leg) ||
                    (a.Base!=-4 && a.Base!=-6 && a.Base!=4 && a.Base!=6) ||
                    a.Original!=NightTandem.Target(a.Id,a.Result,a.Lead,a.Mate,a.Aim,a.Original<0) ||
                    a.Raw!=a.Planned && (a.Planned<=0 || a.Raw!=a.Planned*2) ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || (uint)a.Blocked>6 || (uint)a.Overflow>512 ||
                    (uint)a.Aid>3 || a.Overflow>0 && a.Delta<0 || (uint)a.Left>s.MaxTeam) return false;
                if(a.To<0) {
                    int count=UnitCount(GoalAt(a.Leg,a.Key%4));
                    if(a.Unit<1 || a.Unit>count || (uint)a.Spill>=count || a.Spill>0 && a.Delta>= -a.Spill) return false;
                } else if(a.Spill!=0 || a.Unit!=0) return false;
                int cap=a.To<0 && a.Key==Key?UnitHP(a.Unit-1):s.MaxTeam;
                if(a.Prior<=0 || a.Prior>cap || a.Left>cap || a.Overflow>0 &&
                    (a.To>=0 || a.Key==Key) && a.Left!=cap) return false;
                if(a.Key==Key) {
                    if(!Dispensed || s.Phase==Phase.Draw || s.Hits.Count==0 || a.Root==StuntRoll ||
                        a.Raw!=(a.Planned>0 && s.Rule==MarketRule.Clinic?a.Planned*2:a.Planned)) return false;
                    bool matched=false;
                    for(int i=0;i<s.Hits.Count;i++) {
                        var h=s.Hits[i];
                        if(h.At!=a.At && (h.Root!=a.Root || h.Order!=0)) continue;
                        var line=Pack.Trail[i];
                        if(!a.Matches(h) || line.To+1!=a.Unit || C.Bits(line.Spill)!=a.Spill) return false;
                        matched=true;
                    }
                    if(!matched && a.At>=s.Hits[0].At) return false;
                }
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag casting;
        internal void CastSeed(uint seed) => casting=new DrawBag(seed^0x79b83e4du);

        // No outcome is placed on a frame during the wind-up. Equipment
        // redirects, the clinic, absorption, splash and the four-hit cap
        // all run through the existing resolver after this single roll.
        TandemNote CastPair(ref int target,ref int amount)
        {
            int a=s.Actor,b=s.Partner;
            int id=NightTandem.Id(K(a),K(b),n.Leg);
            int result=NightTandem.Pick(casting.Pick(NightTandem.Faces));
            var note=new TandemNote {
                Key=n.Key,Turn=s.Turn.Number,Root=s.Roll,At=s.Now,Lead=a,Mate=b,Id=id,Result=result,
                Aim=target,Base=amount
            };
            bool away=NightTandem.Toss(id,result) && casting.Pick(2)==0;
            target=NightTandem.Target(id,result,a,b,target,away);
            amount=NightTandem.Value(id,result,target,amount);
            return note;
        }
    }
}
