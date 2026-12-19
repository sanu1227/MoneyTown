using System;

namespace Sillyeok
{
    // One public entry per revealed round. Never record seeds, future draws,
    // decisions, gestures, names or transport credentials.
    [Serializable]
    public sealed class RoundStart
    {
        public int Rule, Team, Charge;
        public int[] Stamps;

        public static RoundStart Record(Frame s) => new RoundStart {
            Rule=s.Rule,Team=s.Team,Charge=s.Charge,Stamps=Array.ConvertAll(s.Players,p=>p.LastSeal)
        };

        // Current player seals are the union of the new seals on these slips.
        // An impossible history could otherwise make the sampling loop unbounded.
        public static bool Valid(Frame s)
        {
            if(s==null || (uint)s.Stage>2 || s.Players==null || s.Count<2 || s.Count>4 ||
                s.Starts==null || s.Starts.Count!=s.Stage+1) return false;
            for(int stage=0;stage<=s.Stage;stage++) {
                var slip=s.Starts[stage];
                if(slip==null || !MarketRule.Allowed(stage,slip.Rule) || slip.Team<1 ||
                   (slip.Rule==MarketRule.Payback && !s.AllowPayback) ||
                    slip.Team>20*s.Count || (uint)slip.Charge>s.Capacity ||
                    slip.Stamps==null || slip.Stamps.Length!=s.Count) return false;
                if(stage==0 && (slip.Team!=20*s.Count || slip.Charge!=0)) return false;
            }
            var current=s.Starts[s.Stage];
            if(current.Rule!=s.Rule || (s.Phase==Phase.Draw &&
                (s.Team!=current.Team || s.Charge!=current.Charge))) return false;
            for(int seat=0;seat<s.Count;seat++) {
                int mask=0;
                var player=s.Players[seat];
                for(int stage=0;stage<=s.Stage;stage++) {
                    int stamp=s.Starts[stage].Stamps[seat];
                    if((uint)stamp>=6 || (mask&(1<<stamp))!=0) return false;
                    mask|=1<<stamp;
                }
                if(player==null || mask!=player.Seals || current.Stamps[seat]!=player.LastSeal) return false;
            }
            return true;
        }

        // Reconstruct a pre-fight odds input even if the reconnecting player
        // missed the entire draw window. Nothing from the ongoing fight leaks in.
        public static Match.RoundOdds Estimate(Frame s,int stage)
        {
            if(!Valid(s) || stage<0 || stage>s.Stage) throw new ArgumentException("Unknown round opening");
            var slip=s.Starts[stage];
            var opening=new Frame {
                Phase=Phase.Draw, Stage=stage, Team=slip.Team, Rule=slip.Rule, Charge=slip.Charge,
                AllowPayback=s.AllowPayback, Turns=s.Turn==null?Array.Empty<TurnState>():new[]{new TurnState {Expanded=s.Turn.Expanded,Level=s.Turn.Level,Gold=s.Turn.Gold}},
                Enemy=Technique.Health(stage,s.Count), Players=new Fighter[s.Count]
            };
            for(int i=0;i<s.Count;i++) {
                var p=opening.Players[i]=new Fighter{Hero=s.Players[i].Hero,LastSeal=slip.Stamps[i]};
                for(int j=0;j<=stage;j++) p.Seals|=1<<s.Starts[j].Stamps[i];
            }
            return new Match.RoundOdds(opening);
        }
    }
}
