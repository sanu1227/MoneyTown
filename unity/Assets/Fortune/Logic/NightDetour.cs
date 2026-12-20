using System;

namespace Sillyeok
{
    // The setup roll is already public at arrival. Keep the original luggage,
    // ticket and target streams untouched. Zero is the familiar street.
    public static class NightDetour
    {
        public const int Count=5;
        public static readonly int[] Percent={50,15,15,10,9,1};
        public static readonly string[] Shouts={
            "길이 열렸다!", "풍선 다 터졌다!", "전원 차단!", "꼬리 잡았다!", "신기록!", "오늘은 칼퇴!"
        };
        public static int Draw(int setup)
        {
            if((uint)setup>=1000000000) throw new ArgumentOutOfRangeException(nameof(setup));
            int face=setup/10000000;
            for(int i=0;i<Percent.Length;i++) {
                if(face<Percent[i]) return i;
                face-=Percent[i];
            }
            throw new InvalidOperationException("Detour weights");
        }

        public static StreetGoal Type(int route)
        {
            if((uint)(route-1)>=Count) throw new ArgumentOutOfRangeException(nameof(route));
            return StreetGoal.Boss+route;
        }

        // A rehearsal can request one of the six signs using a real public
        // setup in that bucket. No future roll or route override is serialized.
        internal static int Rehearse(int setup,int route)
        {
            if((uint)route>Count) throw new ArgumentOutOfRangeException(nameof(route));
            int lo=0;
            for(int i=0;i<route;i++) lo+=Percent[i];
            return lo*10000000+setup%(Percent[route]*10000000);
        }
    }

    public sealed partial class NightState
    {
        public bool Detours;
        // Three bits per leg. Zero includes unreached and skipped streets,
        // distinguished by Visited. A sign is only drawn on the third street.
        public int Signs;
        public int SignAt(int leg) => Signs>>(leg*3)&7;
        public int Detour => Round==2?SignAt(Leg):0;
        public StreetGoal GoalAt(int leg,int road)
        {
            int parade=road==0?FloatAt(leg):0;
            if(parade>0 && parade<=NightParade.Count) return NightParade.Type(parade);
            int booth=road==NightBooth.Street?StallAt(leg):0;
            if(booth>0 && booth<=NightBooth.Count) return NightBooth.Type(booth);
            int sign=road==2?SignAt(leg):0;
            return sign>0 && sign<=NightDetour.Count?NightDetour.Type(sign):NightCatalog.Goals[Zones[leg]*4+road];
        }
        internal void PostSign()
        {
            if(!Detours || Round!=2) return;
            int bit=3*Leg;
            Signs=(Signs&~(7<<bit))|(NightDetour.Draw(Setup)<<bit);
        }
        internal bool ValidSigns()
        {
            if(!Detours) return Signs==0;
            if(!Habits || (uint)Signs>=1<<18 || (uint)Setup>=1000000000) return false;
            for(int i=0;i<6;i++) {
                int code=SignAt(i);
                if(code>NightDetour.Count || (code!=0 && (Visited&(4<<(4*i)))==0)) return false;
            }
            return Round!=2 || Detour==NightDetour.Draw(Setup);
        }

        // Two pairs. The symbol as well as the color changes for each circuit.
        public int CircuitA => (Setup&1)==0?3:5;
        public bool Refill => Goal==StreetGoal.Rush || Goal==StreetGoal.Tail;
        public int StreetNeed => NeedAt(Key);
        public int NeedAt(int key)
        {
            var goal=GoalAt(key/4,key%4);
            if(goal>=StreetGoal.Relay) return NightParade.Need(goal);
            if(goal>=StreetGoal.Claw) return NeedForBooth(goal);
            switch(goal) {
                case StreetGoal.Keys: case StreetGoal.Circuit: return 2;
                case StreetGoal.Meter: return (HealthAt(key,Kits.Length)*3+3)/4;
                case StreetGoal.Bell: case StreetGoal.Tail: return 1;
                default: return UnitCount(goal);
            }
        }

        // Health can change on the ticket reveal when there is no attack.
        // A balloon pops on contact only. The strength meter counts actual
        // damage, not a health swap or the HP of an escaping creature.
        public int SignScore,SignBefore;
        internal void AfterReveal()
        {
            if(Goal!=StreetGoal.Balloons) return;
            for(int i=0;i<4;i++) if(Pack.Life[i]==UnitHP(i)) SignScore&=~(1<<i);
            SignBefore=SignScore;
        }

        int NextScore(int before,StreetContact target,int delta)
        {
            if(target.To<0) return before;
            if(Goal==StreetGoal.Balloons) {
                if(delta<0) return before|Pack.Gone|target.Spill|(1<<target.To);
                if(Pack.Life[target.To]==UnitHP(target.To)) return before&~(1<<target.To);
            }
            if(Goal==StreetGoal.Meter && delta<0)
                return Math.Min(StreetNeed,before-delta);
            return before;
        }

        internal void MarkImpact(StreetContact target,Impact h,bool alive)
        {
            if(Parade==0 && Detour==0 && Booth==0) return;
            SignBefore=SignScore;
            SignScore=Parade>0?NightParade.Next(Goal,SignBefore,h,alive):
                Booth>0?NextBoothScore(SignBefore,target,h.Delta,h.At):NextScore(SignBefore,target,h.Delta);
        }

        internal bool ValidScore(Frame s)
        {
            if(Parade>0) return ValidParadeScore(s);
            if(Booth>0) return ValidBoothScore(s);
            if(Goal!=StreetGoal.Balloons && Goal!=StreetGoal.Meter || s.Hits.Count==0)
                return SignScore==0 && SignBefore==0;
            if(Goal==StreetGoal.Balloons) {
                if((uint)SignScore>=16 || (uint)SignBefore>=15 ||
                    (SignScore&Pack.Gone)!=Pack.Gone) return false;
                for(int i=0;i<4;i++) if((SignScore&(1<<i))!=0 && Pack.Life[i]==UnitHP(i)) return false;
                // The following ticket can refill balloons after the previous hit.
                if(s.Turn!=null && s.Turn.At>s.Latest.At) return true;
            } else if((uint)SignScore>StreetNeed || (uint)SignBefore>=StreetNeed) return false;
            return SignScore==NextScore(SignBefore,Pack.Trail[Pack.Trail.Count-1],s.Latest.Delta);
        }

        // The view supplies pre-impact counters until the prop lands.
        public int Progress(int fallen,int score)
        {
            if(Parade>0) return NightParade.Points(Goal,fallen,score);
            if(Booth>0) return BoothProgress(score);
            switch(Goal) {
                case StreetGoal.Balloons: return NightCatalog.Bits(score);
                case StreetGoal.Circuit:
                    return ((fallen&CircuitA)!=0?1:0)+((fallen&(15^CircuitA))!=0?1:0);
                case StreetGoal.Tail: return (fallen&32)!=0?1:0;
                case StreetGoal.Meter: return score;
                case StreetGoal.Bell: return fallen!=0?1:0;
                default: return NightCatalog.Bits(fallen&Objective);
            }
        }
    }
}
