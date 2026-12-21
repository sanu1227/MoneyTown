using System;

namespace Sillyeok
{
    // Keep the recorded order stable. The five shelves control only browsing.
    internal enum Reel {
        Rare,Rides,Black,Gold,Stunts,Mix,Signals,Parcels,Roads,Clauses,Bands,Tape,Visitors,Habits,Recipes,Masks,Ribbons,Transfers,Tandems,Bonuses,Rescues,Drinks,Charms,Dodges,Cups,Kicks,Tunes
    }

    internal sealed class SceneRack
    {
        internal sealed class Entry
        {
            public readonly string Id,Title,Key;
            public readonly int Start, Pages;
            public int End { get; internal set; }
            public int Section { get; internal set; }
            public Reel Next { get; internal set; }
            public int Count => End-Start;
            public int PerPage => Count/Pages;
            public int Page(int index) => (index-Start)/PerPage;
            public int Headers(int index) => Start==TurnSample.TuneStart?5+(index-Start<TurnSample.Showcase?11:8):
                Start==TurnSample.MaskStart?MaskTicket.Groups+MaskTicket.PerGroup:Pages>1?Pages:0;
            public int Focus(int index) => Headers(index)+(index-Start)%PerPage;
            public Entry(string id,string title,string key,int first,int pages=1) {
                Id="turnFilm"+id; Title=title; Key=key; Start=first; Pages=pages;
            }
        }
        static readonly Entry[] items={
            new Entry("Rare","기본 사건","",0),
            new Entry("Rides","구역 장치","",TurnTable.Rare,6),
            new Entry("Black","검은 표","B",TurnSample.BlackStart),
            new Entry("Gold","금박","G",TurnSample.GoldStart),
            new Entry("Stunts","돌발 탑승","F7",TurnSample.Count,6),
            new Entry("Mix","짝짝이","F8",TurnSample.MixStart,4),
            new Entry("Signals","방송 사고","F9",TurnSample.SignalStart),
            new Entry("Cases","인계품","F10",TurnSample.CarryStart,5),
            new Entry("Roads","긴급 출동","H",TurnSample.RoadStart,6),
            new Entry("Clauses","약관","Y",TurnSample.ClauseStart),
            new Entry("Bands","완장","F4",TurnSample.BandStart),
            new Entry("Tape","개조","T",TurnSample.TapeStart,4),
            new Entry("Visitors","손님 난입","U",TurnSample.VisitorStart,6),
            new Entry("Habits","직업병","K",TurnSample.HabitStart,6),
            new Entry("Recipes","비밀 메뉴","L",TurnSample.MenuStart,9),
            new Entry("Masks","탈 대타","O",TurnSample.MaskStart,MaskTicket.Suits),
            new Entry("Ribbons","선물 리본","P",TurnSample.RibbonStart,NightCatalog.Families+1),
            new Entry("Transfers","환승","V",TurnSample.TransferStart),
            new Entry("Tandems","콤비","J",TurnSample.TandemStart,6),
            new Entry("Bonuses","사은품","D",TurnSample.BonusStart,7),
            new Entry("Rescues","수습반","X",TurnSample.RescueStart,3),
            new Entry("Drinks","리필 사고","I",TurnSample.DrinkStart,3),
            new Entry("Charms","보스 키링","Q",TurnSample.CharmStart,4),
            new Entry("Dodges","야간 피구","Z",TurnSample.DodgeStart,9),
            new Entry("Cups","컵 발동","C",TurnSample.CupStart,8),
            new Entry("Kicks","퇴근 슛","E",TurnSample.KickStart,10),
            new Entry("Tunes","야매 수리","F",TurnSample.TuneStart,TurnSample.TuneTotal/8)
        };
        public static readonly string[] Titles={"추첨표","돌발 사건","구역","빌드","동료"};
        public static readonly Reel[][] Groups={
            new[]{Reel.Rare,Reel.Black,Reel.Gold},
            new[]{Reel.Visitors,Reel.Masks,Reel.Signals,Reel.Clauses,Reel.Kicks},
            new[]{Reel.Rides,Reel.Stunts,Reel.Roads,Reel.Bands,Reel.Charms},
            new[]{Reel.Tape,Reel.Mix,Reel.Drinks,Reel.Cups,Reel.Bonuses,Reel.Habits,Reel.Recipes},
            new[]{Reel.Parcels,Reel.Transfers,Reel.Ribbons,Reel.Rescues,Reel.Tandems,Reel.Dodges,Reel.Tunes}
        };
        public static readonly int[] Totals=new int[Groups.Length];
        static SceneRack()
        {
            for(int i=0;i<items.Length;i++) items[i].End=i+1<items.Length?items[i+1].Start:TurnSample.Total;
            for(int j=0;j<Groups.Length;j++) {
                var group=Groups[j];
                for(int i=0;i<group.Length;i++) {
                    var entry=Get(group[i]);
                    entry.Section=j;
                    entry.Next=i+1<group.Length?group[i+1]:Groups[(j+1)%Groups.Length][0];
                    Totals[j]+=entry.Count;
                }
            }
        }
        public static Entry Get(Reel reel) => items[(int)reel];
        public static Reel At(int index)
        {
            if((uint)index>=TurnSample.Total) throw new ArgumentOutOfRangeException(nameof(index));
            for(int i=items.Length-1;i>0;i--) if(index>=items[i].Start) return (Reel)i;
            return Reel.Rare;
        }
        public static bool Lookup(string id,out Reel result)
        {
            for(int i=0;i<items.Length;i++) if(id==items[i].Id) { result=(Reel)i; return true; }
            result=Reel.Rare;
            return false;
        }

        // Rewatching, opening a stamp, leaving and coming back never consume a
        // second copy. This deck has its own stream and no writes to the book.
        readonly DrawBag rng;
        readonly int[] pool=new int[TurnSample.Total];
        public int Remaining { get; private set; }
        int last=-1;
        public SceneRack(uint seed) { rng=new DrawBag(seed); Refill(); }
        void Refill()
        {
            for(int i=0;i<pool.Length;i++) pool[i]=i;
            Remaining=pool.Length;
        }
        void Take(int pos)
        {
            last=pool[pos]; pool[pos]=pool[--Remaining];
        }
        public void Open(int index)
        {
            if((uint)index>=pool.Length) throw new ArgumentOutOfRangeException(nameof(index));
            last=index;
            int pos=Array.IndexOf(pool,index,0,Remaining);
            if(pos>=0) Take(pos);
        }
        public int Draw()
        {
            if(Remaining==0) {
                Refill();
                int pos=rng.Pick(Remaining-1);
                Take(pos<last?pos:pos+1);
            } else Take(rng.Pick(Remaining));
            return last;
        }
    }
}
