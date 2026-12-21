using System;

namespace Sillyeok
{
    // A resolved fight, with the actual remaining health of enemies who
    // escaped. No future route sign, combat seed, name or room identifier.
    [Serializable]
    public struct NightFinish
    {
        public NightHighlight Hit;
        public int From,By,Cause,Team,Left,Prior,Score,Aid;
        // For a parade, a hit in either direction can cross the same finish
        // line. Keep the relevant pool just before this impact (after any aid).
        public int PoolBefore;
        public bool Double;

        public int Key => Hit.Key;
        public bool Won => Team>0;
        public bool Boss => Key%4==3;
        public bool Escaped => Won && Left>0;
        public int Stage(NightState n) => 4*n.Zones[Key/4]+Key%4;
        public int Attacker(NightState n) => By==0?Stage(n):NightState.StreetArt(Stage(n),By-1);
        public StreetGoal Goal(NightState n) => n.GoalAt(Key/4,Key%4);
        public bool FinishedJob(NightState n) => Won && !Boss && Score==n.NeedAt(Key);

        public static NightFinish Read(Frame s)
        {
            if(s?.Night==null || s.Turn==null || (s.Phase!=Phase.Replay && s.Phase!=Phase.Result) ||
                s.Latest==null) return default;
            var n=s.Night;
            var h=s.Latest;
            var row=new NightFinish {
                From=h.From, Cause=h.Cause, Team=s.Team, Left=s.Enemy, Aid=h.Aid, Double=h.Double
            };
            row.Hit.Remember(s,h);
            if(!n.Boss) {
                var pack=n.Pack;
                row.By=pack.Trail[pack.Trail.Count-1].By+1;
                row.Left=pack.Total;
                if(n.Parade>0) row.PoolBefore=(h.To<0?row.Left:row.Team)-h.Delta;
                row.Prior=n.Progress(n.BeforeContact(h.At),n.SignBefore);
                row.Score=n.Progress(pack.Gone,n.SignScore);
            }
            return row;
        }
    }

    public sealed partial class Match
    {
        NightFinish[] finishes;
        int finished;

        void CloseFightRecord()
        {
            var s=State;
            if(trialHits!=null || s.Turn==null || s.Night.IsRehearsal) return;
            finishes??=new NightFinish[24];
            finishes[finished++]=NightFinish.Read(s);
        }

        // During the trip the client has the replay frame for each fight.
        // Send the entire register only once the team has reached the result.
        void PublishFinishes()
        {
            if(State.Night.IsRehearsal || finished==0) return;
            Array.Resize(ref finishes,finished);
            State.Night.Finishes=finishes;
        }
    }

    public sealed partial class NightState
    {
        public NightFinish[] Finishes=Array.Empty<NightFinish>();

        internal bool ValidFinishes(Frame s)
        {
            if(Finishes==null || Finishes.Length==0) return true;
            if(Rehearsal || s.Phase!=Phase.Result || s.Turn==null || Finishes.Length!=Played) return false;
            int index=0,last=0,turns=0;
            for(int key=0;key<=Key;key++) {
                if((Visited&(1<<key))==0) continue;
                var row=Finishes[index++];
                var h=row.Hit;
                if(row.Key!=key || row.Won!=(WinnerAt(key)==1) || h.At<=last || !Actor(row.From) ||
                    !ValidMoment(s,h,row.From) || !Action(row.Cause,row.Cause==Technique.NightSpecial?-1:row.From,
                        h.Partner-1,h.Order,row.Double) || h.Before || h.Count!=1 ||
                    h.Delta< -s.MaxTeam || h.Delta>s.MaxTeam || (uint)row.Team>s.MaxTeam ||
                    (uint)row.Left>HealthAt(key,s.Count) || (!row.Won && row.Left==0) ||
                    (uint)row.Aid>3 || row.Aid>0 && (h.To<0 || h.Delta>0)) return false;
                if(NightScratch.Is(h.Source-1) && (row.Cause!=Technique.NightEffect || row.Aid!=Scratch.Aid ||
                    (h.To<0?row.Left:row.Team)!=Scratch.Left)) return false;
                if(row.Goal(this)>=StreetGoal.Relay) {
                    int cap=h.To<0?HealthAt(key,s.Count):s.MaxTeam;
                    if(row.PoolBefore<=0 || row.PoolBefore>cap ||
                        row.PoolBefore+h.Delta!=(h.To<0?row.Left:row.Team)) return false;
                } else if(row.PoolBefore!=0) return false;
                // A parade may end on a nonlethal hit to a friend, or a
                // heal for either side. Older roads keep their exact rules.
                if(row.Escaped && row.Goal(this)>=StreetGoal.Relay) {
                    if(!NightParade.Exit(row.Goal(this),row) ||
                        h.To>=0 && h.Delta<0 && row.Team-h.Delta>s.MaxTeam) return false;
                } else if(row.Won && h.To>=0) {
                    if(h.Delta<=0 || row.Goal(this)!=StreetGoal.Tug || !row.Escaped ||
                        row.Score-row.Prior!=1 || h.Delta>row.Team) return false;
                } else if(h.Delta>=0 || row.Won!=(h.To<0) || -h.Delta<=h.Spill) return false;
                bool instant=BlackTicket.Ends(h.Ticket);
                if(instant && (row.Cause!=Technique.Overtime || row.Won!=(h.Ticket==BlackTicket.Finish))) return false;
                if(row.Cause==Technique.Overtime && (row.Aid!=0 || row.Escaped || h.Spill!=0 || h.Delta>=0 ||
                    h.Source!=0 || h.Ride!=0 || h.Tape!=0 || h.Combo!=0)) return false;
                if(row.Boss) {
                    if(row.By!=0 || row.Prior!=0 || row.Score!=0 || row.Escaped) return false;
                } else {
                    int need=NeedAt(key);
                    if((uint)row.By>UnitCount(row.Goal(this)) || (row.From<0)!=(row.By>0) ||
                        (uint)row.Score>need || (uint)row.Prior>=need ||
                        row.Escaped && row.Score!=need || !row.Won && row.Score==need) return false;
                }
                turns+=h.Turn;
                last=h.At;
            }
            return turns==s.Turn.Draws && Finishes[index-1].Equals(NightFinish.Read(s));
        }
    }
}
