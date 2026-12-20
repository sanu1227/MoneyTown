using System;
using System.Linq;
using Sillyeok;
using H=Sillyeok.NightHabit;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // These are scenes from ordinary practice games. A clip identifies a
    // performer and turn only, never fabricates an earlier first impression.
    static void CastHabits()
    {
        int[] scores=new int[H.Count];
        string[] results=new string[H.Count];
        for(int i=0;i<9000;i++) {
            uint seed=(uint)(1014119+i);
            int zone=20+i%10;
            var p=PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State;
            int start=-1,id=-1;
            while(s.Phase!=Phase.Result) {
                if(s.Picking && s.Turn.Id!=id) {
                    start=s.Now;
                    id=s.Turn.Id;
                    p.Stamp(id,5+id%4);
                }
                p.Tick();
                if(start<0 || s.Turn.Step!=TurnStep.Landing && s.Phase!=Phase.Replay) continue;
                foreach(var h in s.Hits.Where(h=>h.At>start && H.Is(h.Source-1))) {
                    var k=s.Night.Kits[h.From];
                    var a=k.Habit;
                    int item=h.Source-1-H.Start, dept=H.Department(k,6);
                    if(!a.Matches(h) || h.Delta==0 || h.Aid>0) continue;
                    int wanted=item%3,prefer=item/3%4;
                    int score=(wanted==a.Ending?480:0)+(prefer==dept?112:0)+
                        (h.Raw==h.Delta && h.Original==h.To?198:0)+(h==s.Latest?37:0)+
                        (h.From==item%4?21:0)+Math.Abs(h.Delta)+(h.To!=h.From && h.To>=0?15:0);
                    if(item==23 && a.Ending==H.Rush && dept==3) score+=2000;
                    if(score<=scores[item]) continue;
                    scores[item]=score;
                    results[item]=$"new Stop({seed},{zone},{id},{h.From}), // {H.Names[item]}  {H.Endings[a.Ending]} {dept}  {h.Raw} -> {h.Delta}";
                }
                start=-1;
            }
        }
        foreach(var entry in results) Console.WriteLine(entry??"Missing habit");
        Check(results.All(x=>x!=null),"all 24 habit casts");
    }

    static void HabitTables()
    {
        int[,] rates={{256,0,0},{192,48,16},{240,8,8},{128,96,32},{191,64,1}};
        int[] scale={3,2,4,10};
        for(int dep=-1;dep<4;dep++) {
            int[] tally=new int[3];
            for(int face=0;face<256;face++) tally[H.Pick(dep,face)]++;
            for(int ending=0;ending<3;ending++) {
                Check(tally[ending]==rates[dep+1,ending] && H.Weight(dep,ending)==tally[ending],"habit faces");
                if(tally[ending]>0)
                    Check(H.Multiplier(dep,ending)==(ending==0?1:ending==1?-1:scale[dep]),"habit sign or strength");
            }
        }
        Check(H.Rate(3,2)=="0.390625%" && H.Names.Distinct().Count()==24 && H.Impressions.Length==6,"habit display");
        for(int count=2;count<=4;count++) for(int owner=0;owner<count;owner++)
        for(int to=-1;to<count;to++) foreach(int initial in new[]{-80,-4,-1,1,4,80})
        for(int family=0;family<C.Families;family++) {
            var k=new NightKit {Habit=new HabitNote {Delta=initial,Target=to}};
            k.Items[4]=14*family+6;
            int d=NightWork.Department(family), code=H.Code(owner,k);
            Check(H.Is(code) && H.Label(code)==C.Label(code) && C.Info(code)==H.Detail(code),"label");
            int target=H.Aim(d,to,owner,count);
            Check(target==(d<2?to:to<0?(owner+1)%count:-1),"habit recipient");
            int basis=(d==0 || d==2?1:-1)*Math.Sign(initial);
            Check(H.Raw(k,3,false,0,H.Plain)==basis*3,"early base");
            for(int second=0;second<4;second++) {
                int fam=Enumerable.Range(0,16).First(i=>NightWork.Department(i)==second);
                k.Items[5]=fam*14+7;
                Check(H.Raw(k,11,false,0,H.Plain)==basis*new[]{4,3,Math.Min(8,Math.Abs(initial)+1),2}[second],"second high HP");
                Check(H.Raw(k,15,true,3,H.Plain)==basis*new[]{5,7,Math.Min(8,Math.Abs(initial)+1),5}[second],"second low HP");
                k.Items[6]=family*14+8;
                Check(H.Raw(k,20,true,3,H.Rush)==basis*scale[d]*new[]{7,7,Math.Min(8,Math.Abs(initial)+1),5}[second],"late burst");
            }
        }
    }

    static void CheckHabits(int repeats)
    {
        if(repeats<1 || repeats>100000) throw new ArgumentOutOfRangeException(nameof(repeats));
        HabitTables();
        int[] kinds=new int[6],seen=new int[24],endings=new int[3],legs=new int[6];
        int[][] final=Enumerable.Range(0,4).Select(_=>new int[3]).ToArray();
        int learned=0,total=0,late=0,help=0,harm=0,change=0,caught=0,flipped=0,printed=0;
        for(int count=2;count<=4;count++) {
            var route=new NightRoutes(0x910d0c71u);
            int plays=0,empty=0;
            for(int i=0;i<repeats;i++) {
                uint seed=Seed(i+10241);
                var path=route.Next();
                var m=Match.ForNight(seed,Heroes(count),path,1).WithTurns(level:i%6);
                var s=m.State;
                var n=s.Night;
                var first=new Impact[count];
                var masks=new int[count];
                int cutoff=9000,lastTrigger=0;
                bool check=i<18;
                while(s.Phase!=Phase.Result) {
                    if(--cutoff==0) throw new Exception("habit timeout");
                    if(s.Phase==Phase.Draw && check && n.Key>=3) {
                        var copy=n.Snapshot();
                        if(copy.Kits[0].Habit.Known) {
                            copy.Kits[0].Habit.Target=57;
                            Check(n.Kits[0].Habit.Target!=57,"prediction changed real memory");
                        }
                    }
                    m.NextNightBeat();
                    if(check && !n.Valid(s)) throw new Exception($"invalid habit {count}p {i} leg {n.Key} at {s.Now}, roll {s.Roll}, queue {n.HabitRoll}");
                    if(n.Repeating(s)) {
                        Check(!s.Healing && s.Streak==1 && s.Latest.Order==0 && s.Latest.From==s.Actor &&
                            n.Kits[s.Actor].Habit.Mark(n.Leg)==0 && !n.InFlight(s) && !n.Mixing(s),"habit hidden in flight");
                        caught++;
                    }
                    var h=s.Latest;
                    if(h==null || s.Now!=h.At) continue;
                    if(H.CanLearn(h) && first[h.From]==null) {
                        var note=n.Kits[h.From].Habit;
                        Check(note.Known && note.FirstAt==h.At && note.Target==h.To && note.Delta==h.Delta &&
                            note.FirstKey==n.Key && note.FirstTurn==s.Turn.Number && note.Log==0,"first direct change");
                        first[h.From]=h;
                        kinds[H.Kind(h.From,h.To,h.Delta)]++;
                        learned++;
                    }
                    if(!H.Is(h.Source-1)) continue;
                    int actor=h.From;
                    var k=n.Kits[actor];
                    var a=k.Habit;
                    Check(first[actor]!=null && a.FirstAt==first[actor].At && h.At>a.FirstAt && a.Delta==first[actor].Delta &&
                        first[actor].To==a.Target && a.Matches(h) && n.Key>=3 && a.Key==n.Key &&
                        a.Mark(n.Leg)>0 && (masks[actor]&(1<<n.Leg))==0,"one stamp per leg");
                    masks[actor]|=1<<n.Leg;
                    var prev=s.Hits[^2];
                    Check(h.Source==H.Code(actor,k)+1 && h.Cause==Technique.NightEffect && h.Order==1 && n.HabitRoll==h.Root &&
                        prev.To==a.Target && prev.From==actor && prev.Root==h.Root && prev.Cause==Technique.Basic && prev.Partner<0 &&
                        prev.Combo==0 && prev.Tape==0 && !n.Mounted(prev) && s.Turn.Kind==Surprise.Normal &&
                        !GoldTicket.Applies(s.Turn),"eligible hook");
                    Check(lastTrigger<s.Turn.Id && n.HabitTurn==s.Turn.Number,"only one habit per team turn");
                    lastTrigger=s.Turn.Id;
                    if(check) {
                        k.Habit.FirstKey=n.Key+1;
                        Check(!n.Valid(s),"invalid first impression");
                        k.Habit=a;
                        k.Habit.Log|=4096;
                        Check(!n.Valid(s),"fake seventh leg");
                        k.Habit=a;
                        h.Raw++;
                        Check(!n.Valid(s),"tampered raw");
                        h.Raw--;
                        Check(n.Valid(s),"habit restored");
                    }
                    seen[h.Source-1-H.Start]++;
                    endings[a.Ending]++;
                    legs[n.Leg]++;
                    if(h.To!=h.Original) change++;
                    if(h.Delta!=0) {
                        if(h.Blunder) harm++; else help++;
                        if(Math.Sign(h.Delta)!=Math.Sign(h.Raw)) flipped++;
                    }
                    if(n.Key>=16) {final[H.Department(k,6)][a.Ending]++; late++;}
                    total++;
                }
                plays+=masks.Sum(C.Bits); empty+=masks.Count(x=>x==0);
                if(check) {
                    var old=Match.ForNight(seed,Heroes(count),path,1).WithTurns(level:i%6,habits:false);
                    while(old.State.Phase!=Phase.Result) {
                        old.NextNightBeat();
                        if(old.State.Latest is Impact hit) Check(!H.Is(hit.Source-1),"new effect in 0.29");
                    }
                    var legacy=old.State.Night;
                    Check(legacy.Visitors && !legacy.Habits && legacy.Kits.All(k=>k.Habit.Empty) && legacy.Valid(old.State),"0.29 rules retained");
                    printed++;
                }
            }
            Console.WriteLine($"Habits {count}p {repeats} shifts · {plays} follow-ups · {plays/(double)(repeats*count):F3}/employee, none {empty}");
        }
        if(repeats>=160) Check(kinds.Min()>0 && seen.Min()>0 && endings.Min()>0 && legs.Min()>0,"all impressions and styles");
        Console.WriteLine($"Firsts {learned}, categories {string.Join("/",kinds)}. Habit hits {total} styles {seen.Count(x=>x>0)}/24, {help} help, {harm} harm, {change} redirected, {flipped} inverted. Hidden {caught} old {printed}");
        Console.WriteLine($"Stages {string.Join("/",legs)}. Late {late}: "+string.Join(", ",final.Select(a=>string.Join("/",a))));
    }
}
