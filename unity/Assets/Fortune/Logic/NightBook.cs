using System;

namespace Sillyeok
{
    [Serializable]
    public sealed class NightPhoto
    {
        public int Hero, Friend, Part, Stage, Target, Delta;
        public bool Valid() => (uint)Hero<4 && (uint)Friend<4 && Hero!=Friend &&
            NightCatalog.Fits(11,Part) && Stage>=100 && Stage<120 && Target>=-2 && Target<4 &&
            Delta>=-80 && Delta<=80;
    }

    [Serializable]
    public sealed class NightReceipt
    {
        public string Run;
        public int Legs;
    }

    // Independent local collection. A receipt contains an opaque run identity
    // and the settled leg count, never an invitation, name or reconnect ticket.
    [Serializable]
    public sealed class NightBook
    {
        public const int Schema=9, MaxReceipts=48, WallSize=8;
        public static readonly int[] Deliveries={6,18,30,48};
        public static readonly string[] Endings={"첫차까지 밤샘","집 앞까지 한 번에","새벽 바다를 건너","한 바퀴 더 돌고",
            "구름 위 퇴근길","활주로의 아침","까랑의 특별 배웅"};
        public int Version, Shifts, Completed, Escaped, Shelf, Pairs, Triples, Forms, Badges, EndingMask, Pin;
        public int[] Owned, Used, Visits, Wins, MedalStage;
        public NightReceipt[] History;
        public NightPhoto[] Wall;
        public NightStamps Stamps;
        public static NightBook Blank()
        {
            return new NightBook {
                Version=Schema,Stamps=NightStamps.Blank(),Shelf=1,Owned=new int[16],Used=new int[16],Visits=new int[30],
                Wins=new int[30],MedalStage=new int[16],History=Array.Empty<NightReceipt>(),Wall=Array.Empty<NightPhoto>()
            };
        }
        public bool Has(int code) => (Owned[code/14]&(1<<(code%14)))!=0;
        public bool Triggered(int code) => (Used[code/14]&(1<<(code%14)))!=0;
        public bool Visited(int enemy) => (Visits[enemy/4]&(1<<(enemy%4)))!=0;
        public bool Defeated(int enemy) => (Wins[enemy/4]&(1<<(enemy%4)))!=0;
        public int Found => Total(Owned);
        public int Activated => Total(Used);
        public int Met => Total(Visits);
        public int Bosses {
            get { int total=0; foreach(int page in Visits) if((page&8)!=0) total++; return total; }
        }
        public int NextGoal {
            get { foreach(int point in Deliveries) if(Shifts<point) return point; return Shifts<72?72:0; }
        }
        static int Total(int[] pages)
        {
            int count=0;
            foreach(int value in pages) count+=NightCatalog.Bits(value);
            return count;
        }
        public int Paid(string id)
        {
            foreach(var h in History) if(h.Run==id) return h.Legs;
            return 0;
        }
        internal NightBook StorageCopy()
        {
            var copy=(NightBook)MemberwiseClone();
            copy.Stamps=Stamps.StorageCopy();
            return copy;
        }

        // Upgrade in memory only. Leave the original as the first backup
        // when a new boss receipt or a cosmetic change is actually saved.
        [NonSerialized] internal int LegacyVersion;
        internal bool Upgrade()
        {
            // Even an empty v8/v9 book needs the correct length table.
            // A truncated one must use the backup, not an empty journal.
            if((Version==Schema || Version==8) && Stamps?.Discoveries?.RestoreCrew(Version==8)!=true) return false;
            if(Version>=1 && Version<Schema) {
                LegacyVersion=Version;
                if(Version==1) Stamps=NightStamps.Blank();
                if(Stamps==null || (uint)Stamps.Title>(Version==8?72:Version==7?60:Version==6?48:Version==5?36:Version==4?24:Version==3?16:12)) return false;
                if(Version<4) Stamps.Discoveries=NightFindings.Blank();
                else {
                    if(Stamps.Discoveries==null) return false;
                    // A v4 receipt remembers individual skills, not orders.
                    // An employee may never have drawn the second card.
                    if(Version<5) Stamps.Discoveries.ResetMenus();
                    // Prior journals kept gift ownership, not which attacks
                    // actually fired. Do not invent a highlight or a costume.
                    if(Version<6) Stamps.Discoveries.ResetSouvenirs();
                    // Only v7 knows the actual trigger for these crew records.
                    if(Version<7) Stamps.Discoveries.ResetCrew();
                    else if(Version==7) Stamps.Discoveries.ResetExtras();
                }
                // Old journals do not know who actually triggered a mismatch.
                // Never infer a discovery from owning three separate parts.
                if(Version<3) { Stamps.SelfGear=new int[4]; Stamps.PeerGear=new int[4]; }
                Version=Schema;
            }
            return Valid();
        }
        public bool Valid()
        {
            if(Version!=Schema || (uint)Shifts>6000000 || Completed<0 || Completed>Shifts/6 || (uint)Escaped>Completed ||
                (uint)Shelf>31 || (Shelf&1)==0 || (uint)EndingMask>=128 || (uint)Pairs>=65536 ||
                (uint)Triples>=65536 || (Triples&~Pairs)!=0 || (uint)Badges>=65536 ||
                (uint)Pin>16 || (Pin>0 && (Badges&(1<<(Pin-1)))==0) ||
                Owned?.Length!=16 || Used?.Length!=16 || Visits?.Length!=30 || Wins?.Length!=30 ||
                MedalStage?.Length!=16 || Wall==null || Wall.Length>WallSize || History==null || History.Length>MaxReceipts)
                return false;
            int machines=1;
            foreach(int point in Deliveries) if(Shifts>=point) machines++;
            if(NightCatalog.Bits(Shelf)!=machines) return false;
            for(int i=0;i<16;i++) {
                if((uint)Owned[i]>=16384 || (Used[i]&~Owned[i])!=0 || (uint)MedalStage[i]>120 ||
                    (MedalStage[i]>0)!=((Badges&(1<<i))!=0)) return false;
            }
            for(int i=0;i<30;i++) if((uint)Visits[i]>15 || (Wins[i]&~Visits[i])!=0) return false;
            if(Stamps==null || !Stamps.Valid(this)) return false;
            foreach(var photo in Wall) if(photo==null || !photo.Valid()) return false;
            int total=0;
            for(int i=0;i<History.Length;i++) {
                var entry=History[i];
                if(entry==null || !Guid.TryParseExact(entry.Run,"N",out _) || entry.Legs<1 || entry.Legs>6) return false;
                total+=entry.Legs;
                for(int j=0;j<i;j++) if(History[j].Run==entry.Run) return false;
            }
            return total<=Shifts && (Shifts==0 || History.Length>0);
        }

        internal bool Record(Frame s,int seat,uint seed)
        {
            var n=s.Night;
            if(!n.Scored) return false;
            int paid=Paid(n.Id);
            if(n.Settled<=paid || Shifts+6-paid>6000000) return false;
            if(paid==0) {
                var list=new NightReceipt[Math.Min(MaxReceipts,History.Length+1)];
                Array.Copy(History,0,list,1,list.Length-1);
                list[0]=new NightReceipt{Run=n.Id,Legs=n.Settled};
                History=list;
            } else foreach(var entry in History) if(entry.Run==n.Id) entry.Legs=n.Settled;

            var draw=new DrawBag(seed);
            for(int leg=paid;leg<n.Settled;leg++) {
                int zone=n.Zones[leg];
                Visits[zone]|=(n.Visited>>(4*leg))&15;
                Wins[zone]|=(n.Victories>>(4*leg))&15;
                Shifts++;
                foreach(int point in Deliveries) if(point==Shifts) Shelf|=1<<NightCatalog.PickBit(draw,31&~Shelf);
            }
            if(s.Turn?.Expanded==true) Stamps.Record(s,seat,paid);
            var kit=n.Kits[seat];
            for(int slot=0;slot<12;slot++) if(NightCatalog.RewardAt(slot)<n.Settled*4) {
                int item=kit.Items[slot],mask=1<<(item%14);
                Owned[item/14]|=mask;
                if(kit.FiredSlot(slot)) Used[item/14]|=mask;
            }
            if(kit.Form>=0 && (kit.Fired&NightKit.FormFlag)!=0 && NightCatalog.RewardAt(kit.FormSlot)<n.Settled*4)
                Forms|=1<<kit.Form;
            if(kit.Suit>=0 && n.Settled>=3) {
                if((kit.Fired&NightKit.PairFlag)!=0) Pairs|=1<<kit.Suit;
                if((kit.Fired&NightKit.TripleFlag)!=0 && n.Settled>=4) {
                    Triples|=1<<kit.Suit; Pairs|=1<<kit.Suit;
                }
            }
            if(kit.BadgeStage>=0 && kit.BadgeStage/20<n.Settled && (Badges&(1<<kit.Main))==0) {
                Badges|=1<<kit.Main; MedalStage[kit.Main]=kit.BadgeStage+1;
            }
            if(n.Settled==6) {
                Completed++;
                if((n.Victories&(1<<23))!=0) {
                    Escaped++; EndingMask|=1<<(1+n.Zones[5]%5);
                    if(n.Tickets==5) EndingMask|=1<<6;
                } else EndingMask|=1;
                if(kit.GiftStage>=0) {
                    var images=new NightPhoto[Math.Min(Wall.Length+1,WallSize)];
                    Array.Copy(Wall,0,images,1,images.Length-1);
                    images[0]=new NightPhoto {Hero=s.Players[seat].Hero,Friend=s.Players[kit.Giver].Hero,
                        Part=kit.Items[11],Stage=kit.GiftStage,Delta=kit.GiftDelta,
                        Target=kit.GiftTarget<0?kit.GiftTarget:s.Players[kit.GiftTarget].Hero};
                    Wall=images;
                }
            }
            return true;
        }
    }
}
