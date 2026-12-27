using System;
using System.Globalization;
using System.Threading;

namespace Sillyeok
{
    // Faces are in seeded roll order. Both the fight and the odds board use these weights.
    public readonly struct ActionOdds
    {
        public const int Faces=10;
        public readonly int Attack,Misfire,Heal,Gift;
        public static readonly ActionOdds Standard=new ActionOdds(6,2,1);
        static readonly ActionOdds Tangled=new ActionOdds(4,4,1);
        static readonly ActionOdds Medicine=new ActionOdds(5,1,2);

        ActionOdds(int attack,int misfire,int heal)
        {
            Attack=attack; Misfire=misfire; Heal=heal;
            Gift=Faces-attack-misfire-heal;
        }

        // Only the team's ordinary moves and duets use a market variant.
        // A rival's basic draw still reads the standard table from its own side.
        public static ActionOdds ForTeam(int rule) =>
            rule==MarketRule.Knot?Tangled:rule==MarketRule.Tonic?Medicine:Standard;
        public bool OwnSide(int face) => face>Attack && face<=Faces-Gift;
        public bool Heals(int face) => face>Attack+Misfire;
        public static int Percent(int faces) => 100*faces/Faces;

        // Exactly one face makes the rival hit itself, including each separate drum beat.
        public static int RivalSides(int stage) => stage==0?2:4;
        public static int SelfHitPercent(int stage) => 100/RivalSides(stage);
    }

    public sealed partial class Match
    {
        readonly Impact[] trialHits;
        int trialEvents;

        // Copy only public opening information. Never retain a live Frame, hidden ticket,
        // random generator or pending action. All seats sample the same independent stream.
        public sealed class RoundOdds
        {
            public const int Trials=4096;
            public readonly int Stage,Rule,Team,Charge;
            readonly int[] heroes,seals,newest;
            readonly bool allowPayback,turns,expanded,gold;
            readonly int level;

            // A tournament ends in exactly one round. Events can overlap, but
            // each counts at most once in the opening round of each simulation.
            public readonly struct Forecast
            {
                public readonly int Stage,Rule,Wins,Finalists,Titles;
                public readonly int Attacks,Misfires,Saves,Gifts,Duets,Doubles;
                public readonly int PaidDamage,PaidHeal,PaidBoth;

                internal Forecast(int stage,int rule,int wins,int finalists,int titles,int[] events,int[] paid)
                {
                    Stage=stage; Rule=rule; Wins=wins; Finalists=finalists; Titles=titles;
                    Attacks=events[0]; Misfires=events[1]; Saves=events[2]; Gifts=events[3];
                    Duets=events[4]; Doubles=events[5];
                    if(paid!=null) {
                        PaidBoth=paid[Technique.ReturnDamage|Technique.ReturnHeal];
                        PaidDamage=paid[Technique.ReturnDamage]+PaidBoth;
                        PaidHeal=paid[Technique.ReturnHeal]+PaidBoth;
                    } else PaidDamage=PaidHeal=PaidBoth=0;
                }

                // 0..2 = eliminated at the specified stage, 3 = champions.
                public int FinishCount(int place)
                {
                    if((uint)place>3) throw new ArgumentOutOfRangeException(nameof(place));
                    if(place<Stage) return 0;
                    if(place==3) return Titles;
                    if(place==Stage) return Trials-Wins;
                    return place==1?Wins-Finalists:Finalists-Titles;
                }
            }

            public RoundOdds(Frame opening)
            {
                if(opening==null || opening.Phase!=Phase.Draw || opening.Players==null ||
                   opening.Count<2 || opening.Count>4 || !MarketRule.Allowed(opening.Stage,opening.Rule) ||
                   opening.Team<=0 || opening.Team>20*opening.Count || (uint)opening.Charge>opening.Capacity ||
                   opening.Enemy!=Technique.Health(opening.Stage,opening.Count))
                    throw new ArgumentException("A round opening is required",nameof(opening));
                turns=opening.Turn!=null;
                gold=opening.Turn?.Gold??false;
                expanded=opening.Turn?.Expanded??false; level=opening.Turn?.Level??0;
                allowPayback=opening.AllowPayback;
                Stage=opening.Stage;
                Rule=opening.Rule;
                Team=opening.Team;
                Charge=opening.Charge;
                // Future draws must have space for one new, non-duplicate seal.
                foreach(var p in opening.Players)
                    if(p==null || !p.ValidSeals(Stage)) throw new ArgumentException("Invalid opening seals",nameof(opening));
                heroes=Array.ConvertAll(opening.Players,p=>p.Hero);
                seals=Array.ConvertAll(opening.Players,p=>p.Seals);
                newest=Array.ConvertAll(opening.Players,p=>p.LastSeal);
            }

            public int CountWins() => Simulate().Wins;

            public Forecast Simulate() => Simulate(CancellationToken.None);

            internal Forecast Simulate(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                var trial=new Match(0x953ed69bu,heroes,true,allowPayback);
                if(turns) trial.WithTurns(false,level,expanded,gold);
                var s=trial.State;
                int wins=0,finalists=0,titles=0;
                var events=new int[6];
                var paid=Rule==MarketRule.Payback?new int[4]:null;
                for(int run=0;run<Trials;run++) {
                    if((run&15)==0) token.ThrowIfCancellationRequested();
                    // Only the public opening repeats. Later rules and seals are drawn
                    // afresh. Keep each survivor's real HP, charge and owned seals.
                    for(int i=0;i<seals.Length;i++) {
                        s.Players[i].Seals=seals[i];
                        s.Players[i].LastSeal=newest[i];
                    }
                    s.Team=Team;
                    s.Charge=Charge;
                    s.Now=s.BasicCount=s.Roll=0;
                    trial.previousSlow=-999;
                    trial.trialEvents=0;
                    s.Turn?.Reset(s.Count,true);
                    trial.SetRound(Stage,Rule);
                    while(true) {
                        s.Now=s.Since+Frame.IntroTicks-1;
                        do {
                            if(s.Between) trial.SkipToAction();
                            trial.Tick();
                        } while(s.Phase==Phase.Fight);
                        if(s.Stage==Stage) {
                            for(int i=0;i<events.Length;i++) events[i]+=(trial.trialEvents>>i)&1;
                            if(paid!=null) paid[s.Repaid]++;
                        }
                        if(s.Stage==2) finalists++;
                        if(s.Enemy!=0) break;
                        if(s.Stage==Stage) wins++;
                        if(s.Stage==2) { titles++; break; }
                        s.Now+=Frame.ReplayTicks;
                        trial.Begin(s.Stage+1);
                    }
                }
                return new Forecast(Stage,Rule,wins,finalists,titles,events,paid);
            }

            public static string Estimate(int wins)
            {
                if(wins<0 || wins>Trials) throw new ArgumentOutOfRangeException(nameof(wins));
                // Even an undefeated sample is not a promise about this fight.
                if(wins*1000<Trials) return "<0.1%";
                if(wins*1000>999*Trials) return ">99.9%";
                return (wins*100.0/Trials).ToString("0.#",CultureInfo.InvariantCulture)+"%";
            }
        }
    }
}
