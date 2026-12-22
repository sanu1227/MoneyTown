using System;

namespace Sillyeok
{
    public sealed partial class Match
    {
        readonly NightCombat night;
        readonly DrawBag luggage, rewardVariants;
        readonly int[] wrapped=new int[4];

        public static Match ForNight(uint seed,int[] heroes,int[] route,int shelf=1,bool spread=true)
        {
            if(heroes==null || heroes.Length<2 || heroes.Length>4) throw new ArgumentException("2~4 players");
            var draw=new DrawBag(seed^0x930b75e1u);
            var start=NightState.New(heroes.Length,route,shelf,draw);
            start.SpreadRewards=spread;
            if(spread) NightKit.Spread(start.Kits,draw);
            return new Match(seed,heroes,false,false,start);
        }

        // Practice may specify an already public route sign. No online
        // command accepts a setup, an objective or a destination.
        internal int TrialStreet=-1,TrialSign,TrialBooth,TrialParade;
        void BeginNight()
        {
            var s=State;
            var n=s.Night;
            int draw=tickets.Pick(3);
            SetRound(n.Boss?2:n.Round==0?0:1,draw==0?MarketRule.First:draw==1?MarketRule.Knot:MarketRule.Clinic);
            n.Arrive(luggage,rewardVariants);
            n.Setup=luggage.Pick(1000000000);
            if(n.Key==TrialStreet) n.Setup=TrialParade>0?NightParade.Rehearse(n.Setup,TrialParade):TrialBooth>0?
                NightBooth.Rehearse(n.Setup,TrialBooth):NightDetour.Rehearse(n.Setup,TrialSign);
            // Ordinary three-street practice uses the normal half of
            // each public setup. Only that drill can advance beyond its
            // opening street. Previews inherit the same practice flag.
            else if(n.IsStreetTrial && n.Parades) n.Setup=NightDetour.Rehearse(n.Setup,0);
            n.PostParade();
            n.PostBooth();
            n.PostSign();
            PlaceNightTeam();
            if(n.Round==0) { s.Team=s.MaxTeam; s.Charge=n.Wins=0; }
            if(n.Boss) s.Team=(14+2*n.Wins)*s.Count;
            n.EntryCharge=s.Charge;
            night.Start();
        }

        // WithTurns is negotiated after ForNight has filled the opening
        // hand. Change only the formation. Never deal the starting items or
        // apply passives again, and never advance a random stream.
        internal void OpeningParade(int trial=-1)
        {
            var n=State.Night;
            if(!n.Parades || trialHits!=null || n.Key!=0) return;
            // The first deal predates the practice flag. A normal drill
            // can replace an already seated parade as well as the reverse.
            bool wasParade=n.Parade!=0;
            if(trial==0) n.Setup=NightDetour.Rehearse(n.Setup,0);
            if(trial>0) n.Setup=NightParade.Rehearse(n.Setup,trial);
            n.PostParade();
            if(n.Parade==0 && !wasParade) return;
            PlaceNightTeam();
            night.ArrangeUnits();
        }

        void PlaceNightTeam()
        {
            var s=State;
            var n=s.Night;
            s.Enemy=s.MaxEnemy=n.Health(s.Count);
            s.Actor=-1;
            for(int i=0;i<s.Count;i++) {
                var f=s.Players[i];
                int spot=StartingSpot(i);
                int x=CentersX[spot],y=CentersY[spot];
                if(!n.Boss) StreetMap.Start(n,spot,out x,out y);
                f.X=f.StartX=x;
                f.Y=f.StartY=y;
                f.Verb=f.Cheer=f.CheerAt=0;
                f.MoveAt=-100;
                hands[i]=0;
            }
        }

        public bool Wish(int seat,int pick)
        {
            var s=State;
            if(night==null || !s.Night.GiftRound || (uint)seat>=s.Count || (uint)pick>3 ||
                (s.Phase!=Phase.Draw && s.Phase!=Phase.Fight)) return false;
            s.Night.Kits[seat].Wish=pick;
            return true;
        }
        public bool OpenGift(int giver)
        {
            var s=State;
            if(night==null || !s.Night.GiftRound || (uint)giver>=s.Count || s.Phase!=Phase.Replay) return false;
            var kit=s.Night.Kits[s.Night.GiftFor(giver)];
            if(kit.Unwrapped>=0) return false;
            kit.Unwrapped=wrapped[giver];
            return true;
        }

        void CloseNightFight()
        {
            var s=State;
            var n=s.Night;
            s.Spotlight=false;
            s.Phase=Phase.Replay;
            s.Since=s.Now;
            if(s.Enemy==0) n.Victories|=n.Mask;
            if(n.Boss) {
                n.Settled=n.Leg+1;
                n.SignWork(s);
                n.SendCase(s);
                if(!n.Final && s.Enemy==0) n.Tickets++;
                // Roll once, in seat order. An opened package reveals a result and
                // cannot spend another draw or change somebody else's package.
                if(n.GiftRound) foreach(var kit in n.Kits) wrapped[kit.Giver]=kit.Gifts[luggage.Pick(3)];
            } else if(s.Enemy==0) n.Wins++;
            CloseFightRecord();
        }
        void AdvanceNight()
        {
            var s=State;
            var n=s.Night;
            if(n.LastFight || (n.IsStreetTrial && s.Team==0)) {
                s.Phase=Phase.Result;
                s.Since=s.Now;
                s.Won=s.Enemy==0;
                CloseHighlights();
                PublishFinishes();
                s.PresentAward(tickets);
                return;
            }
            if(n.Boss) {
                if(n.GiftRound) for(int i=0;i<s.Count;i++) OpenGift(i);
                n.Leg++;
                n.Round=0;
            } else n.Round=s.Team==0?3:n.Round+1;
            BeginNight();
        }

        void ResolveNight()
        {
            var s=State;
            if(s.Streak==0 && s.Cause!=Technique.Overtime) {
                s.BasicCount++;
                if(trialHits==null && s.Actor>=0 && s.Verb==0 && s.Now-s.Players[s.Actor].MoveAt>10) Move(s.Actor,0);
            }
            var hit=night.Land(target,value,trialHits==null?new Impact():trialHits[s.Streak]);
            if(s.Hits.Count==12) s.Hits.RemoveAt(0);
            s.Hits.Add(hit);
            s.Turn?.Register(hit);
            s.Night.NoteRide(s,hit);
            if(trialHits==null) {
                TallyHighlights(hit);
                Outtake.Save(s,hit);
            }
            s.Night.NoteWork(s,hit);
            s.Best=Math.Max(s.Best,s.Streak+1);
            if(s.Enemy==0 || s.Team==0) { CloseNightFight(); return; }
            if((s.Spotlight || s.Streak>=2) && s.Now-previousSlow>=600) previousSlow=s.SlowAt=s.Now;
            if(s.Streak<3 && night.FollowUp()) {
                s.TargetAt=s.PhaseTicks+(s.Night.Repeating(s)?NightHabit.Windup:s.Night.InFlight(s)?NightCarry.Windup:s.Night.Mixing(s)?NightMix.Windup:s.Night.Wrapping(s)?NightBonus.Windup:s.Night.Responding(s)?NightRescue.Windup:s.Night.Pouring(s)?NightFizz.Windup:s.Night.Jingling(s)?NightCharm.Windup:s.Night.Returning(s)?NightDodge.Windup:s.Night.Flying(s)?NightKick.Windup:s.Night.Tuning(s)?NightTune.Windup:s.Night.Scratching(s)?NightScratch.Windup:Technique.Windup(Technique.NightEffect,false));
                return;
            }
            Prepare();
        }
    }
}
