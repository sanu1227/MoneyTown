using System;
using System.Threading;

namespace Sillyeok
{
    public sealed partial class Match
    {
        // Advance through time with no input, using precisely the same impact
        // resolver as a live player. Keeping slow-motion ticks preserves the
        // measured duration and the wall-clock highlights of a real run.
        internal void NextNightBeat()
        {
            var s=State;
            if(night==null) throw new InvalidOperationException("expedition only");
            if(s.Phase==Phase.Draw) s.Now=s.Since+s.DrawTicks-1;
            else if(s.Phase==Phase.Replay) s.Now=s.Since+s.Night.Replay-1;
            else if(s.Phase==Phase.Fight) {
                SkipToAction();
                while(s.Now-s.SlowAt<22 && s.PhaseTicks+1<s.TargetAt) Tick();
                int wait=s.TargetAt-s.PhaseTicks-1;
                if(wait>0) { s.Now+=wait; s.PhaseTicks+=wait; }
                while(s.Now+1-s.SlowAt<22 && (s.Now+1-s.SlowAt)%2==1) Tick();
            }
            Tick();
        }

        public sealed class NightOdds
        {
            public const int Samples=2048, Runs=192;
            readonly NightState opening;
            readonly int[] heroes;
            readonly int rule,team;
            readonly bool turns,expanded,gold;
            readonly int level;
            public readonly int Key;
            public readonly string RunId;
            public NightOdds(Frame view)
            {
                if(view?.Night==null || view.Phase!=Phase.Draw) throw new ArgumentException("night intro only");
                heroes=Array.ConvertAll(view.Players,p=>p.Hero);
                turns=view.Turn!=null;
                gold=view.Turn?.Gold??false;
                expanded=view.Turn?.Expanded??false; level=view.Turn?.Level??0;
                rule=view.Rule; team=view.Team;
                opening=view.Night.Snapshot();
                Key=opening.Key; RunId=opening.Id;
            }

            public readonly struct Result
            {
                public readonly int Wins, Escapes, Battles, Trials;
                public int WinPercent => (100*Wins+Battles/2)/Battles;
                public int HomePercent => (100*Escapes+Trials/2)/Trials;
                public Result(int win,int home,int samples,int runs)
                {
                    Wins=win; Escapes=home; Battles=samples; Trials=runs;
                }
            }

            internal Match Trial(uint seed)
            {
                var n=opening.Snapshot();
                var trial=new Match(seed,heroes,true,false,n);
                if(turns) trial.WithTurns(false,level,expanded,gold,opening.Stunts,opening.MixedGear,opening.Signals,opening.Party,opening.Carries,opening.Traffic,opening.Clauses,opening.Waiver,opening.Armbands,opening.Taped,opening.Visitors,opening.Habits,opening.Detours,opening.Recipes,opening.Masks,opening.Ribbons,opening.Booths,opening.Transfers,opening.Tandems,opening.Bonuses,opening.Parades,opening.Rescues,opening.Drinks,opening.Charms,opening.Dodges,opening.Kicks,opening.Tunes,opening.Scratches);
                var s=trial.State;
                trial.SetRound(n.Boss?2:n.Round==0?0:1,rule);
                s.Team=team;
                s.Charge=n.EntryCharge;
                s.Enemy=s.MaxEnemy=n.Health(s.Count);
                trial.night.Start();
                return trial;
            }
            public Result Simulate(int samples=Samples,int runs=Runs) =>
                Simulate(CancellationToken.None,samples,runs);

            internal Result Simulate(CancellationToken token,int samples=Samples,int runs=Runs)
            {
                if(samples<1 || samples>100000 || runs<1 || runs>samples) throw new ArgumentOutOfRangeException();
                int wins=0,escapes=0;
                for(int i=0;i<samples;i++) {
                    token.ThrowIfCancellationRequested();
                    uint seed=unchecked((uint)(i+1)*2654435761u ^ 0x26f072b9u);
                    var match=Trial(seed); var s=match.State;
                    do match.NextNightBeat(); while(s.Phase!=Phase.Replay);
                    if(s.Enemy==0) wins++;
                    if(i>=runs || opening.LastFight) continue;
                    while(s.Phase!=Phase.Result) match.NextNightBeat();
                    if(s.Won) escapes++;
                }
                return opening.LastFight?new Result(wins,wins,samples,samples):new Result(wins,escapes,samples,runs);
            }
        }
    }
}
