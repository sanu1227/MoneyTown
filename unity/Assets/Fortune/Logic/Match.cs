using System;
using System.Collections.Generic;

namespace Sillyeok
{
    // Sampler independent of both the runtime's Random implementation and the input stream.
    internal sealed class DrawBag
    {
        uint state;
        public DrawBag(uint seed) { state = seed == 0 ? 0x1a2b3c4du : seed; }
        public int Pick(int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            uint sample, n = (uint)count, threshold = unchecked(0u - n) % n;
            do {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                sample = state;
            } while (sample < threshold);
            return (int)(sample % n);
        }

        // Inside-out Fisher-Yates. Use the dealing stream, never the stream for combat.
        internal int[] SeatOrder(int count)
        {
            var order=new int[count];
            for(int i=0;i<count;i++) {
                int j=Pick(i+1);
                order[i]=order[j];
                order[j]=i;
            }
            return order;
        }
    }

    public sealed partial class Match
    {
        public readonly Frame State = new Frame();
        readonly DrawBag fortune, tickets;
        readonly DrawBag[] feet;
        readonly int[] schedule, hands;
        int next, used, value, target, enemyMoves, previousSlow = -999;
        int doubleAt, nextSpecial;
        bool firstEvent;
        Moment candidate;
        readonly List<Moment> highlights=new List<Moment>(3);
        List<Moment> incidents;
        readonly RoundReceipt[] receipts;
        readonly List<int> choices = new List<int>(8);
        static readonly int[] CentersX = { 366, 252, 1182, 1348 };
        static readonly int[] CentersY = { 727, 433, 727, 433 };
        // Keep smaller parties on both sides of the ring, even when both pick left-side heroes.
        int StartingSpot(int seat) => State.Count==4 ? State.Players[seat].Hero :
            seat==0 ? 0 : seat==1 ? 2 : State.Players[seat].Hero==1 ? 1 : 3;

        public Match(uint seed, params int[] heroes) : this(seed,heroes,false) { }

        public static Match ForRoom(uint seed,int[] heroes,bool allowPayback,bool spread=false) =>
            new Match(seed,heroes,false,allowPayback,spread:spread);

        Match(uint seed,int[] heroes,bool preview,bool allowPayback=true,NightState expedition=null,bool spread=false)
        {
            if (heroes == null || heroes.Length < 2 || heroes.Length > 4) throw new ArgumentException("2~4 players");
            turnSeed=seed;
            fortune = new DrawBag(seed);
            tickets = new DrawBag(seed ^ 0x78f24b31u);
            feet = new DrawBag[heroes.Length];
            hands = new int[heroes.Length];
            schedule = new int[heroes.Length + 1];
            State.Players = new Fighter[heroes.Length];
            int taken = 0;
            for (int i=0; i<heroes.Length; i++) {
                int hero=heroes[i];
                if (hero < 0 || hero > 3 || (taken & (1<<hero)) != 0) throw new ArgumentException("hero roster");
                taken |= 1<<hero;
                State.Players[i]=new Fighter { Hero=hero };
                feet[i]=new DrawBag(seed ^ ((uint)(i+1)*0x2c9277b5u));
            }
            State.AllowPayback=allowPayback;
            State.Team=State.MaxTeam=20*State.Count;
            if(preview) trialHits=new[]{new Impact(),new Impact(),new Impact(),new Impact()};
            if(expedition!=null) {
                State.Expeditions=new[]{expedition};
                luggage=new DrawBag(seed^0x5b1dd1b9u);
                // Independent from combat, route setups and the family draws.
                if(expedition.SpreadRewards)
                    rewardVariants=new DrawBag(unchecked(seed*0x85ebca6bu+0x6a09e667u));
                night=new NightCombat(State,fortune);
                if(!preview) BeginNight();
            } else if(!preview) {
                State.Bingo=Bingo.Deal(seed);
                State.Starts=new List<RoundStart>(3);
                incidents=new List<Moment>(Bingo.Count);
                receipts=new RoundReceipt[3*State.Count];
                Begin(0,spread);
            }
        }

        void SetRound(int stage,int rule)
        {
            var s=State;
            s.Turn?.Reset(s.Count);
            s.Stage=stage;
            s.Rule=rule;
            s.Enemy=s.MaxEnemy=Technique.Health(stage,s.Count);
            s.Frenzy=false;
            s.Repaid=0;
            firstEvent=stage==0 || rule==MarketRule.Twin;
            s.Cue=SealCue.None;
            s.Favorite=-1;
            s.Hits.Clear();
            s.Spotlight=false;
            s.Double=s.Healing=false;
            s.Partner=-1;
            s.PartnerVerb=0;
            s.Cause=Technique.Basic;
            s.Streak=0;
            // Each stage hides one double ticket among its 3rd to 6th basic draws.
            doubleAt=s.BasicCount+3+tickets.Pick(4);
            s.SlowAt=-999;
            s.Phase=Phase.Draw;
            s.Since=s.Now;
            s.PhaseTicks=0;
            next=schedule.Length;
            enemyMoves=0;
            nextSpecial=1;
        }

        // A quick match deals one seal to each employee per stage. Only the
        // opening may retry a duplicate. A second duplicate stands, even if all
        // four end up with the same seal. Publish the final slips just once.
        void SpreadSeals()
        {
            var draw=new DrawBag(unchecked(turnSeed*0x9e3779b9u+0x4a68d4adu));
            int shown=0;
            foreach(int seat in draw.SeatOrder(State.Count)) {
                var p=State.Players[seat];
                if((shown&p.Seals)!=0) {
                    p.LastSeal=draw.Pick(Roster.Seals.Length);
                    p.Seals=1<<p.LastSeal;
                }
                shown|=p.Seals;
            }
        }

        void Begin(int stage,bool spread=false)
        {
            var s=State;
            SetRound(stage,MarketRule.Draw(stage,fortune,State.AllowPayback));
            for(int i=0; i<s.Count; i++) {
                var f=s.Players[i];
                if(receipts!=null) receipts[stage*s.Count+i]=new RoundReceipt(s.Count);
                int zone=StartingSpot(i);
                f.X=f.StartX=CentersX[zone];
                f.Y=f.StartY=CentersY[zone];
                f.Verb=0;
                f.Cheer=f.CheerAt=0;
                f.MoveAt=-100;
                hands[i]=0;
                do { f.LastSeal=fortune.Pick(6); } while(f.Has(f.LastSeal));
                f.Seals |= 1<<f.LastSeal;
            }
            if(stage==0 && spread) SpreadSeals();
            if(trialHits==null) s.Starts.Add(RoundStart.Record(s));
        }

        // Inputs immediately move the fighter and perform a gesture. A command never creates
        // an extra draw, delays an enemy or consumes randomness from the outcome stream.
        public bool Press(int seat, int verb)
        {
            var s=State;
            if(s.Phase!=Phase.Fight || seat<0 || seat>=s.Count || verb<1 || verb>8) return false;
            if(s.Turn!=null && (s.Between || verb>4)) return false;
            var f=s.Players[seat];
            if(s.Now-f.MoveAt<Frame.MoveTicks) return false;
            Move(seat,verb);
            f.Inputs++;
            if(s.Turn!=null) return true;
            if(s.Actor==seat && Technique.IsBasic(s.Cause)) s.Verb=PreferGesture(s.Verb,verb);
            else if(s.Partner==seat && verb>=5) s.PartnerVerb=verb;
            else hands[seat]=PreferGesture(hands[seat],verb);
            return true;
        }

        // A held movement key may take the next step, but it cannot overwrite a
        // deliberate attack, dodge or trick. The last deliberate gesture wins.
        public static int PreferGesture(int previous,int incoming) => previous>=5 && incoming<5?previous:incoming;

        int TakeGesture(int seat)
        {
            int verb=hands[seat];
            hands[seat]=0;
            return verb;
        }

        // Reactions have their own cooldown. They never enqueue a move or spend a draw.
        public bool React(int seat,int cue)
        {
            var s=State;
            if(s.Phase!=Phase.Fight || seat<0 || seat>=s.Count || cue<1 || cue>Roster.Cheers.Length) return false;
            var f=s.Players[seat];
            if(f.Cheer!=0 && s.Now-f.CheerAt<Frame.CheerTicks) return false;
            f.CheerAt=s.Now;
            f.Cheer=cue;
            return true;
        }

        void Move(int seat,int verb)
        {
            var f=State.Players[seat];
            Ring.Step(State,f,feet[seat],verb);
            f.MoveAt=State.Now;
            f.Verb=verb;
        }

        public void Tick()
        {
            var s=State;
            if(s.Phase==Phase.Result) return;
            if(s.Between) { StepTurn(); return; }
            s.Now++;
            if(s.Phase==Phase.Replay) {
                if(night!=null && s.Night.GiftRound && s.Age==6*Frame.Rate)
                    for(int i=0;i<s.Count;i++) OpenGift(i);
                if(s.Age>=(night==null?Frame.ReplayTicks:s.Night.Replay)) {
                    if(night!=null) AdvanceNight();
                    else if(s.Team==0 || s.Stage==2) {
                        s.Won=s.Enemy==0;
                        s.Phase=Phase.Result;
                        s.Since=s.Now;
                        s.Moments.AddRange(highlights);
                        incidents.RemoveAll(highlights.Contains);
                        s.Incidents=incidents.ToArray();
                        s.Receipts=new RoundReceipt[(s.Stage+1)*s.Count];
                        Array.Copy(receipts,s.Receipts,s.Receipts.Length);
                        s.PresentAward(tickets);
                    } else Begin(s.Stage+1);
                }
                return;
            }
            if(s.Phase==Phase.Draw) {
                if(s.Age>=s.DrawTicks) {
                    s.Phase=Phase.Fight;
                    s.Since=s.Now;
                    if(s.Rule==MarketRule.Popular) s.Favorite=fortune.Pick(s.Count);
                    Prepare();
                }
                return;
            }
            // One brief synchronized slowdown per 30s. Input and room clocks keep running.
            if(s.Rule==MarketRule.Popular && s.Age%(Frame.Rate*5)==0) s.Favorite=fortune.Pick(s.Count);
            if(s.Now-s.SlowAt<22 && (s.Now-s.SlowAt)%2==1) return;
            s.PhaseTicks++;
            if(s.PhaseTicks<s.TargetAt) return;
            Resolve();
        }

        void Prepare()
        {
            var s=State;
            if(s.Turn!=null && next==schedule.Length && s.PhaseTicks<Frame.Limit) {
                NewTurn();
                return;
            }
            used=0;
            s.Roll++;
            s.Streak=0;
            s.Cause=Technique.Basic;
            s.Partner=-1;
            s.PartnerVerb=0;
            s.Verb=0;
            s.Double=s.Healing=false;
            bool instant=BlackTicket.Ends(s.Turn?.Stub??0);
            if(s.PhaseTicks>=Frame.Limit || instant) {
                if(instant) s.Turn.Position=0;
                s.Actor=-1;
                s.Cause=Technique.Overtime;
                if(night!=null) s.Night.Pack.Prepare(fortune,true);
                target=instant?(s.Turn.Stub==BlackTicket.Finish?-1:fortune.Pick(s.Count)):
                    fortune.Pick(2)==0 ? -1 : fortune.Pick(s.Count);
                value=-(target<0?s.Enemy:s.Team);
                s.Spotlight=true;
                s.TargetAt=s.PhaseTicks+Technique.Windup(s.Cause,true);
                return;
            }
            if(next==schedule.Length) Shuffle();
            if(s.Turn!=null) s.Turn.Position=next;
            s.Actor=schedule[next++];
            if(s.Actor>=0) s.Verb=s.Turn!=null?s.Turn.Picks[s.Actor]:TakeGesture(s.Actor);
            bool rival=s.Actor<0;
            if(night!=null) s.Night.Pack.Prepare(fortune,rival);
            bool opener=rival && ++enemyMoves==1 && s.Rule==MarketRule.Entrance;
            // Only a normal draw can take a double. An opener delays the ticket,
            // and a ticket delays a signature move or a charged team strike.
            if(s.BasicCount+1==doubleAt) {
                if(opener || (night!=null && rival && enemyMoves==1)) doubleAt++;
                else s.Double=true;
            }
            s.Spotlight=true;
            if(rival && ClauseTicket.Is(s.Turn?.Stub??0)) {
                // The rival signs instead of using its next attack. Defer a
                // due signature to its next ordinary slot.
                ClauseTicket.Card(s,tricks,ref target,ref value);
            } else if(rival && !opener && !s.Double && enemyMoves>=nextSpecial) {
                nextSpecial=enemyMoves+2;
                if(night!=null) {
                    s.Cause=Technique.NightSpecial;
                    value=0;
                    target=-1;
                } else Signature();
            } else {
                var odds=rival?ActionOdds.Standard:ActionOdds.ForTeam(s.Rule);
                int face=1+fortune.Pick(ActionOdds.Faces);
                bool own=odds.OwnSide(face);
                bool hitsPlayers=(s.Actor>=0)==own;
                target=hitsPlayers?fortune.Pick(s.Count):-1;
                int amount=(1+fortune.Pick(2))*(rival?s.Count:2);
                if(opener) { s.Cause=Technique.Opener; amount*=3; }
                else if(s.Double) amount*=2;
                else if(!rival && s.Charge==s.Capacity) {
                    s.Cause=Technique.Duet;
                    s.Partner=(s.Actor+1+fortune.Pick(s.Count-1))%s.Count;
                    // A step still suppresses the partner's next automatic shuffle.
                    // Only a deliberate gesture is spent on the assist.
                    if(s.Turn!=null) s.PartnerVerb=s.Turn.Picks[s.Partner];
                    else if(hands[s.Partner]>=5) s.PartnerVerb=TakeGesture(s.Partner);
                    amount+=2;
                } else s.Spotlight=face==ActionOdds.Faces || (face==odds.Attack+odds.Misfire && !rival);
                value=odds.Heals(face)?amount:-amount;
                if(!rival && s.Turn!=null) TurnTable.Card(s,tricks,ref target,ref value);
            }
            s.Healing=value>0;
            int lead=Technique.Windup(s.Cause,s.Spotlight);
            if(night!=null && !s.Night.Boss) {
                lead=s.Night.MarkRoad(s,target)?NightRoad.Lead:s.Night.Mounted(s)?NightStunt.Windup:s.Spotlight?21:11;
                // Let a newly arrived group land before the next strike.
                if(s.Night.Pack.LastEntry==s.Now) lead+=8;
            }
            s.TargetAt=s.PhaseTicks+lead;
        }

        int StrikeTarget() => fortune.Pick(ActionOdds.RivalSides(State.Stage))==0?-1:fortune.Pick(State.Count);

        void Signature()
        {
            var s=State;
            target=StrikeTarget();
            if(s.Stage==0) {
                s.Cause=Technique.Coin;
                value=target<0?-s.Count:-2*s.Count;
            } else {
                s.Cause=s.Stage==1?Technique.Drum:Technique.Bite;
                value=s.Stage==1?-s.Count:-(s.Count+1);
            }
        }

        // The two beats share a root. A lethal first beat has already ended the round.
        void SecondBeat(Impact hit)
        {
            var s=State;
            s.Streak=1;
            s.Spotlight=false;
            if(hit.Cause==Technique.Duet) {
                // The assistant makes the throw. Neither pressing a key nor looking
                // at the forecast can reveal the contents before the pouch opens.
                s.Cause=Technique.Pouch;
                s.Actor=hit.Partner;
                s.Partner=-1;
                s.Verb=s.PartnerVerb=0;
                s.Healing=false;
                s.TargetAt=s.PhaseTicks+Technique.Windup(s.Cause,false);
                target=fortune.Pick(s.Count+1)-1;
                return;
            }
            bool drum=hit.Cause==Technique.Drum;
            s.Cause=drum?Technique.Echo:Technique.Bloom;
            s.Healing=!drum;
            s.TargetAt=s.PhaseTicks+Technique.Windup(s.Cause,false);
            target=drum?StrikeTarget():hit.To<0?fortune.Pick(s.Count):-1;
            value=drum?-s.Count:-hit.Delta;
        }

        bool Payback(Impact hit)
        {
            var s=State;
            int due=Technique.PaybackKind(hit);
            if(due==0 || (s.Repaid&due)!=0) return false;
            s.Repaid|=due;
            s.Actor=hit.To;
            s.Partner=-1;
            s.Verb=s.PartnerVerb=0;
            s.Cause=Technique.Payback;
            s.Streak=1;
            s.Spotlight=s.Double=false;
            s.Healing=hit.Delta>0;
            s.TargetAt=s.PhaseTicks+Technique.Windup(s.Cause,false);
            // One fresh coin: the original instigator or the drum general.
            target=fortune.Pick(2)==0?-1:hit.From;
            value=hit.Delta;
            return true;
        }

        void Resolve()
        {
            var s=State;
            if(night!=null) { ResolveNight(); return; }
            bool basic=Technique.IsBasic(s.Cause);
            if((basic || s.Cause==Technique.Echo) && target>=0 && s.Rule==MarketRule.Popular &&
                !(s.Actor>=0 && (s.Turn?.Stub==7 || s.Turn?.Stub==12 || BlackTicket.Is(s.Turn?.Stub??0) || GoldTicket.Applies(s.Turn)))) target=s.Favorite;
            if(s.Cause==Technique.Pouch) value=fortune.Pick(2)==0?-Technique.PouchValue:Technique.PouchValue;
            if(basic) {
                s.BasicCount++;
                if(trialHits==null && s.Actor>=0 && s.Verb==0 && s.Now-s.Players[s.Actor].MoveAt>10) Move(s.Actor,0);
            }
            if(s.Frenzy && value<0 && Technique.IsSeal(s.Cause)) value*=2;
            if(s.Rule==MarketRule.Clinic && value>0) value*=2;
            value=Shift.Pressure(s,s.Actor,target,value);
            int before=target<0?s.Enemy:s.Team;
            int after=Math.Max(0,Math.Min(target<0?s.MaxEnemy:s.MaxTeam,before+value));
            int delta=after-before;
            if(target<0) s.Enemy=after; else s.Team=after;
            if(s.Rule==MarketRule.Frenzy && s.Enemy*2<=s.MaxEnemy) s.Frenzy=true;
            if(trialHits==null && s.Actor>=0) {
                var a=s.Players[s.Actor];
                if(s.Stage==2 && target<0 && delta>0) a.HealedTiger=true;
                if(s.Double && (target<0 ? delta>0 : delta<0)) a.DoubleBlunder=true;
                if(delta>0) {
                    if(target<0) a.EnemyHeal+=delta; else a.Saved+=delta;
                } else {
                    if(target<0) a.Dealt-=delta; else a.Friendly-=delta;
                }
                if(Technique.IsSeal(s.Cause)) a.Triggers++;
            }
            // A trial only needs the current chain. Keep the preceding beat for seal reactions.
            var hit=trialHits==null?new Impact():trialHits[s.Streak];
            hit.From=s.Actor; hit.To=target; hit.Delta=delta; hit.Cause=s.Cause;
            hit.At=s.Now; hit.Root=s.Roll; hit.Order=s.Streak; hit.Verb=s.Verb;
            hit.Cue=s.Cue;
            s.Cue=SealCue.None;
            hit.Focus=s.Spotlight?1:0; hit.Double=s.Double; hit.Partner=s.Partner;
            hit.PartnerVerb=s.PartnerVerb; hit.ChargeBefore=s.Charge;
            if(s.Cause==Technique.Duet) s.Charge=0;
            else if(basic && s.Actor>=0) s.Charge=Math.Min(s.Capacity,s.Charge+(hit.Blunder?2:1));
            if(trialHits!=null && hit.Order==0) {
                s.Hits.Clear();
                trialEvents|=RoundReceipt.Flags(hit,s.Healing);
            }
            if(s.Hits.Count==12) s.Hits.RemoveAt(0);
            s.Hits.Add(hit);
            s.Turn?.Register(hit);
            if(trialHits==null) Outtake.Save(s,hit);
            if(trialHits==null) {
                RoundReceipt.Record(receipts,s,hit);
                if(hit.Order==0) candidate=new Moment();
                candidate.Append(s,hit);
                // Keep the whole chain even if the stamp was earned on its first hit.
                if(Bingo.Record(s,hit) && (incidents.Count==0 || incidents[incidents.Count-1]!=candidate))
                    incidents.Add(candidate);
                if(highlights.Count==s.Stage) highlights.Add(candidate);
                else if(candidate.Score>highlights[s.Stage].Score) highlights[s.Stage]=candidate;
                s.Best=Math.Max(s.Best,s.Streak+1);
            }
            if(after==0) {
                s.Phase=Phase.Replay;
                s.Since=s.Now;
                s.Spotlight=false;
                return;
            }
            if((s.Spotlight || s.Streak>=2) && s.Now-previousSlow>=600) previousSlow=s.SlowAt=s.Now;
            if(s.Rule==MarketRule.Payback && Payback(hit)) return;
            if(hit.Cause==Technique.Drum || hit.Cause==Technique.Bite ||
               (s.Rule==MarketRule.Pouch && hit.Cause==Technique.Duet)) { SecondBeat(hit); return; }
            if(s.Streak<3 && Chain(hit)) return;
            Prepare();
        }

        bool Chain(Impact hit)
        {
            var s=State;
            choices.Clear();
            if(firstEvent && s.Stage==0 && hit.Order==0 && hit.To>=0 && hit.Delta<0) {
                firstEvent=false;
                s.Cue=SealCue.Guest;
                Consider(hit.To,s.Players[hit.To].LastSeal);
            } else if(firstEvent && s.Rule==MarketRule.Twin && hit.Cause==Technique.Duet) {
                firstEvent=false;
                s.Cue=SealCue.Twin;
                Consider(hit.From,s.Players[hit.From].LastSeal);
            } else if(hit.Cue==SealCue.Twin && hit.Order==1) {
                int partner=s.Hits[s.Hits.Count-2].Partner;
                s.Cue=SealCue.Twin;
                Consider(partner,s.Players[partner].LastSeal);
            } else {
                // Both targets get a chance to react, including when a full health bar
                // absorbed the second beat. A seal appears only once in this lottery.
                if(Technique.IsExtra(hit.Cause)) ConsiderReactions(s.Hits[s.Hits.Count-2]);
                ConsiderReactions(hit);
            }
            if(choices.Count==0) { s.Cue=SealCue.None; return false; }
            int pick=choices[fortune.Pick(choices.Count)];
            used |= 1<<pick;
            s.Actor=pick/6;
            s.Cause=pick%6;
            s.Partner=-1;
            s.PartnerVerb=0;
            s.Verb=0;
            s.Spotlight=false;
            s.Streak++;
            s.TargetAt=s.PhaseTicks+Technique.Windup(s.Cause,false,s.Cue);
            switch(s.Cause) {
                case 0: case 2: target=fortune.Pick(s.Count+1)-1; value=s.Cause==0?-2:-4; break;
                case 1: case 4: target=fortune.Pick(s.Count); value=s.Cause==1?2:4; break;
                case 3: target=(s.Actor+1+fortune.Pick(s.Count-1))%s.Count; value=2; break;
                default:
                    // The original blow and a return blow can each cause an
                    // apology. Resolve it against the right aggressor.
                    var previous=Technique.IsExtra(hit.Cause)?s.Hits[s.Hits.Count-2]:hit;
                    target=previous.From==s.Actor?previous.To:hit.To;
                    value=2;
                    break;
            }
            s.Healing=value>0;
            s.Double=false;
            return true;
        }
        void ConsiderReactions(Impact hit)
        {
            if(hit.To>=0 && hit.Delta!=0) {
                if(hit.Delta<0) { Consider(hit.To,0); Consider(hit.To,1); }
                else { Consider(hit.To,2); Consider(hit.To,3); }
            }
            if(hit.From>=0) {
                if(hit.To<0 && hit.Delta>0) Consider(hit.From,4);
                if(hit.To>=0 && hit.From!=hit.To && hit.Delta<0) Consider(hit.From,5);
            }
        }
        void Consider(int seat,int seal)
        {
            int index=seat*6+seal;
            if(State.Players[seat].Has(seal) && (used & (1<<index))==0 && !choices.Contains(index)) choices.Add(index);
        }
    }
}
