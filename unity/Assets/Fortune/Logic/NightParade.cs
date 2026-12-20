using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // One public setup per street. The parade consumes none of the action,
    // target, equipment or souvenir draws. Index zero is the usual street.
    public static class NightParade
    {
        public const int Count=6, Baton=1, Flower=2, Cars=3, Wave=4, Drums=5, Wrong=6;
        public const int BothDrums=256;
        const int Bucket=10000000;
        public static readonly int[] Percent={50,12,12,10,8,7,1};
        public static readonly string[] Shouts={"","바통 도착!","꽃이 활짝!","운행 끝!","파도 성공!","딱 맞았다!","실수 대성공!"};
        public static int Draw(int setup)
        {
            if((uint)setup>=100*Bucket) throw new ArgumentOutOfRangeException(nameof(setup));
            int face=setup/Bucket;
            for(int i=0;i<=Count;i++) {
                if(face<Percent[i]) return i;
                face-=Percent[i];
            }
            throw new InvalidOperationException("Invalid parade weights");
        }
        public static StreetGoal Type(int index)
        {
            if((uint)(index-1)>=Count) throw new ArgumentOutOfRangeException(nameof(index));
            return StreetGoal.Tug+index;
        }
        internal static int Rehearse(int setup,int index)
        {
            if((uint)(index-1)>=Count || (uint)setup>=100*Bucket) throw new ArgumentOutOfRangeException();
            int lo=0;
            for(int i=0;i<index;i++) lo+=Percent[i];
            return lo*Bucket+setup%(Percent[index]*Bucket);
        }

        public static int Need(StreetGoal goal)
        {
            switch(goal) {
                case StreetGoal.Relay: case StreetGoal.Wave: return 3;
                case StreetGoal.Flowers: return 6;
                case StreetGoal.Cars: return 4;
                case StreetGoal.Drums: return 2;
                case StreetGoal.Misfire: return 1;
                default: throw new ArgumentOutOfRangeException(nameof(goal));
            }
        }

        public static int Holder(int score) => (score&7)-1;
        public static int Points(StreetGoal goal,int gone,int score)
        {
            switch(goal) {
                case StreetGoal.Relay: return score>>3;
                case StreetGoal.Cars: return C.Bits(gone);
                case StreetGoal.Drums: return score==BothDrums?2:score==0?0:1;
                default: return score;
            }
        }

        // One regular hit pushes the next occupied car in track order.
        // The normal all-target splash always takes precedence.
        public static int Bump(int target,int others)
        {
            for(int i=1;i<4;i++) {
                int pick=1<<((target+i)&3);
                if((others&pick)!=0) return pick;
            }
            return 0;
        }

        // Count the signed impact actually received, including any splash.
        // A prepaid heal is a separate benefit, not a second drumbeat.
        internal static int Next(StreetGoal goal,int prior,Impact h,bool alive)
        {
            if(!alive || h.Cause==Technique.Overtime || h.Delta==0) return prior;
            switch(goal) {
                case StreetGoal.Relay:
                    if(h.From<0 || h.To>=0 || h.Delta>=0 || Holder(prior)==h.From) return prior;
                    return (((prior>>3)+1)<<3)|(h.From+1);
                case StreetGoal.Flowers:
                    return Math.Min(6,prior+(h.Delta>0?3:h.To<0?1:0));
                case StreetGoal.Wave: return Math.Max(prior,Math.Min(3,h.Order+1));
                case StreetGoal.Drums:
                    int beat=Math.Abs(h.Delta);
                    return beat==prior?BothDrums:beat;
                case StreetGoal.Misfire: return h.Blunder?1:prior;
                default: return 0;
            }
        }

        internal static bool ScoreIsValid(StreetGoal goal,int score,int players)
        {
            switch(goal) {
                case StreetGoal.Relay:
                    return score==0 || (uint)((score>>3)-1)<3 && (uint)Holder(score)<players;
                case StreetGoal.Cars: return score==0;
                case StreetGoal.Drums: return (uint)score<=20*players || score==BothDrums;
                default: return (uint)score<=Need(goal);
            }
        }

        // A successful objective may end on an ally hit, or on either
        // side recovering. Check the last signed change against the actual
        // mission instead of treating all such outcomes as normal damage.
        internal static bool Exit(StreetGoal goal,NightFinish row)
        {
            var h=row.Hit;
            if(!row.Escaped || h.Delta==0 || h.Delta>(h.To<0?row.Left:row.Team) ||
                row.Score!=Need(goal) || row.Cause==Technique.Overtime) return false;
            switch(goal) {
                case StreetGoal.Relay: return row.Prior==2 && row.From>=0 && h.To<0 && h.Delta<0;
                case StreetGoal.Flowers: return row.Prior+(h.Delta>0?3:h.To<0?1:0)>=6;
                case StreetGoal.Wave: return h.Order>=2;
                case StreetGoal.Drums: return row.Prior==1;
                case StreetGoal.Misfire: return row.From>=0 && (h.To<0?h.Delta>0:h.Delta<0);
                default: return false;
            }
        }
    }

    public sealed partial class NightState
    {
        public bool Parades;
        // Store the six countersigns, never future setups or combat seeds.
        public int Floats;
        public int FloatAt(int leg) => (Floats>>(leg*3))&7;
        public int Parade => Round==0?FloatAt(Leg):0;
        internal void PostParade()
        {
            if(!Parades || Round!=0) return;
            int bit=Leg*3;
            Floats=(Floats&~(7<<bit))|(NightParade.Draw(Setup)<<bit);
        }

        internal bool ValidParades()
        {
            if(!Parades) return Floats==0;
            if(!Bonuses || !Booths || (uint)Floats>=1<<18 || (uint)Setup>=1000000000) return false;
            for(int i=0;i<C.Legs;i++) {
                int index=FloatAt(i);
                if(index>NightParade.Count || index>0 && (Visited&(1<<(4*i)))==0) return false;
            }
            return Round!=0 || Parade==NightParade.Draw(Setup);
        }

        bool ValidParadeScore(Frame s)
        {
            var goal=Goal;
            if(!NightParade.ScoreIsValid(goal,SignScore,s.Count) ||
                !NightParade.ScoreIsValid(goal,SignBefore,s.Count)) return false;
            if(s.Hits.Count==0) return SignScore==0 && SignBefore==0;
            int end=s.Hits.Count-1;
            int start=s.Hits.Count<12?0:end;
            int prior=start==0?0:SignBefore;
            for(int i=start;i<=end;i++) {
                var h=s.Hits[i];
                if(i==end && prior!=SignBefore || h.Delta< -s.MaxTeam || h.Delta>s.MaxTeam ||
                    NightParade.Points(goal,BeforeContact(h.At),prior)>=NightParade.Need(goal)) return false;
                prior=NightParade.Next(goal,prior,h,i<end || s.Team>0);
            }
            return prior==SignScore;
        }
    }
}
