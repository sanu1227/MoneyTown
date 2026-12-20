using System;
using System.Linq;
using Sillyeok;
using Q=Sillyeok.ClauseTicket;

internal static partial class NightChecks
{
    static void CheckClauses()
    {
        // Count exactly one billion weighted faces by partitioning just the
        // two envelopes. A roll leaves all old sub-tables untouched.
        int[] mass=new int[Q.Last+1];
        for(int i=0;i<GoldTicket.Range;i++) mass[GoldTicket.Ticket(i)]+=Q.Range/GoldTicket.Range;
        Check(mass[197]==Q.Faces && mass[198]==Q.Faces,"insert mass");
        mass[197]=mass[198]=0;
        for(int i=0;i<SignalTicket.Faces;i++) mass[SignalTicket.Ticket(i)]+=Q.Range/SignalTicket.Range;
        for(int i=0;i<Q.Faces;i++) mass[Q.Ticket(i)]++;
        Check(mass.Sum()==Q.Range && mass[197]==4999994 && mass[198]==4999940 && mass[199]==4999600,"1B exact");
        for(int i=1;i<mass.Length;i++) {
            if(i>=197 && i<200) continue;
            int count=i<200?Q.Faces:i==200?0:BlackTicket.Is(i)?10000*BlackTicket.Weight(i):
                GoldTicket.Is(i)?100:SignalTicket.Is(i)?10:1;
            Check(mass[i]==count,"face mass "+i);
        }
        Check(Math.Abs(Q.SpecialRate-.065000466)<1e-12,"precise special rate");
        foreach(int face in new[]{-1,Q.Faces}) {
            bool rejected=false;
            try { Q.Ticket(face); }
            catch(ArgumentOutOfRangeException) { rejected=true; }
            Check(rejected,"invalid face");
        }
        uint[] starts={994614342,796788786,471672157,21827413,153817340,853850517};
        int hits=0,shows=0,casts=0,startsSeen=0,frames=0;
        foreach(int size in new[]{2,3,4})
        foreach(int level in Shift.Order)
        for(int i=-2;i<Q.Count;i++) {
            bool tour=i<0;
            uint seed=tour?Seed(142927+level+10*size-i*100):starts[i];
            var route=new NightRoutes(seed).Next();
            var game=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,waiver:tour);
            var s=game.State; var t=s.Turn; var n=s.Night;
            if(!tour) {
                var old=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level,clauses:false);
                old.NextNightBeat(); old.SkipToAction();
                Check(old.State.Turn.Stub==Q.Envelope && old.State.Night.Traffic && !old.State.Night.Clauses,
                    "old insert remains ordinary");
                var quick=new Match(seed,Heroes(size)).WithTurns(true,level);
                while(!quick.State.Picking) quick.Tick();
                quick.SkipToAction();
                Check(quick.State.Turn.Stub==Q.Envelope,"no contract on quick");
            }
            int schedule=0,last=-1,steps=0,previousTime=-1;
            while(s.Phase!=Phase.Result) {
                Check(++steps<100000 && n.Valid(s),"invalid clause "+seed+" "+s.Now+" "+n.Key+" "+t.Stub);
                frames++;
                if(s.Phase==Phase.Draw && (n.SignHere || !tour && n.Key==0) && n.Key!=last) {
                    last=n.Key;
                    var forecast=new Match.NightOdds(s).Trial(seed);
                    var view=forecast.State;
                    Check(view.Night.Clauses && view.Night.Waiver==tour && view.Night.Signed==schedule,
                        "forecast flags");
                    forecast.NextNightBeat(); forecast.SkipToAction();
                    Check(tour?Q.Is(view.Turn.Stub) && (schedule&(1<<(view.Turn.Stub-Q.First)))==0:
                        view.Turn.Stub==Q.First+i,"forecast draw");
                }
                if(t.Step==TurnStep.Showing && t.At==s.Now && t.Number==1 && (n.SignHere || !tour && n.Key==0)) {
                    int bit=1<<(t.Stub-Q.First);
                    Check(Q.Is(t.Stub) && t.Kind==Surprise.Clause && t.Rare[0]==t.Stub && t.ClauseCount==t.Total((int)Surprise.Clause) &&
                        (t.ClauseMask&bit)!=0 && t.Order[Q.RivalLast(t.Stub)?size:0]==-1 &&
                        t.Star==t.Order[Q.RivalLast(t.Stub)?0:1],"contract before reveal");
                    if(tour) {
                        Check((schedule&bit)==0 && n.Signed==(schedule|bit),"no repeated boss");
                        schedule|=bit;
                        shows++;
                    } else {
                        Check(t.Stub==Q.First+i && t.SpecialCount==1 && t.ClauseMask==bit,"natural 197");
                        startsSeen++;
                    }
                    if(t.Stub==Q.Doctor) Check(s.Team==1,"sick leave opens at one");
                    if(t.Stub==Q.ClockOut) Check(s.Team==s.MaxTeam,"clock-out refill");
                    var resume=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(resume.Night.Valid(resume),"signed resume");
                    resume.Turn.ClauseMask^=bit;
                    Check(!resume.Night.Valid(resume),"missing clause");
                    resume.Turn.ClauseMask^=bit;
                    resume.Turn.Star=(t.Star+1)%size;
                    Check(!resume.Night.Valid(resume),"wrong employee");
                    resume.Turn.Star=t.Star;
                    resume.Night.Clauses=false;
                    Check(!resume.Night.Valid(resume),"unsupported insert");
                    resume.Night.Clauses=true;
                    resume.Turn.Proof=2;
                    Check(!resume.Night.Valid(resume),"forged testimony");
                    if(tour) {
                        resume.Turn.Proof=0;
                        resume.Night.Signed^=bit;
                        Check(!resume.Night.Valid(resume),"missing signature");
                    }
                }
                if(t.Number==1 && (n.SignHere || !tour && n.Key==0)) {
                    if(s.Picking) for(int p=0;p<size;p++) game.Stamp(p,t.Id,5+p);
                    game.Tick();
                    if(!Q.Is(t.Stub) || s.Hits.Count==0) continue;
                    var h=s.Hits[s.Hits.Count-1];
                    if(h.At==previousTime || h.Order!=0) continue;
                    previousTime=h.At;
                    hits++;
                    Check(t.CutCount>0 && t.Cuts[0].Joke==Gag.Clause && t.Cuts[0].Turn==t.Id,"contract strip");
                    if(h.From<0) {
                        casts++;
                        Check(h.Cause==Technique.Basic && h.Source==0,"rival must sign");
                        switch(t.Stub) {
                            case Q.ClockOut: Check(h.Raw==-80 && h.Original==-1,"rival stamp"); break;
                            case Q.Doctor: Check(h.Raw==(s.Rule==MarketRule.Clinic?160:80) && h.Original==t.Star,"rival medic"); break;
                            case Q.Copy: Check(t.Proof==2+h.To,"original target after redirects"); break;
                            case Q.Refund:
                                int gap=Q.Gain(t,true)-Q.Gain(t,false);
                                Check(gap==0 || (gap>0)==(h.Original>=0),"invoice after actual net gain");
                                break;
                            case Q.Report:
                                Check((h.Original<0)==(t.Proof!=0),"complaint verdict"); break;
                        }
                    } else if(t.Stub==Q.Copy) Check(h.Original==t.Proof-2 && h.Raw==-40,"copy recipient");
                    if(t.Stub==Q.Captain) Check(h.Original==t.Star,"all charge captain");
                } else game.NextNightBeat();
            }
            var book=NightBook.Blank();
            Check(n.Valid(s) && book.Record(s,0,99)!=tour && book.Valid(),"settlement");
            if(tour) Check(n.Signed==Q.All && schedule==Q.All && n.PaidClauses==0 &&
                book.Shifts==0 && book.Stamps.Clauses==0 && !n.Scored,"no reward for rehearsal");
            else {
                Check(n.Signed==0 && n.PaidClauses==(1<<i) && book.Stamps.Clauses==n.PaidClauses,"paid clause");
                book.Stamps.Clauses=64;
                Check(!book.Valid(),"invalid clause stamp");
            }
        }
        Check(startsSeen==108 && shows==216 && casts>200,"full coverage");
        Console.WriteLine($"Clauses · 1,000,000,000 weights, {startsSeen} natural starts, {shows} tour slots, {hits} cards, {casts} rival casts, {frames} frames");
    }

    // Find natural footage. The main wheel has to draw a 197 at the time
    // the scene is happening. No room option or stub is injected.
    static void CastClauses()
    {
        int[] streets=new int[Q.Count],bosses=new int[Q.Count];
        var starts=new uint[Q.Count];
        for(uint seed=1;seed!=0;seed++) {
            int i=Q.Insert(seed).Pick(Q.Faces);
            if(i>=Q.Count || streets[i]>=6 && bosses[i]>=5 && starts[i]!=0) continue;
            var wheel=new DrawBag(seed^0xb8f310a1u);
            int turn=1;
            while(turn<230 && GoldTicket.Ticket(wheel.Pick(GoldTicket.Range))!=Q.Envelope) turn++;
            if(turn==1 && starts[i]==0) starts[i]=seed;
            if(turn==230 || turn>13 && turn<23) continue;
            bool boss=turn>13;
            if(boss && bosses[i]>=5 || !boss && streets[i]>=6 && turn!=1) continue;
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            int zone=boss?route[5]:i%5;
            var p=boss?PracticeRound.BossTrial(seed,0,route,1,true):PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State; var t=s.Turn;
            while(s.Phase!=Phase.Result && t.Id<=(boss?29:13)) {
                if(s.Picking) p.Stamp(t.Id,5+t.Id%4);
                p.Tick();
                if(t.Step!=TurnStep.Showing || t.Stub!=Q.First+i) continue;
                int key=t.Id,a=s.Team,b=s.Enemy,star=t.Star,roll=s.Roll;
                while(s.Phase==Phase.Fight && t.Id==key) p.Tick();
                string hits=string.Join(",",s.Hits.Where(h=>h.Root>roll && h.Order==0)
                    .Select(h=>h.From+">"+h.To+":"+h.Delta));
                Console.WriteLine($"{i} {(boss?"B":"S")} new Stop({seed},{zone},{key},{star}), team {a}->{s.Team} enemy {b}->{s.Enemy} · {hits}");
                (boss?bosses:streets)[i]++;
                break;
            }
            if(starts.All(v=>v!=0) && bosses.All(v=>v>=5) && streets.All(v=>v>=6)) break;
        }
        Console.WriteLine("Starts "+string.Join(",",starts));
        Console.WriteLine("Street "+string.Join(",",streets)+" · Boss "+string.Join(",",bosses));
    }
}
