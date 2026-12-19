using System;
using System.Collections.Generic;

namespace Sillyeok
{
    public enum StreetGoal { Sweep, Waves, Keys, Rush, Burst, Boss }

    // One contact per Frame.Hits entry, only for a street battle. Spill is the
    // mask of other bodies that each lost one HP on the same contact.
    [Serializable]
    public struct StreetContact
    {
        public int By, To, Spill;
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
            bool overtime=s.Phase==Phase.Replay && s.Enemy==0 && s.Latest?.Cause==Technique.Overtime;
            for(int i=0;i<Count;i++) {
                if((uint)Life[i]>n.UnitHP(i) || Joined[i]< -1 || Joined[i]>s.Now ||
                    (Life[i]>0?Down[i]!=-1:Down[i]<=0 || Down[i]>s.Now || Down[i]<=Joined[i])) return false;
                if(i<n.Front) {
                    if(Joined[i]!=0 || Lane[i]!=i) return false;
                } else if(Joined[i]<0) {
                    if(Lane[i]!=-1 || (overtime?Down[i]!=s.Since:Life[i]!=n.UnitHP(i))) return false;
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
            if(n.Goal==StreetGoal.Rush && active!=Math.Min(3,Count-NightCatalog.Bits(Gone))) return false;
            if(n.Goal==StreetGoal.Waves && (Joined[2]!=Joined[3] ||
                (!overtime && ((Gone&3)==3)!=(Joined[2]>=0)))) return false;
            if(s.Phase==Phase.Fight && s.Streak==0 && (s.Actor<0 ? Acting<0 || (InPlay&(1<<Acting))==0 : Acting!=-1))
                return false;
            for(int k=0;k<Trail.Count;k++) {
                var h=s.Hits[k];
                var c=Trail[k];
                if(h==null || (h.From<0?!Present(c.By,h.At):c.By!=-1) ||
                    (h.To<0?!Present(c.To,h.At):c.To!=-1) || (c.To>=0 && c.By>=0 && c.By!=c.To)) return false;
                int spill=0;
                if(c.To>=0 && h.Delta<0 && h.Cause!=Technique.Overtime &&
                    ((h.From>=0 && (h.Double || h.Partner>=0)) || (n.Goal==StreetGoal.Burst && Down[c.To]==h.At))) {
                    for(int i=0;i<Count;i++) if(i!=c.To && Present(i,h.At)) spill|=1<<i;
                }
                if(c.Spill!=spill) return false;
            }
            return true;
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
        internal int Resolve(Frame s,DrawBag draw,Impact h,int to,int amount)
        {
            var n=s.Night;
            int live=InPlay;
            var contact=new StreetContact { By=-1,To=-1 };
            if(h.From<0) contact.By=Acting>=0 && (live&(1<<Acting))!=0 ? Acting:NightCatalog.PickBit(draw,live);
            int change=0;
            if(to<0) {
                int i=contact.To=contact.By>=0?contact.By:NightCatalog.PickBit(draw,live);
                if(h.Cause==Technique.Overtime) {
                    change=-s.Enemy;
                    for(int j=0;j<Count;j++) if(Life[j]>0) {
                        Life[j]=0; Down[j]=s.Now;
                    }
                } else {
                    int cap=n.UnitHP(i);
                    int after=Math.Max(0,Math.Min(cap,Life[i]+amount));
                    change=after-Life[i];
                    h.Overflow=Math.Max(0,Life[i]+amount-cap);
                    Life[i]=after;
                    if(after==0) Down[i]=s.Now;
                    if(change<0 && ((h.From>=0 && (h.Double || h.Partner>=0)) ||
                        (n.Goal==StreetGoal.Burst && after==0))) {
                        contact.Spill=live&~(1<<i);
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
        public StreetGoal Goal => Boss?StreetGoal.Boss:Round==0?StreetGoal.Sweep:Round==1?StreetGoal.Waves:
            (StreetGoal)((int)StreetGoal.Keys+Zone%3);
        public int Units => Boss?0:Round==0?3:Goal==StreetGoal.Rush?6:4;
        public int Front => Boss?0:Round==1?2:Units==4?4:3;
        // All six possible pairs of numbered key bearers occur in public setups.
        static readonly int[] Pairs={3,5,9,6,10,12};
        public int Marks => Goal==StreetGoal.Keys?Pairs[Setup%6]:0;
        public int Objective => Marks!=0?Marks:(1<<Units)-1;
        public bool StreetCleared => !Boss && (Pack.Gone&Objective)==Objective;
        public int UnitHP(int i)
        {
            int total=Health(Kits.Length);
            return total/Units+(i<total%Units?1:0);
        }
        public int UnitArt(int i) => Zone*4+((Round+i+(i>=3?1:0))%3);
        public static readonly string[] StreetNames={"골목 소탕","두 무리","열쇠 사냥","연속 난입","줄폭죽","보스"};
        public static readonly string[] Brief={
            "흩어진 세 마리를 모두 잡아!",
            "앞의 두 마리를 잡으면 한 무리가 더 와.",
            "열쇠를 든 둘을 잡으면 나머지는 도망가.",
            "잡은 자리에 새 적이 와. 여섯 마리를 잡아!",
            "한 마리를 잡을 때 다른 적도 피해 1을 받아.",
            ""
        };
        public string Mission => StreetNames[(int)Goal];
        public string Order => Brief[(int)Goal];
    }
}
