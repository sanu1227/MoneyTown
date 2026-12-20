using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Second street only. Each attraction owns one tenth of the visible
    // setup space, so drawing a booth never consumes a combat or loot roll.
    public static class NightBooth
    {
        public const int Count=5, Chance=10, Street=1, Bullseye=7, Finish=2;
        const int Bucket=100000000;
        public static readonly string[] Shouts={"","뽑았다!","셋이 똑같아!","딱 7점!","스트라이크!","당겼다!"};

        public static int Draw(int setup)
        {
            if((uint)setup>=10*Bucket) throw new ArgumentOutOfRangeException(nameof(setup));
            return Math.Max(0,setup/Bucket-4);
        }

        internal static int Rehearse(int setup,int booth)
        {
            if((uint)(booth-1)>=Count || (uint)setup>=10*Bucket) throw new ArgumentOutOfRangeException();
            return (booth+4)*Bucket+setup%Bucket;
        }

        public static StreetGoal Type(int booth)
        {
            if((uint)(booth-1)>=Count) throw new ArgumentOutOfRangeException(nameof(booth));
            return StreetGoal.Bell+booth;
        }
    }

    public sealed partial class NightState
    {
        public bool Booths;
        public int Stalls;
        // Six second streets, three bits apiece. Preserve their identities
        // for the route, armband history and a resumed room after a boss.
        public int StallAt(int leg) => (Stalls>>(leg*3))&7;
        public int Booth => Round==NightBooth.Street?StallAt(Leg):0;
        public bool SingleStreet => IsStreetTrial && (Parade>0 || Booth>0 || Detour>0);

        internal void PostBooth()
        {
            if(!Booths || Round!=NightBooth.Street) return;
            int bit=Leg*3;
            Stalls=(Stalls&~(7<<bit))|(NightBooth.Draw(Setup)<<bit);
        }

        internal bool ValidBooths()
        {
            if(!Booths) return Stalls==0;
            if(!Ribbons || !Detours || (uint)Stalls>=1<<18 || (uint)Setup>=1000000000) return false;
            for(int i=0;i<C.Legs;i++) {
                int booth=StallAt(i);
                if(booth>NightBooth.Count || (booth>0 && (Visited&(2<<(i*4)))==0)) return false;
            }
            return Round!=NightBooth.Street || Booth==NightBooth.Draw(Setup);
        }

        // Scores are relative to the visible setup. All counters start at
        // zero, including the two sides of a sign and the claw's first rail.
        public int ClawSlot(int fallen,int score)
        {
            if(score==4) return -1;
            for(int i=0;i<4;i++) {
                int slot=(Setup+score+i)&3;
                if((fallen&(1<<slot))==0) return slot;
            }
            return -1;
        }

        public int FlipFaces(int score) => (1+Setup%6)^score;
        public int HeadPin(int fallen) => ClawSlot(fallen,0);

        // A blocked attack does not knock any pins over. The other pins
        // lose one point exactly once, even on a double or a joint attack.
        internal bool Scatter(int target,bool killed,int at) => Goal==StreetGoal.Burst && killed ||
            Goal==StreetGoal.Bowling && target==HeadPin(BeforeContact(at));

        static int NeedForBooth(StreetGoal goal) => goal==StreetGoal.Claw?1:goal==StreetGoal.Flip?3:
            goal==StreetGoal.Darts?NightBooth.Bullseye:goal==StreetGoal.Bowling?2:2*NightBooth.Finish;
        internal int BoothNeed => NeedForBooth(Goal);
        internal int BoothProgress(int score)
        {
            switch(Goal) {
                case StreetGoal.Claw: return score==4?1:0;
                case StreetGoal.Flip:
                    int lit=C.Bits(FlipFaces(score));
                    return Math.Max(lit,3-lit);
                case StreetGoal.Tug: return NightBooth.Finish+score;
                default: return score;
            }
        }

        internal int BeforeContact(int at)
        {
            int mask=0;
            for(int i=0;i<Pack.Count;i++)
                if(Pack.Down[i]>=0 && Pack.Down[i]<at) mask|=1<<i;
            return mask;
        }

        internal int PrizeAt(int at) => ClawSlot(BeforeContact(at),SignBefore);

        // Only the actual, signed contact moves an attraction. A direct
        // impact with three splashes is still one pull on the rope.
        internal int NextBoothScore(int before,StreetContact c,int delta,int at)
        {
            if(delta==0) return before;
            if(Goal==StreetGoal.Tug)
                return Math.Max(-NightBooth.Finish,Math.Min(NightBooth.Finish,before+((c.To<0)==(delta>0)?1:-1)));
            if(c.To<0 || delta>=0) return before;
            int hit=(1<<c.To)|c.Spill;
            switch(Goal) {
                case StreetGoal.Claw:
                    int claw=ClawSlot(BeforeContact(at),before);
                    if(claw<0) return before;
                    return (hit&(1<<claw))!=0?4:(claw+1-Setup)&3;
                case StreetGoal.Flip: return before^hit;
                case StreetGoal.Darts:
                    int distance=(before-delta)%(2*NightBooth.Bullseye);
                    return Math.Min(distance,2*NightBooth.Bullseye-distance);
                case StreetGoal.Bowling:
                    int strike=0;
                    for(int i=0;i<Pack.Count;i++) if(Pack.Down[i]==at) strike++;
                    return Math.Max(before,Math.Min(2,strike));
                default: return before;
            }
        }

        bool ValidBoothScore(Frame s)
        {
            int max=Goal==StreetGoal.Flip?7:Goal==StreetGoal.Claw?4:
                Goal==StreetGoal.Darts?NightBooth.Bullseye:2;
            int min=Goal==StreetGoal.Tug?-NightBooth.Finish:0;
            if(SignBefore<min || SignBefore>max || SignScore<min || SignScore>max ||
                BoothProgress(SignBefore)==BoothNeed) return false;
            if(s.Hits.Count==0) return SignScore==0 && SignBefore==0;
            // Rebuild the full play when it fits in the twelve-hit window.
            // With an older tail, verify the final transition at minimum.
            int start=s.Hits.Count==12?s.Hits.Count-1:0;
            int prior=start>0?SignBefore:0;
            for(int i=start;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(i==s.Hits.Count-1 && prior!=SignBefore || BoothProgress(prior)==BoothNeed) return false;
                prior=NextBoothScore(prior,Pack.Trail[i],h.Delta,h.At);
            }
            return SignScore==prior;
        }
    }
}
