using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    sealed class SealSample
    {
        internal int Repeat,Unique,Same,First,Champions,Triggers;
        internal readonly int[,] Frequency=new int[4,6];
        internal int Open(Frame s)
        {
            int types=0,slip=0;
            foreach(int seal in s.Starts[0].Stamps) {
                types|=1<<seal;
                slip=slip*6+seal;
            }
            for(int i=0;i<s.Count;i++) Frequency[i,s.Players[i].LastSeal]++;
            int different=NightCatalog.Bits(types);
            if(different<s.Count) Repeat++;
            if(different==1) Same++;
            Unique+=different;
            return slip;
        }

        internal void Finish(Match match)
        {
            var s=match.State;
            int limit=30000;
            while(s.Phase!=Phase.Result && --limit>0) {
                if(s.Picking)
                    for(int i=0;i<s.Count;i++) Check(match.Stamp(i,s.Turn.Id,5+(s.Turn.Id+i)%4),"quick input");
                match.Tick();
            }
            Check(limit>0 && RoundStart.Valid(s),"all issued seals kept");
            if(s.Stage>0) First++;
            if(s.Won) Champions++;
            foreach(var p in s.Players) Triggers+=p.Triggers;
        }
    }

    // Use the same start, actions and difficulty for each pair. The first
    // draw has its own stream and must not move any later RNG if it stands.
    static void CheckSealDeals(int deals,int played)
    {
        if(deals<5000 || deals>2000000 || played<0 || played>deals)
            throw new ArgumentOutOfRangeException(nameof(deals));
        for(int count=2;count<=4;count++) {
            var heroes=Heroes(count);
            var prior=new SealSample();
            var now=new SealSample();
            int changed=0,paired=0;
            bool estimated=false;
            for(int k=0;k<deals;k++) {
                uint seed=unchecked(0x3e0866e9u+(uint)k*0x6215f887u);
                var old=new Match(seed,heroes);
                var next=Match.ForRoom(seed,heroes,true,spread:true);
                Frame a=old.State,b=next.State;
                int earlier=prior.Open(a),actual=now.Open(b);
                Check(a.Rule==b.Rule && RoundStart.Valid(b),"same opening rule and valid seals");
                if(earlier!=actual) {
                    changed++;
                    Check(a.Starts[0].Stamps.Distinct().Count()<count,"distinct openings remain intact");
                }
                if(k>=played && k>=32) continue;
                old.WithTurns(true);
                next.WithTurns(true);
                if(k<32) {
                    var legacy=Match.ForRoom(seed,heroes,true).WithTurns(true);
                    Check(Wire.Encode(a)==Wire.Encode(legacy.State),"unchanged legacy deal");
                    if(count==4) {
                        var solo=new PracticeRound(seed,k%4,turns:true);
                        Check(solo.State.Starts[0].Stamps.SequenceEqual(b.Starts[0].Stamps),"seat-independent opening");
                    }
                }
                if(!estimated && earlier!=actual) {
                    estimated=true;
                    var forecast=new Match.RoundOdds(b).Simulate();
                    Check(forecast.Equals(RoundStart.Estimate(b,0).Simulate()),"rejoin forecast");
                }
                if(k>=played) continue;
                prior.Finish(old);
                now.Finish(next);
                if(earlier==actual && paired<48) {
                    Check(Wire.Encode(a)==Wire.Encode(b),"identical final state without a changed seal");
                    paired++;
                }
            }
            Check(estimated && now.Repeat>0 && now.Repeat*10<prior.Repeat*6,"one retry and legal repeats");
            for(int i=0;i<count;i++) for(int j=0;j<6;j++) {
                int delta=Math.Abs(now.Frequency[i,j]-deals/6);
                Check(delta<3*Math.Sqrt(deals),"all six seals at each seat");
            }
            Console.WriteLine($"QUICK_SEALS seats={count} n={deals} changed={changed} identical={paired} "+
                $"repeat={prior.Repeat}->{now.Repeat} same={prior.Same}->{now.Same} types={prior.Unique}->{now.Unique} "+
                $"played={played} first={prior.First}->{now.First} winners={prior.Champions}->{now.Champions} "+
                $"triggers={prior.Triggers}->{now.Triggers}");
        }
    }
}
