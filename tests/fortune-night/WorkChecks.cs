using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckWork(int runs)
    {
        Check(runs>=1 && runs<=200000,"sample count");
        var jobs=new int[12]; var achieved=new int[12];
        var visits=new int[90]; var cleared=new int[90];
        var combos=new int[16]; var missed=new int[16]; var power=new int[16];
        var heat=new int[4]; var starts=new int[4]; var wins=new int[4];
        var boards=new HashSet<int>();
        int stamps=0,spent=0,activated=0,black=0;
        for(int z=0;z<30;z++) {
            var tasks=Enumerable.Range(0,3).Select(i=>NightWork.Task(z,i)).ToArray();
            Check(tasks.Distinct().Count()==3 && tasks.All(i=>(uint)i<12),"work order");
            Check(boards.Add(tasks[0]*256+tasks[1]*16+tasks[2]),"unique work sheet");
            Check(NightWork.Task(z,3)==-1,"boss cannot earn punches");
        }
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes((uint)(4352+count));
            for(int run=0;run<runs;run++) {
                int level=run%Shift.Count;
                var game=Match.ForNight(Seed(run+18307),Heroes(count),routes.Next(),31).WithTurns(false,level);
                var s=game.State;
                var n=s.Night;
                int expected=0,used=0;
                while(s.Phase!=Phase.Result) {
                    int oldSpent=n.WorkSpent;
                    if(run<10) Check(n.Valid(s),"work state "+n.Key);
                    if(s.Phase==Phase.Draw && n.Boss) {
                        Check(n.WorkRoll==0 && n.PunchesLeft==n.Earned(n.Leg),"boss entry");
                        if(run<2) {
                            var preview=new Match.NightOdds(s).Trial(729u);
                            Check(preview.State.Turn.Level==level && preview.State.Night.WorkDone==n.WorkDone &&
                                preview.State.Night.PunchesLeft==n.PunchesLeft,"work in odds");
                        }
                    }
                    if(s.Phase==Phase.Replay) {
                        if(n.Boss) {
                            int punches=n.Earned(n.Leg);
                            starts[punches]++;
                            if(s.Enemy==0) wins[punches]++;
                            Check(n.Spent(n.Leg)<=punches,"stamp overdraft");
                            spent+=n.Spent(n.Leg);
                        } else {
                            int task=n.TaskIndex,road=n.Zone*3+n.Round;
                            visits[road]++; jobs[task]++;
                            if(n.TaskDone) { stamps++; achieved[task]++; cleared[road]++; }
                        }
                    }
                    game.NextNightBeat();
                    var h=s.Latest;
                    if(h!=null && h.At==s.Now) {
                        if(!n.Boss && NightWork.Meets(n.TaskIndex,h)) expected|=n.Mask;
                        if(h.Combo>0) {
                            var k=n.Kits[h.From];
                            Check(n.Boss && h.Order==0 && h.Combo==NightWork.Combo(k)+1 &&
                                s.Turn.Kind==Surprise.Normal && n.WorkRoll>=h.Root,"combat contract");
                            heat[NightWork.Rank(k)-1]++;
                            int id=h.Combo-1;
                            combos[id]++; activated++; used++;
                            if(h.Blunder) missed[id]++;
                            power[id]+=h.To<0?-h.Delta:h.Delta;
                        }
                    }
                    Check(expected==n.WorkDone,"missing or spurious stamp");
                    if(oldSpent!=n.WorkSpent) {
                        Check(n.Boss && (n.WorkRoll==s.Roll || (h!=null && h.Combo>0 && h.Root==n.WorkRoll)) && n.PunchesLeft>=0,"bad stamp spend");
                    }
                }
                Check(n.Valid(s) && used==Enumerable.Range(0,6).Sum(n.Spent),"final stamp balance");
                black+=s.Turn.BlackCount;
                int good=n.WorkDone;
                n.WorkDone|=8;
                Check(!n.Valid(s),"boss stamp rejected"); n.WorkDone=good;
                int budget=n.WorkSpent;
                n.WorkSpent=4096; Check(!n.Valid(s),"seventh region rejected"); n.WorkSpent=budget;
            }
        }
        Console.WriteLine($"Side jobs {stamps}/{jobs.Sum()} spent {spent} activated {activated}, ranks {string.Join("/",heat)}, black tickets {black}");
        for(int i=0;i<jobs.Length;i++) Console.WriteLine($"{NightWork.Titles[i]} {achieved[i]}/{jobs[i]} {100.0*achieved[i]/jobs[i]:F2}%");
        for(int i=0;i<combos.Length;i++) Console.WriteLine($"{NightWork.Names[i]} {combos[i]} mistakes {100.0*missed[i]/combos[i]:F2}% net {1.0*power[i]/combos[i]:F2}");
        for(int i=0;i<4;i++) Console.WriteLine($"boss with {i} stamps {wins[i]}/{starts[i]}");
        Check(spent==activated && spent<=stamps,"conservation");
        if(runs>=500) Check(cleared.All(v=>v>0) && combos.All(v=>v>0) && heat.All(v=>v>0),"all streets, ranks and combos");
    }
}
