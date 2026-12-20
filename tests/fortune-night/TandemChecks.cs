using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTandem;

internal static partial class NightChecks
{
    static void CheckTandemTable()
    {
        var seen=new int[6];
        for(int i=0;i<10000;i++) seen[T.Pick(i)]++;
        Check(seen.SequenceEqual(new[]{7000,2000,800,198,1,1}) && seen.SequenceEqual(T.Weights) &&
            T.Names.Distinct().Count()==16 && T.Rules.Length==6 && T.Outcomes.Length==6,"casting weights");
        Check(T.Rate(3)=="1.98%" && T.Rate(4)=="0.01%" && T.Rate(5)=="0.01%","printed thresholds");
        var k=new NightKit(); var p=new NightKit();
        var all=Enumerable.Range(0,C.FormBase).Where(i=>C.Fits(4,i)).ToArray();
        Check(all.Length==48 && T.Id(k,p,0)==-1,"no first district duo");
        for(int leg=1;leg<6;leg++) {
            int slot=leg<3?4:leg==3?5:6;
            foreach(int a in all) foreach(int b in all) {
                k.Items[slot]=a; p.Items[slot]=b;
                Check(T.Id(k,p,leg)==NightWork.Department(a/14)*4+NightWork.Department(b/14),"trait mapping");
            }
        }
        int cases=0;
        for(int id=0;id<16;id++)
        for(int roll=0;roll<6;roll++)
        foreach(int amt in new[]{-4,4,-6,6})
        foreach(int aim in new[]{-1,0,1,2,3})
        foreach(bool away in new[]{false,true}) {
            int row=roll==3?id%4:id/4,col=roll==3?id/4:id%4;
            int target=roll==4?2:roll==5?0:row==0?-1:row==1?2:row==2?aim:away?-1:0;
            Check(T.Target(id,roll,0,2,aim,away)==target && T.Toss(id,roll)==(roll<4 && row==3),"target");
            int power=Math.Abs(amt);
            int normal=col==0?-(power+2):col==1?power+2:col==2?2*amt:target<0?-power:power;
            int value=roll==4?77:roll==5?-77:roll==1?-normal:roll==2?normal*2:normal;
            Check(T.Value(id,roll,target,amt)==value,"scripted output");
            cases++;
        }
        Console.WriteLine($"TANDEM_TABLE_OK traits={all.Length} pairs={all.Length*all.Length} scripts=16 faces=10000 cases={cases}");
    }

    static void CheckTandemWire(Frame s)
    {
        var copy=Wire.Decode<Frame>(Wire.Encode(s)); var n=copy.Night;
        Check(n.Valid(copy) && n.PairLog.SequenceEqual(s.Night.PairLog),"copy pair history");
        var all=n.PairLog;
        if(all.Length==0) return;
        n.Tandems=false; Check(!n.Valid(copy),"agreement missing"); n.Tandems=true;
        n.PairLog=all.Concat(new[]{all[0]}).ToArray();
        Check(!n.Valid(copy),"repeated pair"); n.PairLog=all;
        var a=all[0];
        void Invalid(TandemNote b,string what) {
            all[0]=b; Check(!n.Valid(copy),"corrupt cast "+what); all[0]=a;
        }
        var bad=a; bad.Key=3; Invalid(bad,"first boss");
        bad=a; bad.Key=copy.Night.Key+1; Invalid(bad,"future");
        bad=a; bad.At=copy.Now+1; Invalid(bad,"time");
        bad=a; bad.Id^=1; Invalid(bad,"trait");
        bad=a; bad.Lead=s.Count; Invalid(bad,"out of range");
        bad=a; bad.Mate=a.Lead; Invalid(bad,"alone");
        bad=a; bad.Result=6; Invalid(bad,"unknown outcome");
        bad=a; bad.Base=int.MinValue; Invalid(bad,"strength");
        bad=a; bad.Raw=0; Invalid(bad,"output");
        bad=a; bad.Aim=-2; Invalid(bad,"aim");
        bad=a; bad.Original=s.Count; Invalid(bad,"redirect");
        bad=a; bad.Unit=7; Invalid(bad,"unit");
        bad=a; bad.Spill=7; Invalid(bad,"splash");
        bad=a; bad.Left=-1; Invalid(bad,"negative health");
        bad=a; bad.Left=bad.Delta+bad.Spill; Invalid(bad,"zero at start");
        bad=a; bad.Aid=4; Invalid(bad,"advance heal");
        bad=a; bad.Blocked=-1; Invalid(bad,"defence");
        bad=a; bad.Overflow=513; Invalid(bad,"overflow");
        bad=a; bad.Delta=-s.MaxTeam-1; Invalid(bad,"underflow");
        Check(n.Valid(copy),"restore pair history");
    }

    static void CheckTandems(int per)
    {
        Check(per>0 && per<=100000,"tandem count");
        CheckTandemTable();
        var observed=new int[16];
        var faces=new int[6];
        var slots=new int[3];
        int checkedHits=0,machines=0,stunts=0,reroutes=0,splash=0,blocked=0,clinic=0,kos=0,skip=0;
        for(int count=2;count<=4;count++) {
            var maps=new NightRoutes(18486);
            int acts=0,got=0,won=0,oldWon=0,oldCount=0;
            var freq=new int[6];
            for(int run=0;run<per;run++) {
                uint seed=Seed(run+10294); int level=0;
                var route=maps.Next();
                Match New(bool current) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,level,tandems:current);
                var m=New(true); var s=m.State; var n=s.Night;
                var cohort=run<60?New(true):null;
                var archive=run<Math.Min(per,4000)?New(false):null;
                int guard=10000,districts=0;
                while(s.Phase!=Phase.Result && --guard>0) {
                    bool live=s.Phase==Phase.Fight;
                    if(s.Phase==Phase.Draw && run<4) {
                        var prev=n.PairLog.ToArray();
                        var copy=new Match.NightOdds(s).Trial(3271).State.Night;
                        Check(copy.Tandems && !ReferenceEquals(copy.PairLog,n.PairLog) &&
                            copy.PairLog.SequenceEqual(prev),"independent copies");
                        if(copy.PairLog.Length>0) copy.PairLog[0].Delta=int.MinValue;
                        Check(n.PairLog.SequenceEqual(prev),"simulation never changes active acts");
                    }
                    if(live) m.SkipToAction();
                    bool duet=live && s.Cause==Technique.Duet && s.Streak==0;
                    bool ready=duet && n.Leg>0 && !n.Boss && n.Dispensed && (districts&(1<<n.Leg))==0 &&
                        s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && !n.Mounted(s);
                    if(duet && !n.Dispensed) machines++;
                    if(duet && n.Mounted(s)) stunts++;
                    int size=n.PairLog.Length,leg=n.Leg;
                    if(duet) Check(ready==n.CanPair(s),"contact eligibility");
                    m.NextNightBeat();
                    cohort?.NextNightBeat();
                    if(cohort!=null) Check(n.PairLog.SequenceEqual(cohort.State.Night.PairLog) &&
                        s.Now==cohort.State.Now && s.Team==cohort.State.Team && s.Enemy==cohort.State.Enemy,"seeded duets");
                    Check(n.PairLog.Length==size+(ready?1:0),"one act on correct contact");
                    if(!ready) continue;
                    var a=n.PairLog.Last();
                    int slot=leg<3?4:leg==3?5:6;
                    var h=s.Latest;
                    Check(a.Matches(h) && !n.Mounted(h) && !GoldTicket.Applies(s.Turn) && a.At==s.Now &&
                        a.Leg==leg && a.Turn==s.Turn.Number && a.Key==n.Key && a.Id==T.Id(n.Kits[a.Lead],n.Kits[a.Mate],leg) &&
                        n.TandemAt(leg).Equals(a),"employees and activation");
                    Check(a.Raw==(a.Planned>0 && s.Rule==MarketRule.Clinic?a.Planned*2:a.Planned),"clinic after pairing");
                    if(a.To<0) Check(a.Stage(n)==n.UnitArt(n.Pack.Trail.Last().To) &&
                        C.Bits(n.Pack.Trail.Last().Spill)==a.Spill,"specific pack member");
                    if(run<10 || a.Result>=T.Payday) CheckTandemWire(s);
                    if(run<1500) Check(n.Valid(s),"live pair");
                    if(a.Original!=a.To) reroutes++;
                    if(a.Spill>0) splash++;
                    if(a.Delta==0) blocked++;
                    if(a.Planned!=a.Raw) clinic++;
                    if(s.Phase==Phase.Replay) kos++;
                    districts|=1<<leg; checkedHits++;
                    observed[a.Id]++; faces[a.Result]++; slots[slot-4]++;
                }
                Check(guard>0 && n.Valid(s) && n.PairLog.Length==C.Bits(districts),"district limit");
                if(run<18) CheckTandemWire(s);
                foreach(var a in n.PairLog) {
                    var finish=n.Finishes.Single(r=>r.Key==a.Key);
                    Check(a.At<=finish.Hit.At && a.Turn<=finish.Hit.Turn &&
                        (a.At!=finish.Hit.At || a.Delta==finish.Hit.Delta && a.Mate+1==finish.Hit.Partner),"last contact linkage");
                }
                if(archive!=null) {
                    if(run==0) Check(!new Match.NightOdds(archive.State).Trial(3271).State.Night.Tandems,"legacy estimator");
                    while(archive.State.Phase!=Phase.Result) archive.NextNightBeat();
                    var prev=archive.State.Night;
                    Check(!prev.Tandems && prev.Transfers && prev.PairLog.Length==0 && prev.Valid(archive.State),"0.46 room");
                    if(archive.State.Won) oldWon++;
                    oldCount++;
                }
                if(s.Won) won++;
                if(districts!=0) got++; else skip++;
                acts+=n.PairLog.Length; freq[n.PairLog.Length]++;
            }
            Console.WriteLine($"PAIR_COUNT players={count} runs={per} got={got} acts={acts} perRun={string.Join("/",freq)} wins={won}/{per} legacy={oldWon}/{oldCount}");
        }
        Check(per<100 || observed.All(v=>v>0) && faces.Take(4).All(x=>x>0) && slots.All(x=>x>0) &&
            machines>0 && stunts>0 && reroutes>0 && blocked>0 && clinic>0 && kos>0,"casting diversity");
        Console.WriteLine($"TANDEM_OK acts={checkedHits} none={skip} traits={string.Join("/",slots)} scripts={string.Join("/",observed)} faces={string.Join("/",faces)} first={machines} stunts={stunts} changed={reroutes} splash={splash} zero={blocked} clinic={clinic} last={kos}");
    }
}
