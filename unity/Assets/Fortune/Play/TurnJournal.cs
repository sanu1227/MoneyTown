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
        // A machine impact has no combat Partner (it must never start a second
        // duet). The matched receipt identifies the technician for photos.
        // There can be only one repair in the whole boss fight.
        int repaired=-1,technician=-1;
        internal int PartnerAt(int index) => (uint)index>=Count || contacts[index]==null?-1:
            repaired==index?technician:contacts[index].Partner;
        internal int Unison { get; private set; }
        internal string Reply { get; private set; }
        // Keep the totals immediately after a hit so a later refill, a missed
        // network packet or a different turn cannot change that picture.
        readonly ContactHealth[] marks=new ContactHealth[Capacity];
        readonly int[] charge=new int[Capacity];
        internal int ChargeAfter(int index) =>
            (uint)index<Count && contacts[index]!=null?charge[index]:-1;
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
        // Filtering by the owner of a scheduled action is distinct from
        // filtering by everyone a person helped, hit or was hit by.
        internal int ChainOwner { get; private set; }=-2;
        internal int ChainFirst { get; private set; }=-1;
        internal int ChainCount { get; private set; }
        internal bool ChainOnly => ChainCount>0;
        // A photo can outlive its lineup on reconnect. A known single
        // contact is still safe, but never stitch neighbours across a gap.
        internal int PlaybackSpan(Frame frame,out int first)
        {
            first=Selected;
            if(!Pinned || !Ready(frame) || (uint)first>=Count || contacts[first]==null) return 0;
            int owner=OwnerOf(frame,first);
            if(owner< -1) return 1;
            int size=frame.Turn.Hits[owner+1];
            first-=contacts[first].Order;
            return size;
        }

        internal bool OpenChain(Frame frame,int owner)
        {
            if(!HasLineup(frame) || owner< -1 || owner>=frame.Count) return false;
            int hits=frame.Turn.Hits[owner+1],first=StartOf(frame,owner,hits);
            if(first<0) return false;
            FocusSeat=-1;
            ChainOwner=owner;
            ChainFirst=first;
            ChainCount=hits;
            return Select(first);
        }
        internal bool ClearFilter()
        {
            if(!ChainOnly && FocusSeat<0) return false;
            ChainOwner=-2;
            ChainFirst=FocusSeat=-1;
            ChainCount=0;
            return true;
        }
        internal bool InFilter(int index) => ChainOnly?
            index>=ChainFirst && index<ChainFirst+ChainCount:FocusSeat<0 || Involves(index,FocusSeat);

        internal bool Shares { get; private set; }
        internal void ShowShares()
        {
            BackToList();
            Pinned=Shares=true;
        }

        // Names on these frames are actual actors, partners and recipients.
        // Don't infer a participant from a chain total or an intended target.
        internal bool Involves(int index,int seat)
        {
            if((uint)seat>=4 || (uint)index>=Count) return false;
            var h=contacts[index];
            return h!=null && (h.From==seat || PartnerAt(index)==seat || h.To==seat);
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
            if(FocusSeat==seat) return ClearFilter();
            for(int i=0;i<Count;i++) if(Involves(i,seat)) {
                // If a partner is already in the picture, keep this same
                // instant when switching from one character to the other.
                if(!Involves(Selected,seat)) Selected=i;
                Pinned=true;
                Shares=false;
                ClearFilter();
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

        // Split a complete seat by direction, in the order the two signs first
        // appeared. The room's net is authoritative even after a late rejoin.
        internal (int First,int Second) SplitChange(int start,int hits,bool enemy,int net)
        {
            if(start<0 || hits<1 || start+hits>Count) return default;
            int first=0,gain=0,loss=0;
            void Add(int delta)
            {
                if(first==0) first=delta;
                if(delta>0) gain+=delta;
                else loss+=delta;
            }
            for(int i=start;i<start+hits;i++) {
                var h=contacts[i];
                if(h==null) return default;
                var hp=marks[i];
                if(enemy) Add(hp.FoeAfter-hp.FoeBefore);
                else {
                    // An advance comes before impact, a foreman's adjustment after it.
                    int direct=h.To<0?0:h.Delta;
                    Add(h.Aid);
                    Add(direct);
                    Add(hp.TeamAfter-hp.TeamBefore-h.Aid-direct);
                }
            }
            if(gain==0 || loss==0 || gain+loss!=net) return default;
            return first<0?(loss,gain):(gain,loss);
        }

        // A single true incident, never a prediction. Only compare complete
        // turns: on rejoin a missing first impact might be the best one.
        internal int Highlight(Frame frame)
        {
            if(!Ready(frame) || Count!=Known) return -1;
            int best=-1,rank=0;
            for(int i=0;i<Count;i++) {
                var h=contacts[i];
                if(h.From<0 || h.Delta==0 || h.Aid!=0) continue;
                var hp=marks[i];
                bool pair=PartnerAt(i)>=0;
                // Mixed receipts (e.g. a foreman adjustment) need the full
                // photo to explain. Don't imply a single team HP change.
                if(hp.TeamAfter-hp.TeamBefore!=(h.To<0?0:h.Delta)) continue;
                bool save=h.To>=0 && h.Delta>0 && hp.TeamBefore<=frame.MaxTeam/5 &&
                    hp.TeamAfter>frame.MaxTeam/5;
                // Four is already a heavy strike in the arena, but is very
                // common over a full turn. Reserve this one line for a rescue,
                // a big mistake, or a truly large combined or chained hit.
                int amount=Math.Abs(h.Delta);
                int priority=0;
                if(save) priority=5;
                else if(h.Blunder && (pair || h.To<0) && amount>=6) priority=4;
                else if(pair && amount>=10) priority=3;
                else if(h.Blunder && amount>=8) priority=2;
                else if((h.Double || h.Order>=2) && h.Delta<=-8) priority=1;
                if(priority==0 || priority<rank ||
                    priority==rank && Math.Abs(h.Delta)<=Math.Abs(contacts[best].Delta)) continue;
                rank=priority;
                best=i;
            }
            return best;
        }
        internal bool Select(int index)
        {
            if(!selectable || (uint)index>=Count || contacts[index]==null ||
                !InFilter(index)) return false;
            Pinned=true;
            Shares=false;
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
        internal void BackToList() { ClearFilter(); Selected=-1; Shares=false; }
        internal int Count { get; private set; }
        internal int Known { get; private set; }
        internal int Ticket { get; private set; }
        internal int QuickRule { get; private set; }=-1;
        internal int ActionColumn(int index)
        {
            if(QuickRule<0 || (uint)index>=Count || contacts[index]==null) return -1;
            var hit=contacts[index];
            return RoundReceipt.Column(hit,hit.Delta>=0);
        }

        // Each seat draws at most once per turn. Undo the single removal
        // from the raw bag, not Hand (which refills a spent bag immediately).
        // Even a late viewer can do this for a surviving photo. An ultimate
        // takes priority over that bag and leaves every ordinary card intact.
        internal int DrawOptions(Frame frame,int index)
        {
            if(!Ready(frame) || (uint)index>=Count) return 0;
            return OriginalOffer(frame,contacts[index]);
        }

        // The live strip and the photo must reconstruct the same offer.
        // The caller controls when a hit is public.
        internal static int OriginalOffer(Frame frame,Impact hit)
        {
            if(frame.Night==null || hit==null || hit.Drawn<=0 || hit.Order!=0 || (uint)hit.From>=frame.Count) return 0;
            var kit=frame.Night.Kits[hit.From];
            int code=hit.Drawn-1;
            if(!kit.HasPlayed(code,frame.Night.Boss,hit.Double)) return 0;
            if(code==kit.Items[10]) return 1;
            int slot=NightRecipe.Is(code)?3:code>=NightCatalog.FormBase?kit.FormSlot:kit.Slot(code);
            if(slot<1 || slot>3 || (kit.Bag&(1<<slot))!=0) return 0;
            return 1+NightCatalog.Bits(kit.Bag);
        }

        internal Impact this[int i] => contacts[i];
        internal StreetContact StreetAt(int i) => trail[i];

        // A lane can be reused within the turn. Follow the toy's identity and
        // undo only later hits. A nearby splash always takes exactly one HP.
        internal bool UnitHealth(Frame frame,int index,out int before,out int after)
        {
            before=after=0;
            var n=frame.Night;
            if(n==null || n.Boss || !Ready(frame) || (uint)index>=Count) return false;
            var h=contacts[index];
            int target=trail[index].To;
            if(h==null || h.To>=0 || h.Cause==Technique.Overtime || (uint)target>=n.Units) return false;
            int life=n.Pack.Life[target];
            for(int j=Count-1;j>index;j--) {
                var next=contacts[j];
                if(next==null || next.Cause==Technique.Overtime) return false;
                if(next.To>=0) continue;
                var other=trail[j];
                if(other.To==target) life-=other.MainChange(next.Delta);
                else if((other.Spill&(1<<target))!=0) life++;
            }
            int prior=life-trail[index].MainChange(h.Delta),cap=n.UnitHP(target);
            if(prior<1 || prior>cap || life<0 || life>cap) return false;
            before=prior;
            after=life;
            return true;
        }

        readonly string[] dartPaths=new string[Capacity];
        int dartScore=-1;

        // Reaching an endpoint exactly is not another bounce. Leave the
        // official score intact even for a hit that crosses several rails.
        internal static string DartPath(int before,int bends,int after) =>
            before+(bends==1?" → 7 → ":bends==2?" → 7 → 0 → ":" → ")+after+"점";

        // A reconnect can start halfway through a game. A bounce is not
        // reversible: both 0+4 and 6+4 stop at 4. Show a route only if all
        // possible histories agree on its starting score. At most 7 x 12
        // steps per missing starting score.
        static int DartStart(Frame frame,int index)
        {
            var n=frame.Night;
            int last=frame.Hits.Count-1;
            if(index==last) return n.SignBefore;
            int choices=frame.Hits.Count==12?NightBooth.Bullseye:1;
            int agreed=-1;
            for(int start=0;start<choices;start++) {
                int score=start,before=-1;
                for(int i=0;i<last && score!=NightBooth.Bullseye;i++) {
                    if(i==index) before=score;
                    var h=frame.Hits[i];
                    score=n.NextBoothScore(score,n.Pack.Trail[i],h.Delta,h.At);
                }
                if(score!=n.SignBefore) continue;
                if(agreed>=0 && agreed!=before) return -1;
                agreed=before;
            }
            return agreed;
        }

        void AppendDarts(Frame frame,int total,int start)
        {
            var n=frame.Night;
            if(Count+start<0) dartScore=-1;
            for(int i=Math.Max(Count,-start);i<total;i++) {
                int before=dartScore>=0?dartScore:DartStart(frame,i+start);
                if(before<0) continue;
                var h=contacts[i];
                dartScore=n.NextBoothScore(before,trail[i],h.Delta,h.At);
                if(trail[i].To<0 || h.Delta>=0) continue;
                int bends=(before-h.Delta-1)/NightBooth.Bullseye;
                if(bends>0) dartPaths[i]=bends<=2?DartPath(before,bends,dartScore).Replace(" ",""):
                    bends+"번 반사 · "+dartScore+"점";
            }
            dartScore=n.SignScore;
        }

        // Find the actual blow, including splash, never the current room count.
        // A player who missed the contact must not see it on a later photo.
        internal string StreetMoment(Frame frame,int index)
        {
            var n=frame.Night;
            if(n==null || !Ready(frame) || (uint)index>=Count) return null;
            if(n.Goal==StreetGoal.Darts) return dartPaths[index];
            if(n.Goal!=StreetGoal.Keys && n.Goal!=StreetGoal.Waves) return null;
            var h=contacts[index];
            var mark=trail[index];
            if(h==null || h.To>=0 || h.Delta>=0 || h.Cause==Technique.Overtime ||
                (uint)mark.To>=n.Units) return null;
            int struck=(1<<mark.To)|mark.Spill;
            bool keys=n.Goal==StreetGoal.Keys;
            if(!keys && n.Pack.Joined[2]!=h.At) return null;
            int targets=struck & (keys?n.Marks:3);
            for(int i=0;i<n.Units;i++)
                if((targets&(1<<i))!=0 && n.Pack.Down[i]==h.At)
                    return keys?"열쇠 획득":"둘째 무리 등장";
            return null;
        }

        // Relate only neighbouring contacts we actually received. The same
        // starter can employ a second actor, and two enemies both use seat -1.
        internal bool Follows(int index)
        {
            if(index<=0 || index>=Count) return false;
            var a=contacts[index-1];
            var b=contacts[index];
            return a!=null && b!=null && a.Root==b.Root && a.Order+1==b.Order;
        }
        internal bool SameSender(int index)
        {
            if(!Follows(index) || PartnerAt(index-1)!=PartnerAt(index)) return false;
            var seat=contacts[index].From;
            return contacts[index-1].From==seat && (seat>=0 || trail[index-1].By==trail[index].By);
        }

        internal readonly struct Sequence
        {
            internal readonly int First,Last,Team,Foe,Owner;
            internal Sequence(TurnJournal book,Frame frame,int index)
            {
                int first=index,last=index;
                while(book.Follows(first)) first--;
                while(book.Follows(last+1)) last++;
                First=first; Last=last;
                Owner=book.OwnerOf(frame,index);
                Team=book.marks[last].TeamAfter-book.marks[first].TeamBefore;
                Foe=book.marks[last].FoeAfter-book.marks[first].FoeBefore;
            }
            internal bool Has(int index) => index>=First && index<=Last;
        }

        // Missing pictures carry no names, but both ends of the gap are
        // known. The room's seat totals exclude the ticket effect, so the
        // first contact starts AFTER the ticket changed health.
        internal bool Gap(Frame frame,int index,out int through,out ContactHealth health)
        {
            through=index;
            health=default;
            if(!Ready(frame) || (uint)index>=Count || contacts[index]!=null ||
                index>0 && contacts[index-1]==null) return false;
            while(through+1<Count && contacts[through+1]==null) through++;
            int before,foe;
            if(index==0) {
                before=frame.Team;
                foe=frame.Enemy;
                for(int seat=0;seat<=frame.Count;seat++) {
                    before-=frame.Turn.Team[seat];
                    foe-=frame.Turn.Foe[seat];
                }
            } else {
                before=marks[index-1].TeamAfter;
                foe=marks[index-1].FoeAfter;
            }
            int end=through+1==Count?frame.Team:marks[through+1].TeamBefore;
            int enemy=through+1==Count?frame.Enemy:marks[through+1].FoeBefore;
            health=new ContactHealth(end,enemy,end-before,enemy-foe);
            return true;
        }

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

        // A hostile move can be delivered by a friend. The shuffled order,
        // not the first hit's actor, owns the chain and its net HP totals.
        // When the next hand opens, the network has already shuffled again.
        int orderSize;
        readonly int[] order=new int[5];
        internal bool HasLineup(Frame frame) => Ready(frame) && orderSize==frame.Count+1;
        internal int SeatAt(int position) => order[position];

        // On rejoin we can still display the server totals for each actor.
        // Without the previous order we cannot match them to individual hits.
        internal int OwnerOf(Frame frame,int index)
        {
            if(!HasLineup(frame) || (uint)index>=Count || contacts[index]==null) return -2;
            int start=0;
            for(int i=0;i<orderSize;i++) {
                int owner=order[i],hits=frame.Turn.Hits[owner+1];
                if(index<start+hits) return StartOf(frame,owner,hits)==start?owner:-2;
                start+=hits;
            }
            return -2;
        }
        internal int StartOf(Frame frame,int seat,int visible)
        {
            var t=frame.Turn;
            if(t==null || seat< -1 || seat>=frame.Count || orderSize!=frame.Count+1 ||
                key!=frame.RoundKey || id!=(t.Picking?t.Id-1:t.Id) ||
                visible<1 || visible>4 || visible>t.Hits[seat+1]) return -1;
            int start=0;
            for(int i=0;i<orderSize;i++) {
                int owner=order[i];
                if(owner!=seat) { start+=t.Hits[owner+1]; continue; }
                if(start+visible>Count) return -1;
                for(int j=0;j<visible;j++) {
                    var h=contacts[start+j];
                    if(h==null || h.Order!=j || h.Root!=contacts[start].Root) return -1;
                }
                return start;
            }
            return -1;
        }

        internal void Reset()
        {
            if(id<0) return;
            Pinned=false;
            selectable=false;
            id=key=repaired=technician=QuickRule=-1;
            orderSize=Unison=Ticket=Count=Known=0;
            Reply=null;
            Array.Clear(contacts,0,Capacity);
            Array.Clear(trail,0,Capacity);
            if(dartScore>=0) Array.Clear(dartPaths,0,Capacity);
            dartScore=-1;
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
            if(orderSize==0 && (t.Step==TurnStep.Acting || t.Step==TurnStep.Landing)) {
                orderSize=t.Order.Length;
                Array.Copy(t.Order,order,orderSize);
            }
            if(t.Stub>0) {
                Ticket=t.Stub;
                // The next pick has no previous ticket. A player rejoining
                // at that point can see the hits but cannot infer their odds.
                if(HitBeat.UsesTeamTable(frame)) QuickRule=frame.Rule;
            }
            if((uint)total>Capacity) return;
            if(total==0 && frame.Night?.Goal==StreetGoal.Darts) dartScore=frame.Night.SignScore;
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
            int team=frame.Team,foe=frame.Enemy,power=frame.Charge;
            for(int i=total-1;i>=Math.Max(Count,-start);i--) {
                int index=i+start;
                var hit=contacts[i]=frame.Hits[index];
                // A later duet may already have spent the entire meter.
                charge[i]=power;
                power=hit.ChargeBefore;
                if(street) trail[i]=frame.Night.Pack.Trail[index];
                else if(NightTune.Is(hit.Source-1)) {
                    int mate=HitBeat.PartnerOf(frame,hit);
                    if(mate>=0) { repaired=i; technician=mate; }
                }
                var m=marks[i]=new ContactHealth(team,foe,HitBeat.TeamDelta(frame,hit),hit.To<0?hit.Delta:0);
                team=m.TeamBefore; foe=m.FoeBefore;
                Known++;
            }
            if(street && frame.Night.Goal==StreetGoal.Darts) AppendDarts(frame,total,start);
            Count=total;
        }
    }
}
