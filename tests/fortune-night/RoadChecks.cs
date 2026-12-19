using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void CastRoads()
    {
        // Samples are chosen from complete, naturally rolled practice streets.
        // The same seed works in all four employee seats, for every gesture.
        var cast=new string[90];
        var score=new int[90];
        for(int z=0;z<30;z++) {
            for(uint seed=251001+(uint)z*3000; seed<251001+(uint)(z+1)*3000;seed++) {
                var practice=PracticeRound.StreetTrial(seed,0,z,1,true);
                var s=practice.State; var n=s.Night;
                while(s.Phase!=Phase.Result && s.Turn.Id<32) {
                    if(s.Picking) practice.Stamp(s.Turn.Id,5+s.Turn.Id%4);
                    practice.Tick();
                    var p=n.Crossing;
                    if(!p.Hit || p.At!=s.Now || !p.HasEffect || p.Delta==0 || p.Applied==0) continue;
                    int dir=NightRoad.Direction(n.Round,p.Face);
                    int wanted=n.Round==0?0:n.Round==1?z%2:2;
                    if(dir!=wanted) continue;
                    int id=z*3+n.Round;
                    int value=(p.Aim!=p.To?70:0)+(p.Applied==3?10:0)+(p.Delta<0?10:0)+Math.Abs(p.Delta);
                    if(value<=score[id]) continue;
                    score[id]=value;
                    cast[id]=$"CAST {id:D2} new Stop({seed},{z},{s.Turn.Id},{(p.To>=0?p.To:p.Across>=0?p.Across:0)}), unit {p.Unit} {p.Aim}->{p.To} hit {p.Delta} effect {p.Face} applied {p.Applied}";
                }
                if(seed%3000>=1075 && score.Skip(3*z).Take(3).All(x=>x>=10)) break;
            }
            foreach(string c in cast.Skip(3*z).Take(3)) Console.WriteLine(c);
        }
        Check(cast.All(x=>x!=null),"missing road scenes");
    }

    static void RoadTests(int rounds)
    {
        Check(rounds>0 && rounds<=100000,"road count");
        Check(NightRoad.Vehicles.Length==30 && NightRoad.Vehicles.Distinct().Count()==30,"road props");
        var vehicles=new int[90]; var started=new int[3]; var seen=new int[3];
        int[] types=new int[7], directions=new int[9];
        int redirects=0,end=0,own=0,paired=0,masked=0,flips=0,flown=0,seat=0;
        for(int step=0;step<3;step++) {
            var deck=Enumerable.Range(0,3).Select(i=>NightRoad.Weight(step,i)).ToArray();
            Check(deck.SequenceEqual(step==0?new[]{8,0,0}:step==1?new[]{6,2,0}:new[]{4,2,2}),"road odds");
        }
        foreach(int size in new[]{2,3,4}) {
            var routes=new NightRoutes(2509+(uint)size);
            int wins=0,prior=0;
            for(int i=0;i<rounds;i++) {
                uint seed=Seed(151003+size*100003+i);
                var route=routes.Next();
                int level=Shift.Order[i%6];
                bool party=i%5==0;
                var old=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,party:party,traffic:false);
                var back=old.State;
                while(back.Phase!=Phase.Result) old.NextNightBeat();
                Check(back.Night.Carries && !back.Night.Traffic && back.Night.Passes.Length==0 &&
                    back.Night.Valid(back),"0.24 full");
                var game=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,party:party);
                var s=game.State; var n=s.Night;
                int key=-1,raised=-1,guard=6000;
                while(s.Phase!=Phase.Result) {
                    if(--guard<0) throw new Exception("road progression");
                    if(i<10) Check(n.Valid(s),$"road state {size}/{seed}/{s.Now}/{n.Key}");
                    if(n.Key!=key) {
                        key=n.Key;
                        if(!n.Boss) started[n.Round]++;
                        Check(!n.Crossing.Seen && (!n.Boss || !n.Approaching),"no prior crossing in new street");
                        if(i<2 && !n.Boss) {
                            var before=Wire.Encode(s);
                            var trial=new Match.NightOdds(s).Trial(573);
                            Check(!ReferenceEquals(n.Passes,trial.State.Night.Passes),"independent predictions");
                            while(trial.State.Night.Key==key) trial.NextNightBeat();
                            Check(Wire.Encode(s)==before,"forecast kept original");
                        }
                    }
                    // Stop at the first intent too, even if the enemy opens a turn.
                    if(s.Between) game.SkipToAction();
                    if(n.Approaching) {
                        var p=n.Crossing;
                        Check(!n.Boss && p.Unit==n.Pack.Acting && NightRoad.Eligible(s) &&
                            n.Key!=raised && p.Start==s.Now && p.Root==s.Roll && !p.HasEffect && n.Valid(s),"approach");
                        raised=n.Key; seen[n.Round]++;
                        if(vehicles[3*n.Zone+n.Round]<1) {
                            var copy=Wire.Decode<Frame>(Wire.Encode(s)); var other=copy.Night;
                            Check(other.Valid(copy) && other.Crossing.Sealed,"telegraph only");
                            other.Passes[n.Round].Face=1;
                            Check(!other.Valid(copy),"no early prediction");
                            other.Passes[n.Round].Face=0;
                            other.Passes[n.Round].Unit=n.Units;
                            Check(!other.Valid(copy),"invalid driver");
                        }
                    }
                    game.NextNightBeat();
                    var hit=n.Crossing;
                    if(!hit.Hit || hit.At!=s.Now) continue;
                    Check(raised==n.Key && n.Valid(s) && hit.Matches(s.Latest) &&
                        s.Now-hit.Start>=NightRoad.Lead && n.Pack.Trail[^1].By==hit.Unit,
                        $"road landing {size} seed={seed} key={n.Key} now={s.Now}");
                    int index=3*n.Zone+n.Round;
                    vehicles[index]++;
                    if(hit.Aim!=hit.To) redirects++;
                    if(hit.To<0) own++;
                    if(!hit.HasEffect) {
                        Check(s.Team==0 || s.Enemy==0,"cancel on defeat"); end++; continue;
                    }
                    int dir=NightRoad.Direction(n.Round,hit.Face);
                    types[NightRoad.Effect(n.Zone,n.Round)]++;
                    directions[n.Round*3+dir]++;
                    if(dir==2) {
                        Check((hit.First(n.Round)<0)!=(hit.Second(n.Round)<0),"both sides");
                        paired++;
                    }
                    if(hit.Applied!=(dir==2?3:1)) masked++;
                    if(hit.To>=0) seat|=1<<hit.To;
                    if(s.Streak>0) flown++;
                    if(vehicles[index]<=3) {
                        var copy=Wire.Decode<Frame>(Wire.Encode(s)); var other=copy.Night;
                        Check(other.Valid(copy),"road replay");
                        ref var p=ref other.Passes[n.Round];
                        p.Aim=hit.Aim==-1?0:-1; Check(!other.Valid(copy),"false warning"); p.Aim=hit.Aim;
                        p.Delta++; Check(!other.Valid(copy),"false delta"); p.Delta--;
                        p.Across=hit.To; Check(!other.Valid(copy),"false side"); p.Across=hit.Across;
                        p.Face=9; Check(!other.Valid(copy),"invalid face"); p.Face=hit.Face;
                        p.Applied=4; Check(!other.Valid(copy),"invalid status"); p.Applied=hit.Applied;
                        Check(other.Valid(copy),"road state restored");
                        other.Passes=null;
                        Check(!other.Valid(copy),"missing roads");
                    }
                }
                Check(n.Valid(s) && n.Boss && n.Passes.Length==3 && !n.Approaching,"final roads");
                if(s.Won!=back.Won) flips++;
                if(s.Won) wins++;
                if(back.Won) prior++;
            }
            Console.WriteLine($"Traffic {size}p {wins}/{rounds} prior={prior}");
        }
        Check(vehicles.Sum()==seen.Sum() && directions.Sum()+end==seen.Sum(),"one pass per street");
        if(rounds>=75) Check(vehicles.All(n=>n>0) && types.All(n=>n>0) && seat==15 && paired>0 &&
            own>0 && redirects>0 && masked>0 && end>0,"road coverage");
        Console.WriteLine($"Roads {seen.Sum()}/{started.Sum()} streets · opportunities {string.Join('/',started)} launches {string.Join('/',seen)} · miss {redirects} enemy {own} terminal {end} both {paired} status alternative {masked} follow {flown} changed trips {flips}");
        Console.WriteLine($"Road effects {string.Join('/',types)} directions {string.Join('/',directions)}");
    }
}
