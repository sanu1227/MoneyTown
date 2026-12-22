using System;
using System.Linq;
using System.Threading.Tasks;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckSurvey()
    {
        foreach(SurveyRoute route in Enum.GetValues<SurveyRoute>()) for(int seats=2;seats<=4;seats++) {
            int last=ShiftSurvey.Trials;
            foreach(int level in Shift.Order) {
                var cell=new ShiftSurvey(route,seats,level);
                Check(cell.Wins>0 && cell.Wins<ShiftSurvey.Trials &&
                    cell.Seconds>30 && cell.Seconds<2000,"invalid survey cell");
                if(route!=SurveyRoute.Contract) Check(cell.Wins<last,"shift trend "+route);
                last=cell.Wins;
            }
        }
        Check(new ShiftSurvey(SurveyRoute.Quick,2,0).Seconds==87 &&
            new ShiftSurvey(SurveyRoute.Regular,4,0).Seconds==1031 &&
            new ShiftSurvey(SurveyRoute.Broadcast,4,0).Wins==5952 &&
            new ShiftSurvey(SurveyRoute.Contract,3,0).Wins==5155,"survey row and column order");
        foreach(var bad in new[] {(-1,2,0),(4,2,0),(0,1,0),(0,5,0),(0,2,-1),(0,2,6)}) {
            try { _=new ShiftSurvey((SurveyRoute)bad.Item1,bad.Item2,bad.Item3); }
            catch(ArgumentOutOfRangeException) { continue; }
            throw new Exception("survey accepted "+bad);
        }
    }

    static void VerifySurvey()
    {
        CheckSurvey();
        Shifts(ShiftSurvey.Trials,verify:true);
        Shifts(ShiftSurvey.Trials,party:true,verify:true);
        Shifts(ShiftSurvey.Trials,waiver:true,verify:true);
        Console.WriteLine("Shift survey OK. 72 cells, "+ShiftSurvey.Trials+" runs each.");
    }

    // Common seeds within a party size reduce the variance of the difference.
    static void Shifts(int runs,bool party=false,bool waiver=false,bool verify=false,bool quickOnly=false)
    {
        if(runs<1 || runs>1000000) throw new ArgumentOutOfRangeException(nameof(runs));
        int width=Shift.Count;
        var rows=new string[width*(party || waiver || quickOnly?3:6)];
        var wins=new double[rows.Length];
        Parallel.For(0,rows.Length,new ParallelOptions {MaxDegreeOfParallelism=4},i=>{
            bool night=waiver || party || i>=3*width;
            int count=2+i%(3*width)/width,level=Shift.Order[i%width],won=0,black=0,rare=0;
            long turns=0,elapsed=0,streets=0,sweeps=0,bosses=0;
            var hero=Heroes(count);
            var routes=new NightRoutes((uint)(30854+count));
            for(int j=0;j<runs;j++) {
                uint seed=Seed(j+137813);
                var m=(night?Match.ForNight(seed,hero,routes.Next(),31):Match.ForRoom(seed,hero,true,spread:true)).WithTurns(false,level,party:party,waiver:waiver);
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
            if(verify) {
                var route=waiver?SurveyRoute.Contract:party?SurveyRoute.Broadcast:night?SurveyRoute.Regular:SurveyRoute.Quick;
                var cell=new ShiftSurvey(route,count,level);
                int tenths=(int)Math.Round((double)elapsed*10/Frame.Rate/runs);
                Check(won==cell.Wins && tenths==cell.Tenths,
                    $"survey mismatch {route} {count}p {level} wins {won}/{cell.Wins}, tenths {tenths}/{cell.Tenths}");
            }
            wins[i]=100.0*won/runs;
            string progress=night?$" streets {100.0*sweeps/streets:F2}% passes {(double)bosses/runs:F2}":"";
            rows[i]=$"{(waiver?"waiver":party?"party":night?"night":"quick")} {count}p {Shift.Names[level]} {won}/{runs} win {wins[i]:F2}% turns {(double)turns/runs:F2} sec {(double)elapsed/Frame.Rate/runs:F1} rare {100.0*rare/runs:F3}% black {100.0*black/runs:F2}%{progress}";
        });
        foreach(string row in rows) Console.WriteLine(row);
        if(!waiver && runs>=2500) for(int i=1;i<rows.Length;i++)
            if(i%width!=0) Check(wins[i-1]>wins[i],"out of order "+rows[i]);
    }
}
