using System;

namespace Sillyeok
{
    public sealed partial class Match
    {
        readonly uint turnSeed;
        DrawBag wheel, tricks, broadcasts, inserts;

        // The old room format still plays old quick matches. New clients, the
        // solo game and their estimators explicitly opt into the same rules.
        public Match WithTurns(bool online=false,int level=0,bool expanded=true,bool gold=true,bool stunts=true,bool mix=true,bool signals=true,bool party=false,bool carry=true,bool traffic=true,bool clauses=true,bool waiver=false,bool bands=true,bool tape=true,bool visitors=true,bool habits=true,bool detours=true,bool recipes=true,bool masks=true,bool ribbons=true,bool booths=true,bool transfers=true,bool tandems=true,bool bonuses=true,bool parades=true,bool rescues=true,bool drinks=true,bool charms=true,bool dodges=true,bool kicks=true,bool tunes=true,bool scratches=true)
        {
            var s=State;
            if(s.Phase!=Phase.Draw || s.Age!=0 || s.Turn!=null) throw new InvalidOperationException("opening only");
            if(party && (s.Night==null || !expanded || !gold || !stunts || !mix || !signals))
                throw new ArgumentException("party requires a current expedition");
            if(waiver && (party || s.Night==null || !expanded || !gold || !stunts || !mix || !signals || !carry || !traffic || !clauses))
                throw new ArgumentException("waiver requires a current non-broadcast expedition");
            wheel=new DrawBag(turnSeed^0xb8f310a1u);
            tricks=new DrawBag(turnSeed^0x053a2b79u);
            if(!Shift.Valid(level) || (!expanded && level!=0)) throw new ArgumentOutOfRangeException(nameof(level));
            var t=new TurnState {Online=online,Level=level,Expanded=expanded,Gold=expanded && gold};
            s.Turns=new[]{t};
            if(s.Night!=null) {
                s.Night.Stunts=t.Gold && stunts;
                s.Night.MixedGear=s.Night.Stunts && mix;
                s.Night.Signals=s.Night.MixedGear && signals;
                s.Night.Party=party;
                s.Night.Carries=s.Night.Signals && carry;
                s.Night.Traffic=s.Night.Carries && traffic;
                s.Night.Clauses=s.Night.Traffic && clauses;
                s.Night.Waiver=waiver;
                s.Night.Armbands=s.Night.Clauses && bands;
                s.Night.Taped=s.Night.Armbands && tape;
                s.Night.Visitors=s.Night.Taped && visitors;
                s.Night.Habits=s.Night.Visitors && habits;
                s.Night.Detours=s.Night.Habits && detours;
                s.Night.Recipes=s.Night.Habits && recipes && (detours || !online);
                s.Night.Masks=s.Night.Recipes && masks;
                s.Night.Ribbons=s.Night.Masks && ribbons;
                s.Night.Booths=s.Night.Ribbons && s.Night.Detours && booths;
                s.Night.Transfers=s.Night.Ribbons && transfers && (s.Night.Booths || !online);
                s.Night.Tandems=s.Night.Transfers && tandems;
                s.Night.Bonuses=s.Night.Tandems && bonuses;
                s.Night.Parades=s.Night.Bonuses && s.Night.Booths && parades;
                s.Night.Rescues=s.Night.Parades && rescues;
                s.Night.Drinks=s.Night.Rescues && drinks;
                if(s.Night.Drinks) night.FizzSeed(turnSeed);
                s.Night.Charms=s.Night.Drinks && charms;
                if(s.Night.Charms) night.CharmSeed(turnSeed);
                s.Night.Dodges=s.Night.Charms && dodges;
                if(s.Night.Dodges) night.DodgeSeed(turnSeed);
                s.Night.Kicks=s.Night.Dodges && kicks;
                if(s.Night.Kicks) night.KickSeed(turnSeed);
                s.Night.Tunes=s.Night.Kicks && tunes;
                if(s.Night.Tunes) night.TuneSeed(turnSeed);
                s.Night.Scratches=s.Night.Tunes && scratches;
                if(s.Night.Scratches) night.ScratchSeed(turnSeed);
                if(s.Night.Parades) OpeningParade();
                if(s.Night.Rescues) night.RescueSeed(turnSeed);
                if(s.Night.Bonuses) night.BonusSeed(turnSeed);
                if(s.Night.Tandems) night.CastSeed(turnSeed);
                if(s.Night.Transfers) night.TransferSeed(turnSeed);
                if(s.Night.Ribbons) night.RibbonSeed(turnSeed);
                if(s.Night.Habits) night.HabitSeed(turnSeed);
                if(s.Night.Taped) night.TapeSeed(turnSeed);
                if(s.Night.Armbands && level!=0) {
                    if(s.Night.Bands.Length==0) s.Night.Bands=new BandNote[6];
                    if(level==NightBand.Inferno) night.CrateSeed(turnSeed);
                }
                if(s.Night.Clauses) inserts=ClauseTicket.Insert(turnSeed);
                if(s.Night.Traffic) {
                    if(s.Night.Passes.Length==0) s.Night.Passes=new RoadPass[3];
                    night.RoadSeed(turnSeed);
                }
                if(s.Night.Signals) broadcasts=SignalTicket.Reel(turnSeed);
            }
            t.Reset(s.Count);
            return this;
        }

        // Bind an intent to one specific turn. A repeat, a delayed packet from
        // a previous turn and an attempt to change a stamped card all fail.
        public bool Stamp(int seat,int turn,int verb)
        {
            var s=State;
            var t=s.Turn;
            if(t==null || s.Phase!=Phase.Fight || !t.Picking || (uint)seat>=s.Count ||
                turn!=t.Id || verb<5 || verb>8 || t.Chosen(seat)) return false;
            t.Picks[seat]=verb;
            s.Players[seat].Inputs++;
            return true;
        }

        void Shuffle()
        {
            for(int i=0;i<schedule.Length;i++) schedule[i]=i-1;
            for(int i=schedule.Length-1;i>0;i--) {
                int j=fortune.Pick(i+1),tmp=schedule[i];
                schedule[i]=schedule[j]; schedule[j]=tmp;
            }
            next=0;
        }

        // The whole party regroups during the short landing beat. Nobody
        // waits for a hand with their sprite buried in a newly arrived enemy.
        // This changes only foot positions, and spends no random draws.
        void Regroup()
        {
            var s=State;
            for(int i=0;i<s.Count;i++) {
                int spot=StartingSpot(i);
                var f=s.Players[i];
                f.StartX=f.X; f.StartY=f.Y;
                if(s.Night!=null && !s.Night.Boss) StreetMap.Start(s.Night,spot,out f.X,out f.Y);
                else { f.X=CentersX[spot]; f.Y=CentersY[spot]; }
                f.MoveAt=s.Now;
                f.Verb=0;
            }
        }

        void Gather()
        {
            var s=State;
            Shuffle();
            var t=s.Turn;
            Array.Copy(schedule,t.Order,schedule.Length);
            t.Begin(s.Now);
        }

        void NewTurn()
        {
            var s=State;
            s.Actor=s.Partner=-1;
            s.Spotlight=s.Double=s.Healing=false;
            s.Verb=s.PartnerVerb=s.Streak=0;
            s.Cue=SealCue.None;
            s.Cause=Technique.Basic;
            s.TargetAt=s.PhaseTicks+1;
            if(night!=null) s.Night.Pack.Acting=-1;
            if(s.Turn.Number==0) Gather();
            else { Regroup(); s.Turn.Step=TurnStep.Landing; s.Turn.At=s.Now; }
        }

        void FillMissing()
        {
            var t=State.Turn;
            for(int i=0;i<State.Count;i++) if(!t.Chosen(i)) {
                t.Picks[i]=5+feet[i].Pick(4);
                t.TimedOut|=1<<i;
            }
        }

        void StepTurn()
        {
            var s=State;
            var t=s.Turn;
            if(t.Picking) {
                // The combat clock is completely stopped. Even a long human
                // pause cannot spend the overtime limit, change the popular
                // target, consume an outcome or age the save/replay clock.
                if(t.Ready<s.Count) {
                    if(!t.Online || ++t.Waited<TurnTable.OnlineSeconds*Frame.Rate) return;
                    FillMissing();
                }
                t.ClearResults();
                t.Step=TurnStep.Spinning; t.At=s.Now;
                return;
            }
            int age=++s.Now-t.At;
            if(t.Step==TurnStep.Landing) {
                if(age>=TurnTable.Landing) Gather();
                return;
            }
            if(t.Step==TurnStep.Spinning) {
                if(age<TurnTable.Spin) return;
                t.Step=TurnStep.Showing; t.At=s.Now;
                int print=t.Gold?wheel.Pick(GoldTicket.Range):0;
                t.Stub=t.Gold?GoldTicket.Ticket(print):
                    t.Expanded?BlackTicket.Ticket(wheel.Pick(BlackTicket.Range)):1+wheel.Pick(TurnTable.Tickets);
                if(broadcasts!=null) t.Stub=SignalTicket.Deal(s.Night,broadcasts,t.Stub,t.Number==1);
                if(inserts!=null) t.Stub=ClauseTicket.Deal(s.Night,inserts,t.Stub,t.Number==1);
                if(s.Night?.Visitors==true) t.Stub=VisitorTicket.Deal(t.Stub,print);
                if(s.Night?.Masks==true) t.Stub=MaskTicket.Deal(t.Stub,print);
                if(GoldTicket.Is(t.Stub)) t.StandIn=t.Stub==GoldTicket.Double?1+tricks.Pick(s.Count):0;
                if(BlackTicket.Focus(t.Stub)) t.Star=tricks.Pick(s.Count);
                t.Record(s.RoundKey);
                if(t.Kind!=Surprise.Normal) TurnTable.Apply(s,tricks);
                Array.Copy(t.Order,schedule,schedule.Length);
                return;
            }
            if(age<TurnTable.Duration(t.Stub)) return;
            t.Step=TurnStep.Acting; t.At=s.Now;
            Prepare();
        }

        // Forecast and fast-forward use the exact same transition code, only
        // skipping inert presentation ticks. The reveal is never sampled twice.
        internal void SkipToAction()
        {
            var t=State.Turn;
            while(t!=null && t.Paused && State.Phase==Phase.Fight) {
                switch(t.Step) {
                    case TurnStep.Picking: FillMissing(); break;
                    case TurnStep.Landing: State.Now=t.At+TurnTable.Landing-1; break;
                    case TurnStep.Spinning: State.Now=t.At+TurnTable.Spin-1; break;
                    case TurnStep.Showing: State.Now=t.At+TurnTable.Duration(t.Stub)-1; break;
                    default: throw new InvalidOperationException("invalid turn");
                }
                StepTurn();
            }
        }
    }
}
