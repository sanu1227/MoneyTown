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
    }

    public sealed class Match
    {
        public readonly Frame State = new Frame();
        readonly DrawBag fortune, tickets;
        readonly DrawBag[] feet;
        readonly int[] schedule, hands;
        int next, used, value, target, enemyMoves, previousSlow = -999;
        int doubleAt;
        Moment candidate;
        readonly List<Moment> highlights=new List<Moment>(3);
        readonly List<int> choices = new List<int>(8);
        static readonly int[] CentersX = { 366, 252, 1182, 1348 };
        static readonly int[] CentersY = { 727, 433, 727, 433 };
        // Keep smaller parties on both sides of the ring, even when both pick left-side heroes.
        int StartingSpot(int seat) => State.Count==4 ? State.Players[seat].Hero :
            seat==0 ? 0 : seat==1 ? 2 : State.Players[seat].Hero==1 ? 1 : 3;
        static readonly int[] Health = { 6, 8, 12 };

        public Match(uint seed, params int[] heroes)
        {
            if (heroes == null || heroes.Length < 2 || heroes.Length > 4) throw new ArgumentException("2~4 players");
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
            State.Team=State.MaxTeam=20*State.Count;
            Begin(0);
        }

        void Begin(int stage)
        {
            var s=State;
            s.Stage=stage;
            s.Rule=stage==0 ? 0 : 2*stage-1+fortune.Pick(2);
            s.Enemy=s.MaxEnemy=Health[stage]*s.Count;
            s.Frenzy=false;
            s.Favorite=-1;
            s.Hits.Clear();
            s.Spotlight=false;
            s.Double=s.Healing=false;
            // Each stage hides one double ticket among its 3rd to 6th basic draws.
            doubleAt=s.BasicCount+3+tickets.Pick(4);
            s.SlowAt=-999;
            s.Phase=Phase.Draw;
            s.Since=s.Now;
            s.PhaseTicks=0;
            next=schedule.Length;
            enemyMoves=0;
            for(int i=0; i<s.Count; i++) {
                var f=s.Players[i];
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
        }

        // Inputs immediately move the fighter and perform a gesture. A command never creates
        // an extra draw, delays an enemy or consumes randomness from the outcome stream.
        public bool Press(int seat, int verb)
        {
            var s=State;
            if(s.Phase!=Phase.Fight || seat<0 || seat>=s.Count || verb<1 || verb>8) return false;
            var f=s.Players[seat];
            if(s.Now-f.MoveAt<7) return false;
            Move(seat,verb);
            f.Inputs++;
            if(hands[seat]==0) hands[seat]=verb;
            if(s.Actor==seat && s.Cause==-1) { s.Verb=verb; hands[seat]=0; }
            return true;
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
            s.Now++;
            if(s.Phase==Phase.Replay) {
                if(s.Age>=Frame.ReplayTicks) {
                    if(s.Team==0 || s.Stage==2) {
                        s.Won=s.Enemy==0;
                        s.Phase=Phase.Result;
                        s.Since=s.Now;
                        s.Moments.AddRange(highlights);
                        s.PresentAward(tickets);
                    } else Begin(s.Stage+1);
                }
                return;
            }
            if(s.Phase==Phase.Draw) {
                if(s.Age>=Frame.IntroTicks) {
                    s.Phase=Phase.Fight;
                    s.Since=s.Now;
                    if(s.Rule==2) s.Favorite=fortune.Pick(s.Count);
                    Prepare();
                }
                return;
            }
            // One brief synchronized slowdown per 30s. Input and room clocks keep running.
            if(s.Rule==2 && s.Age%(Frame.Rate*5)==0) s.Favorite=fortune.Pick(s.Count);
            if(s.Now-s.SlowAt<22 && (s.Now-s.SlowAt)%2==1) return;
            s.PhaseTicks++;
            if(s.PhaseTicks<s.TargetAt) return;
            Resolve();
        }

        void Prepare()
        {
            var s=State;
            used=0;
            s.Roll++;
            s.Streak=0;
            s.Cause=-1;
            s.Verb=0;
            s.Double=s.Healing=false;
            if(s.PhaseTicks>=Frame.Limit) {
                s.Actor=-1;
                s.Cause=6;
                target=fortune.Pick(2)==0 ? -1 : fortune.Pick(s.Count);
                value=-(target<0?s.Enemy:s.Team);
                s.Spotlight=true;
                s.TargetAt=s.PhaseTicks+32;
                return;
            }
            if(next==schedule.Length) {
                for(int i=0;i<schedule.Length;i++) schedule[i]=i-1;
                for(int i=schedule.Length-1;i>0;i--) {
                    int j=fortune.Pick(i+1), tmp=schedule[i];
                    schedule[i]=schedule[j];
                    schedule[j]=tmp;
                }
                next=0;
            }
            s.Actor=schedule[next++];
            if(s.Actor>=0) {
                s.Verb=hands[s.Actor];
                hands[s.Actor]=0;
            }
            int face=1+fortune.Pick(10);
            bool own=face>=7 && face<=9;
            bool hitsPlayers=(s.Actor>=0)==own;
            target=hitsPlayers?fortune.Pick(s.Count):-1;
            value=(face>=9?1:-1)*(1+fortune.Pick(2))*(s.Actor<0?s.Count:2);
            bool opener=s.Actor<0 && enemyMoves++==0 && s.Rule==4;
            if(opener) value*=3;
            // Avoid a sixfold first strike. Only the base action can consume the ticket.
            if(s.BasicCount+1==doubleAt) {
                if(opener) doubleAt++;
                else { s.Double=true; value*=2; }
            }
            s.Healing=value>0;
            s.Spotlight=s.Double || face==10 || (face==8 && s.Actor>=0) || opener;
            s.TargetAt=s.PhaseTicks+(s.Spotlight?38:17);
        }

        void Resolve()
        {
            var s=State;
            if(s.Cause==-1 && target>=0 && s.Rule==2) target=s.Favorite;
            if(s.Cause==-1) {
                s.BasicCount++;
                if(s.Actor>=0 && s.Verb==0 && s.Now-s.Players[s.Actor].MoveAt>10) Move(s.Actor,0);
            }
            if(s.Frenzy && value<0 && s.Cause>=0 && s.Cause<6) value*=2;
            if(s.Rule==1 && value>0) value*=2;
            int before=target<0?s.Enemy:s.Team;
            int after=Math.Max(0,Math.Min(target<0?s.MaxEnemy:s.MaxTeam,before+value));
            int delta=after-before;
            if(target<0) s.Enemy=after; else s.Team=after;
            if(s.Rule==3 && s.Enemy*2<=s.MaxEnemy) s.Frenzy=true;
            if(s.Actor>=0 && s.Cause!=6) {
                var a=s.Players[s.Actor];
                if(s.Stage==2 && target<0 && delta>0) a.HealedTiger=true;
                if(s.Double && (target<0 ? delta>0 : delta<0)) a.DoubleBlunder=true;
                if(delta>0) {
                    if(target<0) a.EnemyHeal+=delta; else a.Saved+=delta;
                } else {
                    if(target<0) a.Dealt-=delta; else a.Friendly-=delta;
                }
                if(s.Cause>=0) a.Triggers++;
            }
            var hit=new Impact {From=s.Actor,To=target,Delta=delta,Cause=s.Cause,At=s.Now,Root=s.Roll,Order=s.Streak,Verb=s.Verb,Focus=s.Spotlight?1:0,Double=s.Double};
            if(s.Hits.Count==12) s.Hits.RemoveAt(0);
            s.Hits.Add(hit);
            if(hit.Order==0) candidate=new Moment();
            candidate.Append(s,hit);
            if(highlights.Count==s.Stage) highlights.Add(candidate);
            else if(candidate.Score>highlights[s.Stage].Score) highlights[s.Stage]=candidate;
            s.Best=Math.Max(s.Best,s.Streak+1);
            if(after==0) {
                s.Phase=Phase.Replay;
                s.Since=s.Now;
                s.Spotlight=false;
                return;
            }
            if((s.Spotlight || s.Streak>=2) && s.Now-previousSlow>=600) previousSlow=s.SlowAt=s.Now;
            if(delta!=0 && s.Streak<3 && Chain(hit)) return;
            Prepare();
        }

        bool Chain(Impact hit)
        {
            var s=State;
            choices.Clear();
            if(hit.To>=0) {
                if(hit.Delta<0) { Consider(hit.To,0); Consider(hit.To,1); }
                else { Consider(hit.To,2); Consider(hit.To,3); }
            }
            if(hit.From>=0) {
                if(hit.To<0 && hit.Delta>0) Consider(hit.From,4);
                if(hit.To>=0 && hit.From!=hit.To && hit.Delta<0) Consider(hit.From,5);
            }
            if(choices.Count==0) return false;
            int pick=choices[fortune.Pick(choices.Count)];
            used |= 1<<pick;
            s.Actor=pick/6;
            s.Cause=pick%6;
            s.Verb=0;
            s.Spotlight=false;
            s.Streak++;
            s.TargetAt=s.PhaseTicks+10;
            switch(s.Cause) {
                case 0: case 2: target=fortune.Pick(s.Count+1)-1; value=s.Cause==0?-2:-4; break;
                case 1: case 4: target=fortune.Pick(s.Count); value=s.Cause==1?2:4; break;
                case 3: target=(s.Actor+1+fortune.Pick(s.Count-1))%s.Count; value=2; break;
                default: target=hit.To; value=2; break;
            }
            s.Healing=value>0;
            s.Double=false;
            return true;
        }
        void Consider(int seat,int seal)
        {
            int index=seat*6+seal;
            if(State.Players[seat].Has(seal) && (used & (1<<index))==0) choices.Add(index);
        }
    }
}
