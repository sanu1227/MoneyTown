using System;

namespace Sillyeok
{
    [Serializable]
    public sealed class NightStatus
    {
        public int Shield, Balloons, Pending, Summons, Hits;
        public bool Spark, Charge, Ice, Magnet, Salt, Sugar;
    }

    // Only facts already shown to the party travel across the network. In particular
    // the run ID is independent of its seed, as are all client-side forecasts.
    [Serializable]
    public sealed partial class NightState
    {
        public string Id;
        public int[] Zones;
        public NightKit[] Kits;
        public NightStatus[] Status;
        public int Leg, Round, Tickets, Wins, Settled, Visited, Victories, Machine;
        public int LastCode=-1, LastOwner=-1, LastAt=-1, LastTarget=-2;
        public int DuetMask, TriggerCount, EntryCharge, Setup;
        public bool Dispensed, Launched;
        // Public rule for forecasting later deals. Older relays omit it.
        public bool SpreadRewards;
        // Only the local, non-scoring practice factory can set this flag.
        [NonSerialized] internal bool Rehearsal;
        public bool IsRehearsal => Rehearsal;
        public bool IsStreetTrial => Rehearsal && !Boss;
        public bool CanReroll => Rehearsal && (Boss || Round==0 || SingleStreet);
        public bool LastFight => Final || (IsStreetTrial && (Round==2 || SingleStreet));
        public int Key => 4*Leg+Round;
        public int Zone => Zones[Leg];
        public int Enemy => Zone*4+Round;
        public bool Boss => Round==3;
        public bool Final => Key==23;
        public bool GiftRound => Key==19;
        public bool NewReward => Round==0 || (Boss && Leg<=3);
        public int Intro => GiftRound?200:NewReward?154:Boss?Frame.IntroTicks:76;
        public int Replay => GiftRound?8*Frame.Rate:Boss?Frame.ReplayTicks:28;
        public int CrashChance => 20+12*Tickets;
        public int Played => NightCatalog.Bits(Visited);
        public int Mask => 1<<Key;
        public NightStatus On(int seat) => Status[seat+1];
        public int Health(int count) => HealthAt(Key,count);
        internal int HealthAt(int key,int count)
        {
            int round=key%4;
            if(round==3) return (key==23?18:14)*count;
            switch(GoalAt(key/4,round)) {
                case StreetGoal.Relay: case StreetGoal.Wave: case StreetGoal.Drums:
                case StreetGoal.Cars: case StreetGoal.Misfire: return 6*count;
                case StreetGoal.Flowers: return 7*count;
                case StreetGoal.Claw: case StreetGoal.Flip: return 9*count;
                case StreetGoal.Darts: case StreetGoal.Tug: return 8*count;
                case StreetGoal.Bowling: return 4*count+6;
                case StreetGoal.Bell: return 3;
                case StreetGoal.Keys: case StreetGoal.Meter: return 10*count;
                case StreetGoal.Circuit: case StreetGoal.Balloons: return 11*count;
                case StreetGoal.Tail: return 9*count;
                default: return (round==0?5:round==1?7:8)*count;
            }
        }
        public int Surcharge => Boss?Kits.Length+(Final?1:0):0;
        public int WinnerAt(int step) => (Victories&(1<<step))!=0?1:(Visited&(1<<step))!=0?0:-1;
        public int GiftFor(int giver) {
            for(int i=0;i<Kits.Length;i++) if(Kits[i].Giver==giver) return i;
            return -1;
        }
        internal static NightState New(int count,int[] zones,int devices,DrawBag draw)
        {
            if(!NightRoutes.Valid(zones) || (uint)devices>31) throw new ArgumentException("night route or shelf");
            var n=new NightState {
                Id=Guid.NewGuid().ToString("N"), Zones=(int[])zones.Clone(),
                Kits=new NightKit[count], Machine=NightCatalog.PickBit(draw,devices|1)
            };
            for(int i=0;i<count;i++) {
                n.Kits[i]=new NightKit();
                n.Kits[i].Deal(draw);
            }
            return n;
        }
        internal void Arrive(DrawBag draw,DrawBag variants)
        {
            Visited|=Mask;
            if(Traffic && Round==0) Array.Clear(Passes,0,Passes.Length);
            if(Key!=0)
                for(int slot=3;slot<12;slot++) if(NightCatalog.RewardAt(slot)==Key) {
                    foreach(var kit in Kits) kit.Add(slot,draw);
                    if(SpreadRewards && slot<=6)
                        NightKit.SpreadVariants(Kits,variants,variants.SeatOrder(Kits.Length),slot);
                }
            if(GiftRound) {
                int[] circle=new int[Kits.Length];
                for(int i=0;i<circle.Length;i++) {
                    int at=draw.Pick(i+1);
                    circle[i]=circle[at];
                    circle[at]=i;
                }
                for(int i=0;i<circle.Length;i++) {
                    int donor=circle[(i+1)%circle.Length];
                    Kits[circle[i]].Invite(draw,donor,Kits[donor].Main);
                }
            }
            Reset();
        }
        internal void Reset()
        {
            Changes=Transfers && Key>=NightCatalog.RewardAt(3)?new TransferNote[Kits.Length]:Array.Empty<TransferNote>();
            Ties=Ribbons && Final?new RibbonNote[Kits.Length]:Array.Empty<RibbonNote>();
            SignScore=SignBefore=0;
            WorkAt=WorkBy=-1;
            WorkRoll=0;
            CaseRoll=CaseBy=CaseAt=0;
            StuntRoll=StuntAt=StuntBy=StuntId=StuntPower=0;
            StuntSeat=StuntDelta=StuntTeam=StuntEnemy=StuntCharge=0;
            MixAt=MixBy=MixRoll=BonusRoll=RescueRoll=HabitRoll=HabitTurn=0;
            TuneRoll=ScratchRoll=ScratchOwner=ScratchMate=0;
            Dispensed=Launched=false;
            LastOwner=LastAt=LastCode=-1;
            LastTarget=-2;
            DuetMask=0;
            Status=new NightStatus[Kits.Length+1];
            for(int i=0;i<Status.Length;i++) Status[i]=new NightStatus();
            foreach(var kit in Kits) {
                kit.Used=0;
                kit.MixFace=kit.MixAt=kit.MixTarget=kit.MixDelta=kit.MixRaw=kit.MixOriginal=0;
                kit.MixAnchor=kit.MixChange=kit.MixHP=0;
                kit.Last=kit.At=-1;
                kit.Target=-2;
                kit.Delta=0;
            }
        }
        internal NightState Snapshot()
        {
            var copy=(NightState)MemberwiseClone();
            copy.Zones=(int[])Zones.Clone();
            copy.Kits=new NightKit[Kits.Length];
            for(int i=0;i<Kits.Length;i++) copy.Kits[i]=Kits[i].Copy();
            if(Traffic) copy.Passes=(RoadPass[])Passes.Clone();
            if(Charms) copy.CharmLog=(CharmNote[])CharmLog.Clone();
            if(Dodges) copy.DodgeLog=(DodgeNote[])DodgeLog.Clone();
            if(Tunes) copy.TuneLog=(TuneNote[])TuneLog.Clone();
            if(Scratches) copy.ScratchLog=(ScratchNote[])ScratchLog.Clone();
            if(Kicks) copy.KickLog=(KickNote[])KickLog.Clone();
            if(Drinks) copy.FizzLog=(FizzNote[])FizzLog.Clone();
            if(Rescues) copy.RescueLog=(RescueNote[])RescueLog.Clone();
            if(Bonuses) copy.BonusLog=(BonusNote[])BonusLog.Clone();
            if(Tandems) copy.PairLog=(TandemNote[])PairLog.Clone();
            if(Carries) copy.Cases=Array.ConvertAll(Cases,p=>p.Copy());
            if(Bands!=null && Bands.Length!=0) copy.Bands=(BandNote[])Bands.Clone();
            copy.Pack=new NightPack();
            copy.ClearReceipts();
            copy.Reset();
            return copy;
        }
    }
}
