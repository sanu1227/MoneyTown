using System;
using System.Linq;
using System.Threading.Tasks;
using Sillyeok;

internal static partial class NightChecks
{
    // Common seeds within a party size reduce the variance of the difference.
    static void Shifts(int runs,bool party=false,bool waiver=false)
    {
        if(runs<1 || runs>1000000) throw new ArgumentOutOfRangeException(nameof(runs));
        int width=Shift.Count;
        var rows=new string[width*(party || waiver?3:6)];
        var wins=new double[rows.Length];
        Parallel.For(0,rows.Length,new ParallelOptions {MaxDegreeOfParallelism=4},i=>{
            bool night=waiver || party || i>=3*width;
            int count=2+i%(3*width)/width,level=Shift.Order[i%width],won=0,black=0,rare=0;
            long turns=0,elapsed=0,streets=0,sweeps=0,bosses=0;
            var hero=Heroes(count);
            var routes=new NightRoutes((uint)(30854+count));
            for(int j=0;j<runs;j++) {
                uint seed=Seed(j+137813);
                var m=(night?Match.ForNight(seed,hero,routes.Next(),31):new Match(seed,hero)).WithTurns(false,level,party:party,waiver:waiver);
                var s=m.State;
                int guard=12000;
                while(s.Phase!=Phase.Result) {
                    if(--guard<=0) throw new Exception("shift did not settle");
                    if(night) {
                        if(j<5) Check(s.Night.Valid(s),"invalid shift "+level+" key "+s.RoundKey);
                        m.NextNightBeat();
                    } else {
                        if(s.Between) m.SkipToAction();
                        if(s.Phase==Phase.Draw) s.Now=s.Since+s.DrawTicks-1;
                        if(s.Phase==Phase.Replay) s.Now=s.Since+Frame.ReplayTicks-1;
                        if(s.Phase==Phase.Fight && s.Now-s.SlowAt>=22) {
                            int skip=s.TargetAt-s.PhaseTicks-1;
                            if(skip>0) { s.Now+=skip; s.PhaseTicks+=skip; }
                        }
                        m.Tick();
                    }
                }
                if(night) {
                    Check(s.Night.Valid(s),"invalid final shift "+level);
                    if(waiver) Check(s.Night.Waiver && s.Night.Signed==ClauseTicket.All && s.Turn.ClauseCount>=6 &&
                        s.Night.PaidClauses==0,"six contracts");
                    if(party) Check(s.Night.Party && s.Night.StreetShows==SignalTicket.All && s.Night.BossShows==SignalTicket.All &&
                        s.Turn.SignalCount>=12 && s.Night.PaidSignals==0,"two full shows");
                    int sweepsThisRun=NightCatalog.Bits(s.Night.Victories&0x777777);
                    sweeps+=sweepsThisRun;
                    streets+=s.Night.Played-6;
                    bosses+=s.Night.Tickets;
                } else Check(RoundReceipt.Valid(s)&&TurnState.Valid(s),"bad quick receipt");
                if(s.Won) won++;
                if(s.Turn.BlackCount!=0) black++;
                if(s.Turn.SpecialCount!=0) rare++;
                turns+=s.Turn.Draws;
                elapsed+=s.Now;
            }
            wins[i]=100.0*won/runs;
            string progress=night?$" streets {100.0*sweeps/streets:F2}% passes {(double)bosses/runs:F2}":"";
            rows[i]=$"{(waiver?"waiver":party?"party":night?"night":"quick")} {count}p {Shift.Names[level]} {won}/{runs} win {wins[i]:F2}% turns {(double)turns/runs:F2} sec {(double)elapsed/Frame.Rate/runs:F1} rare {100.0*rare/runs:F2}% black {100.0*black/runs:F2}%{progress}";
        });
        foreach(string row in rows) Console.WriteLine(row);
        if(!waiver && runs>=2500) for(int i=1;i<rows.Length;i++)
            if(i%width!=0) Check(wins[i-1]>wins[i],"out of order "+rows[i]);
    }
}
