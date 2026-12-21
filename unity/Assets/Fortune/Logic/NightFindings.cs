using System;
using H=Sillyeok.NightHabit;
using R=Sillyeok.NightRecipe;
using T=Sillyeok.NightTape;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // These are local discoveries. Only the current run's signed visitor list
    // crosses the wire, never a player name, profile or title.
    [Serializable]
    public sealed partial class NightFindings
    {
        public int Visitors,Self,Peers,Ordinary,Reversed,Burst;
        public int[] SelfTape,PeerTape;
        public int[] SelfMenus,PeerMenus;
        public const int MenuPageSize=6, MenuPages=R.Count/MenuPageSize;
        public static NightFindings Blank()
        {
            var d=new NightFindings { SelfTape=new int[4],PeerTape=new int[4] };
            d.ResetMenus(); d.ResetSouvenirs(); d.ResetCrew();
            return d;
        }
        internal void ResetMenus()
        {
            SelfMenus=new int[MenuPages]; PeerMenus=new int[MenuPages];
        }
        public const int Original=T.Clips+VisitorTicket.Count+H.Count, Total=Original+R.Count+MaskTicket.Suits+NightRibbon.Count+
            NightTandem.Count+NightBonus.Count+NightRescue.Count/4+NightFizz.Count+NightCharm.Count+NightDodge.Count+
            NightKick.Count+NightTune.Count/4;
        public int MenuCount => Sum(SelfMenus,PeerMenus);
        public int Matched => Sum(SelfMenus)+Sum(PeerMenus)-MenuCount;
        public int Orders(int page) => C.Bits(SelfMenus[page]|PeerMenus[page]);
        public bool Ordered(int id,bool self) => (uint)id<R.Count &&
            (((self?SelfMenus:PeerMenus)[id/MenuPageSize]>>(id%MenuPageSize))&1)!=0;
        public int GuestCount => C.Bits(Visitors);
        public int HabitCount => C.Bits(Self|Peers);
        public int Endings => (Ordinary!=0?1:0)+(Reversed!=0?1:0)+(Burst!=0?1:0);
        public int OriginalCount => TapeCount+GuestCount+HabitCount;
        public int Count => OriginalCount+MenuCount+CostumeCount+RibbonCount+CrewTotal+ExtraTotal+LateTotal;
        public int Tapes(int page) => SelfTape[page]|PeerTape[page];
        public int TapeCount => Sum(SelfTape,PeerTape);
        public int JackpotCount {
            get {
                int count=0;
                for(int i=0;i<4;i++) count+=C.Bits(Tapes(i)&((1<<6)|(1<<9)));
                return count;
            }
        }
        public int People {
            get {
                int guests=0;
                for(int i=0;i<VisitorTicket.Guests;i++) if(((Visitors>>(4*i))&15)!=0) guests++;
                return guests;
            }
        }
        public int LastCases => C.Bits(Visitors&0x888888);
        public int MineCount => Sum(SelfTape);
        public static int Sum(int[] a,int[] b=null)
        {
            int count=0;
            for(int i=0;i<a.Length;i++) count+=C.Bits(a[i]|(b==null?0:b[i]));
            return count;
        }
        public bool Taped(int clip,bool self) => ((self?SelfTape:PeerTape)[clip/10]&(1<<(clip%10)))!=0;
        public bool Saw(int kind,int id) => kind>=CrewMemory.Pair?Crew(kind,id).Seen:kind==0?Taped(id,true)||Taped(id,false):
            kind==4?HasSuit(id):kind==5?HasRibbon(id):
            kind==3?Ordered(id,true)||Ordered(id,false):(((kind==1?Visitors:Self|Peers)>>id)&1)!=0;

        internal bool Valid(int shifts,int completed)
        {
            if(!SouvenirsValid(shifts,completed) || !CrewValid(shifts,completed) ||
                SelfTape?.Length!=4 || PeerTape?.Length!=4 ||
                SelfMenus?.Length!=MenuPages || PeerMenus?.Length!=MenuPages ||
                (uint)Visitors>=(1<<VisitorTicket.Count) || (uint)(Self|Peers)>=(1<<H.Count) ||
                (Ordinary|Reversed|Burst)!=(Self|Peers) || shifts<5 && (Reversed|Burst)!=0 ||
                shifts==0 && Visitors!=0) return false;
            for(int i=0;i<4;i++) if((uint)Tapes(i)>=1024) return false;
            // One recipe per employee per run, first possible at the second boss.
            for(int i=0;i<MenuPages;i++) if((uint)(SelfMenus[i]|PeerMenus[i])>=1<<MenuPageSize) return false;
            if(Sum(SelfMenus)>shifts/2 || Sum(PeerMenus)>3*(shifts/2)) return false;
            // A receipt is one leg. One employee can mark a single tape
            // outcome and a single habit per leg, whether or not the team won.
            return MineCount<=shifts && Sum(PeerTape)<=3*shifts &&
                C.Bits(Self)<=shifts && C.Bits(Peers)<=3*shifts &&
                C.Bits(Ordinary)+C.Bits(Reversed)+C.Bits(Burst)<=4*shifts;
        }

        internal void Record(Frame s,int seat,int paid)
        {
            var n=s.Night;
            CollectSouvenirs(s,seat);
            RecordCrew(s,seat,paid);
            // A 0.29/0.30 relay has no signed copy. Its mask is exact on the
            // boss receipt, and the next receipt catches up after a reconnect.
            if(n.Visitors) Visitors|=n.Settled>n.Leg?s.Turn.VisitorMask:n.PaidVisitors;
            // Older relays do not send PaidMenus. Use the current flags only
            // on a boss receipt. A reconnect may already show unpaid orders.
            int menus=n.Settled>n.Leg?n.FiredMenus:n.PaidMenus;
            for(int i=0;i<n.Kits.Length;i++) {
                var k=n.Kits[i];
                if(n.Recipes && (menus&(1<<i))!=0) {
                    int order=R.Id(k);
                    (i==seat?SelfMenus:PeerMenus)[order/MenuPageSize]|=1<<(order%MenuPageSize);
                }
                for(int leg=paid;leg<n.Settled;leg++) {
                    int tape=T.Entry(k,leg);
                    if(n.Taped && tape!=0) {
                        int id=T.Clip(T.Recipe(k,T.Slot(tape)),T.Outcome(tape));
                        (i==seat?SelfTape:PeerTape)[id/10]|=1<<(id%10);
                    }
                    int mark=k.Habit.Mark(leg);
                    if(!n.Habits || mark==0) continue;
                    int bit=1<<(H.Code(i,k)-H.Start);
                    if(i==seat) Self|=bit;
                    else Peers|=bit;
                    if(mark==H.Plain+1) Ordinary|=bit;
                    else if(mark==H.Flip+1) Reversed|=bit;
                    else Burst|=bit;
                }
            }
        }
    }
}
