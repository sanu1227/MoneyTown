using System;

namespace Sillyeok
{
    // A turn can have five starters and up to four contacts per starter.
    // The room carries only the newest twelve contacts. Retain the contacts
    // already received locally, without extending the room or the save format.
    internal sealed class TurnJournal
    {
        const int Capacity=5*4;
        readonly Impact[] contacts=new Impact[Capacity];
        readonly StreetContact[] trail=new StreetContact[Capacity];
        int id=-1,key=-1;
        internal bool Pinned;
        internal int Count { get; private set; }
        internal int Known { get; private set; }
        internal int Ticket { get; private set; }
        internal Impact this[int i] => contacts[i];
        internal StreetContact StreetAt(int i) => trail[i];

        // Prefer keeping a chain together over moving one entry across the
        // fold. Both columns must leave the ticket tray unobstructed.
        internal int ColumnBreak()
        {
            if(Count<=10) return Count;
            int cut=(Count+1)/2,best=5;
            for(int i=10;i>=Count-10;i--) {
                int gap=Math.Abs(2*i-Count);
                if(gap>=best || contacts[i]==null || contacts[i].Order!=0) continue;
                cut=i;
                best=gap;
            }
            return cut;
        }

        internal void Reset()
        {
            if(id<0) return;
            Pinned=false;
            id=key=-1;
            Ticket=Count=Known=0;
            Array.Clear(contacts,0,Capacity);
            Array.Clear(trail,0,Capacity);
        }

        internal void Observe(Frame frame)
        {
            var t=frame.Turn;
            if(t==null || frame.Phase!=Phase.Fight || t.Number==0 || t.Picking && t.Number==1) {
                Reset();
                return;
            }
            // Gathering shuffles the order and resets the stub, but the
            // completed scores survive until the next draw starts spinning.
            int current=t.Picking?t.Id-1:t.Id;
            int total=0;
            foreach(int hits in t.Hits) total+=hits;
            if(id!=current || key!=frame.RoundKey || total<Count) Reset();
            id=current;
            key=frame.RoundKey;
            if(t.Stub>0) Ticket=t.Stub;
            if(Count==total || (uint)total>Capacity) return;

            bool street=frame.Night!=null && !frame.Night.Boss;
            int start=frame.Hits.Count-total;
            for(int i=Math.Max(Count,-start);i<total;i++) {
                int index=i+start;
                contacts[i]=frame.Hits[index];
                if(street) trail[i]=frame.Night.Pack.Trail[index];
                Known++;
            }
            Count=total;
        }
    }
}
