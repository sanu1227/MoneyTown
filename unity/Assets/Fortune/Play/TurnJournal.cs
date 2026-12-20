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
        internal int Unison { get; private set; }
        internal string Reply { get; private set; }
        // Keep the totals immediately after a hit so a later refill, a missed
        // network packet or a different turn cannot change that picture.
        readonly ContactHealth[] marks=new ContactHealth[Capacity];
        internal readonly struct ContactHealth
        {
            public readonly int TeamBefore,TeamAfter,FoeBefore,FoeAfter;
            public ContactHealth(int team,int foe,int own,int other)
            {
                TeamAfter=team; FoeAfter=foe;
                TeamBefore=team-own; FoeBefore=foe-other;
            }
        }
        bool pinned,selectable;
        internal bool Pinned {
            get => pinned;
            set {
                pinned=value;
                if(!value) BackToList();
            }
        }
        internal int Selected { get; private set; }=-1;
        internal int FocusSeat { get; private set; }=-1;

        // Names on these frames are actual actors, partners and recipients.
        // Don't infer a participant from a chain total or an intended target.
        internal bool Involves(int index,int seat)
        {
            if((uint)seat>=4 || (uint)index>=Count) return false;
            var h=contacts[index];
            return h!=null && (h.From==seat || h.Partner==seat || h.To==seat);
        }
        internal int SeatCount(int seat,int through=Capacity)
        {
            int total=0;
            for(int i=0;i<Count && i<=through;i++) if(Involves(i,seat)) total++;
            return total;
        }
        internal bool Focus(int seat)
        {
            if(!selectable || (uint)seat>=4) return false;
            if(FocusSeat==seat) { FocusSeat=-1; return true; }
            for(int i=0;i<Count;i++) if(Involves(i,seat)) {
                // If a partner is already in the picture, keep this same
                // instant when switching from one character to the other.
                if(!Involves(Selected,seat)) Selected=i;
                Pinned=true;
                FocusSeat=seat;
                return true;
            }
            return false;
        }
        internal bool NextSeat(int count,int delta)
        {
            if(!selectable || count<2 || count>4 || delta!=1 && delta!=-1) return false;
            int seat=FocusSeat>=0?FocusSeat:delta>0?-1:count;
            for(int i=0;i<count;i++) {
                seat=(seat+delta+count)%count;
                if(seat!=FocusSeat && Focus(seat)) return true;
            }
            return false;
        }
        internal bool Ready(Frame frame) => selectable && Known>0 && frame.Picking &&
            id==frame.Turn.Id-1 && key==frame.RoundKey;
        internal ContactHealth Health(int index) => marks[index];
        internal bool Select(int index)
        {
            if(!selectable || (uint)index>=Count || contacts[index]==null ||
                FocusSeat>=0 && !Involves(index,FocusSeat)) return false;
            Pinned=true;
            Selected=index;
            return true;
        }
        internal bool Move(int delta)
        {
            if((delta!=1 && delta!=-1) || !selectable || Known==0) return false;
            int index=Selected>=0?Selected:delta==1?-1:Count;
            for(int i=0;i<Count;i++) {
                index=(index+delta+Count)%Count;
                if(Select(index)) return true;
            }
            return false;
        }
        internal void BackToList() { Selected=FocusSeat=-1; }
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
            selectable=false;
            id=key=-1;
            Unison=Ticket=Count=Known=0;
            Reply=null;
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
            selectable=t.Picking;
            if(!selectable) {
                Pinned=false;
                Unison=TurnBanter.Together(t);
                Reply=null;
            }
            if(t.Stub>0) Ticket=t.Stub;
            if((uint)total>Capacity) return;
            if(Count!=total) Append(frame,total);
            if(selectable && Unison!=0 && Reply==null)
                Reply=TurnBanter.Result(this,Unison);
        }

        void Append(Frame frame,int total)
        {
            bool street=frame.Night!=null && !frame.Night.Boss;
            int start=frame.Hits.Count-total;
            // A single room update can include several new hits. Undo
            // only this fresh suffix, never a gap before the first known hit.
            int team=frame.Team,foe=frame.Enemy;
            for(int i=total-1;i>=Math.Max(Count,-start);i--) {
                int index=i+start;
                var hit=contacts[i]=frame.Hits[index];
                if(street) trail[i]=frame.Night.Pack.Trail[index];
                var m=marks[i]=new ContactHealth(team,foe,HitBeat.TeamDelta(frame,hit),hit.To<0?hit.Delta:0);
                team=m.TeamBefore; foe=m.FoeBefore;
                Known++;
            }
            Count=total;
        }
    }
}
