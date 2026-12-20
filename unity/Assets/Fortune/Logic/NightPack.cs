using System;
using System.Collections.Generic;

namespace Sillyeok
{
    public enum StreetGoal { Sweep, Waves, Keys, Rush, Burst, Boss, Balloons, Circuit, Tail, Meter, Bell,
        Claw, Flip, Darts, Bowling, Tug, Relay, Flowers, Cars, Wave, Drums, Misfire }

    // One contact per Frame.Hits entry, only for a street battle. Spill is the
    // mask of other bodies that each lost one HP on the same contact.
    [Serializable]
    public struct StreetContact
    {
        // Cast is the unit that opened a signature. A trap it wakes can
        // actually be delivered by a different unit (By).
        public int By, To, Spill, Cast;
        public int MainChange(int change) => change+NightCatalog.Bits(Spill);
    }

    [Serializable]
    public sealed class NightPack
    {
        // Units keep their index for the whole fight. New arrivals can take a
        // departed unit's lane, never its identity or its lost health.
        public int[] Life=Array.Empty<int>(), Joined=Array.Empty<int>(), Down=Array.Empty<int>(), Lane=Array.Empty<int>();
        public int Acting=-1;
        public List<StreetContact> Trail=new List<StreetContact>(12);
        [NonSerialized] int remaining;
        public int Count => Life.Length;
        public int InPlay {
            get {
                int live=0;
                for(int i=0;i<Count;i++) if(Life[i]>0 && Joined[i]>=0) live|=1<<i;
                return live;
            }
        }
        public int Gone {
            get {
                int gone=0;
                for(int i=0;i<Count;i++) if(Life[i]==0) gone|=1<<i;
                return gone;
            }
        }
        public int Total {
            get {
                int total=0;
                foreach(int life in Life) total+=life;
                return total;
            }
        }
        public int LastEntry {
            get {
                int at=0;
                foreach(int time in Joined) at=Math.Max(at,time);
                return at;
            }
        }

        // Reconnection can happen between reinforcements or mid-chain.
        internal bool Valid(Frame s)
        {
            var n=s.Night;
            if(Life==null || Joined==null || Down==null || Lane==null || Trail==null ||
                Count!=n.Units || Joined.Length!=Count || Down.Length!=Count || Lane.Length!=Count ||
                Acting< -1 || Acting>=Count || Trail.Count!=(n.Boss?0:s.Hits.Count)) return false;
            if(n.Boss) return true;
            int lanes=0,active=0;
            bool overtime=(s.Phase==Phase.Replay || s.Phase==Phase.Result) && s.Enemy==0 && s.Latest?.Cause==Technique.Overtime;
            for(int i=0;i<Count;i++) {
                if((uint)Life[i]>n.UnitHP(i) || Joined[i]< -1 || Joined[i]>s.Now ||
                    (Life[i]>0?Down[i]!=-1:Down[i]<=0 || Down[i]>s.Now || Down[i]<=Joined[i])) return false;
                if(i<n.Front) {
                    if(Joined[i]!=0 || Lane[i]!=i) return false;
                } else if(Joined[i]<0) {
                    if(Lane[i]!=-1 || (overtime?Down[i]!=s.Latest.At:Life[i]!=n.UnitHP(i))) return false;
                    continue;
                } else if(Joined[i]==0 || (uint)Lane[i]>=n.Front ||
                    (i!=n.Front && (Joined[i-1]<0 || Joined[i-1]>Joined[i]))) return false;
                if(Joined[i]>0) {
                    bool replaced=false;
                    for(int j=0;j<i;j++) if(Lane[i]==Lane[j]) {
                        if(Down[j]<0 || Down[j]>Joined[i]) return false;
                        if(Down[j]==Joined[i]) replaced=true;
                    }
                    if(n.Goal==StreetGoal.Waves) {
                        if(Down[0]<0 || Down[1]<0 || Joined[i]!=Math.Max(Down[0],Down[1])) return false;
                    } else if(!replaced) return false;
                }
                if(Life[i]>0) {
                    if((lanes&(1<<Lane[i]))!=0) return false;
                    lanes|=1<<Lane[i]; active++;
                }
            }
            if((n.StreetCleared?0:Total)!=s.Enemy ||
                (!n.StreetCleared && active==0) || (s.Phase==Phase.Draw && Acting!=-1)) return false;
            if(n.Refill && active!=Math.Min(3,Count-NightCatalog.Bits(Gone))) return false;
            if(n.Goal==StreetGoal.Waves && (Joined[2]!=Joined[3] ||
                (!overtime && ((Gone&3)==3)!=(Joined[2]>=0)))) return false;
            if(s.Between && Acting!=-1) return false;
            if(s.Phase==Phase.Fight && !s.Between && s.Streak==0 && (s.Actor<0 ? Acting<0 || (InPlay&(1<<Acting))==0 : Acting!=-1))
                return false;
            for(int k=0;k<Trail.Count;k++) {
                var h=s.Hits[k];
                var c=Trail[k];
                if(h==null || (h.From<0?!Present(c.By,h.At):c.By!=-1) ||
                    (h.To<0?!Present(c.To,h.At):c.To!=-1) || (c.To>=0 && c.By>=0 && c.By!=c.To)) return false;
                if(h.Cause==Technique.NightSpecial?!Present(c.Cast,h.At):c.Cast!=-1) return false;
                int spill=0;
                if(c.To>=0 && h.Delta<0 && h.Cause!=Technique.Overtime) {
                    int others=0;
                    for(int i=0;i<Count;i++) if(i!=c.To && Present(i,h.At)) others|=1<<i;
                    spill=Splash(n,h,c.To,others);
                }
                if(c.Spill!=spill) return false;
            }
            return true;
        }

        int Splash(NightState n,Impact h,int unit,int others)
        {
            if(h.From>=0 && (h.Double || h.Partner>=0) || n.Scatter(unit,Down[unit]==h.At,h.At)) return others;
            return n.Goal==StreetGoal.Cars?NightParade.Bump(unit,others):0;
        }

        bool Present(int unit,int at) => (uint)unit<Count && Joined[unit]>=0 && Joined[unit]<at &&
            (Down[unit]<0 || Down[unit]>=at);

        internal void Start(NightState n)
        {
            int count=n.Units;
            Life=new int[count]; Joined=new int[count]; Down=new int[count]; Lane=new int[count];
            Trail.Clear();
            remaining=0;
            Acting=-1;
            for(int i=0;i<count;i++) {
                Life[i]=n.UnitHP(i);
                Joined[i]=Down[i]=Lane[i]=-1;
                if(i<n.Front) { Joined[i]=0; Lane[i]=i; }
            }
        }

        // A pack still takes one place in the shuffled employee/enemy action
        // order. Draw a living attacker without replacement within that place.
        internal void Prepare(DrawBag draw,bool attacking)
        {
            Acting=-1;
            if(!attacking || Count==0) return;
            int live=InPlay;
            remaining&=live;
            if(remaining==0) remaining=live;
            Acting=NightCatalog.PickBit(draw,remaining);
            remaining^=1<<Acting;
        }

        void Enter(NightState n,int now)
        {
            int live=InPlay;
            if(n.Goal==StreetGoal.Waves && live!=0) return;
            int open=(1<<n.Front)-1;
            for(int i=0;i<Count;i++) if((live&(1<<i))!=0) open&=~(1<<Lane[i]);
            for(int i=0;i<Count && open!=0;i++) {
                if(Joined[i]>=0) continue;
                int lane=0;
                while((open&(1<<lane))==0) lane++;
                Lane[i]=lane;
                Joined[i]=now;
                open^=1<<lane;
            }
        }

        // Keep one enemy side for effects such as "pick a side" or shared
        // frost. Only after redirects is a concrete living body selected.
        // Damage never overflows to another unit except for explicit splash.
        internal int Resolve(Frame s,DrawBag draw,Impact h,int to,int amount,int issuer)
        {
            var n=s.Night;
            int live=InPlay;
            var contact=new StreetContact { By=-1,To=-1,Cast=h.Cause==Technique.NightSpecial?Acting:-1 };
            if(h.From<0) {
                // Delayed effects keep their original caster while it is on
                // screen. Departed sprites never come back to deliver a hit.
                int by=issuer>=0?issuer:Acting;
                contact.By=by>=0 && (live&(1<<by))!=0?by:NightCatalog.PickBit(draw,live);
            }
            int change=0;
            if(to<0) {
                int i=contact.To=contact.By>=0?contact.By:NightCatalog.PickBit(draw,live);
                if(h.Cause==Technique.Overtime) {
                    change=-s.Enemy;
                    for(int j=0;j<Count;j++) if(Life[j]>0) {
                        Life[j]=0; Down[j]=s.Now;
                    }
                } else {
                    amount=n.ProtectUnit(s,h,i,amount);
                    int cap=n.UnitHP(i);
                    int after=Math.Max(0,Math.Min(cap,Life[i]+amount));
                    change=after-Life[i];
                    h.Overflow=Math.Max(0,Life[i]+amount-cap);
                    Life[i]=after;
                    if(after==0) Down[i]=s.Now;
                    if(change<0) {
                        contact.Spill=Splash(n,h,i,live&~(1<<i));
                        for(int j=0;j<Count;j++) if((contact.Spill&(1<<j))!=0) {
                            if(--Life[j]==0) Down[j]=s.Now;
                            change--;
                        }
                    }
                    if(after==0 || contact.Spill!=0) Enter(n,s.Now);
                }
            }
            if(Trail.Count==12) Trail.RemoveAt(0);
            Trail.Add(contact);
            return change;
        }
    }

    public sealed partial class NightState
    {
        public NightPack Pack=new NightPack();
        public StreetGoal Goal => GoalAt(Leg,Round);
        public int Units => UnitCount(Goal);
        internal static int UnitCount(StreetGoal goal) =>
            goal==StreetGoal.Tail || goal==StreetGoal.Rush?6:goal==StreetGoal.Waves?4:FrontSize(goal);
        public int Front => FrontSize(Goal);
        public static int FrontSize(StreetGoal goal) => goal==StreetGoal.Boss?0:goal==StreetGoal.Waves?2:
            goal==StreetGoal.Sweep || goal==StreetGoal.Rush || goal==StreetGoal.Tail ||
            goal==StreetGoal.Meter || goal==StreetGoal.Bell || goal==StreetGoal.Flip || goal==StreetGoal.Darts ||
            goal==StreetGoal.Relay || goal==StreetGoal.Flowers || goal==StreetGoal.Wave?3:4;
        // All six possible pairs of numbered key bearers occur in public setups.
        static readonly int[] Pairs={3,5,9,6,10,12};
        public int Marks => Goal==StreetGoal.Keys?Pairs[Setup%6]:0;
        public int Objective => Marks!=0?Marks:(1<<Units)-1;
        public bool StreetCleared => !Boss && ((Pack.Gone&Objective)==Objective ||
            (Parade>0 || Detour>0 || Booth>0) && Progress(Pack.Gone,SignScore)==StreetNeed);
        public int UnitHP(int i)
        {
            // One sturdy pin and three lighter ones. The arrow moves if
            // the lead falls. Individual bars retain their original HP.
            if(Goal==StreetGoal.Bowling) return i==(Setup&3)?Kits.Length*4:2;
            int total=Health(Kits.Length);
            return total/Units+(i<total%Units?1:0);
        }
        public int UnitArt(int i) => StreetArt(Enemy,i);
        public static int Kind(int i) => (i+(i>=3?1:0))%3;
        public static int StreetArt(int stage,int i) => stage/4*4+((stage%4+Kind(i))%3);
        public string Mission => NightCatalog.StreetNames[(int)Goal];
        public string Order => NightCatalog.Orders[(int)Goal];
    }
}
