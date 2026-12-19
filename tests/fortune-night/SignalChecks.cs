using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckSignals()
    {
        // 10,000,000 old faces each occupy ten new faces. Only the 50,000
        // copies of 198 are subdivided. Enumerate all those subdivisions.
        int[] mass=new int[SignalTicket.Last+1];
        for(int i=0;i<GoldTicket.Range;i++) mass[GoldTicket.Ticket(i)]+=10;
        Check(mass[198]==SignalTicket.Faces,"198 count");
        mass[198]=0;
        for(int i=0;i<SignalTicket.Faces;i++) mass[SignalTicket.Ticket(i)]++;
        Check(mass.Sum()==SignalTicket.Range && mass[198]==499994 && mass[199]==499960,"100M total weight");
        for(int i=1;i<mass.Length;i++) {
            if(i==198 || i==199) continue;
            int expected=i<200?500000:i==200?0:BlackTicket.Is(i)?1000*BlackTicket.Weight(i):GoldTicket.Is(i)?10:1;
            Check(mass[i]==expected,"signal mass "+i);
        }
        Check(Math.Abs(SignalTicket.SpecialRate-.06500046)<1e-10,"total rate");
        uint[] starts={65535978,6162833,219995299,87458547,19064996,144309146};
        int checks=0;
        foreach(int size in new[]{2,3,4})
        foreach(int level in Shift.Order)
        for(int i=0;i<starts.Length;i++) {
            uint seed=starts[i];
            var route=new NightRoutes(seed).Next();
            var m=Match.ForNight(seed,Heroes(size),route,31).WithTurns(true,level);
            var s=m.State; var n=s.Night; var t=s.Turn;
            var forecast=new Match.NightOdds(s).Trial(seed);
            Check(forecast.State.Night.Signals && !forecast.State.Night.Party,"forecast rules");
            var prior=Match.ForNight(seed,Heroes(size),route,31).WithTurns(signals:false);
            var quick=new Match(seed,Heroes(size)).WithTurns();
            foreach(var old in new[]{prior,quick}) {
                while(!old.State.Picking) old.Tick();
                old.SkipToAction();
                Check(old.State.Turn.Stub==SignalTicket.Envelope,"old 198");
            }
            bool seen=false;
            while(s.Phase!=Phase.Result) {
                Check(n.Valid(s),"invalid natural broadcast state "+i+" key "+n.Key+" "+s.Now);
                if(s.Phase==Phase.Fight && t.Step==TurnStep.Showing && t.At==s.Now && t.Id==1) {
                    seen=true;
                    int code=SignalTicket.First+i;
                    Check(t.Stub==code && t.SignalMask==1<<i && t.Kind==Surprise.Signal &&
                        t.Total((int)Surprise.Signal)==1 && t.SpecialCount==1 && t.Rare[0]==code &&
                        t.Order[size]==-1 && t.Order[SignalTicket.Closer(code)?size-1:0]==t.Star,"broadcast opening");
                    if(code==SignalTicket.Rescue)
                        Check(s.Team==1 && s.Enemy<=s.MaxEnemy && t.TeamChange==1-s.MaxTeam,"failed rescue");
                    var clone=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(clone.Night.Valid(clone),"rejoin during a broadcast");
                    clone.Turn.SignalMask=0;
                    Check(!clone.Night.Valid(clone),"dropped episode");
                    clone.Turn.SignalMask=t.SignalMask;
                    clone.Turn.Star=(t.Star+1)%size;
                    Check(!clone.Night.Valid(clone),"wrong lead");
                    clone.Turn.Star=t.Star;
                    clone.Night.Signals=false;
                    Check(!clone.Night.Valid(clone),"unsupported broadcast");
                }
                if(n.Key==0 && t.Number<2) {
                    if(s.Picking) for(int p=0;p<size;p++) m.Stamp(p,t.Id,5+p);
                    m.Tick();
                } else m.NextNightBeat();
            }
            var b=NightBook.Blank();
            Check(seen && n.Valid(s) && n.PaidSignals==1<<i && b.Record(s,0,1234) &&
                b.Valid() && b.Stamps.Broadcasts==1<<i,"only natural stamps");
            b.Stamps.Broadcasts=64;
            Check(!b.Valid(),"invalid saved broadcast");
            checks++;
        }
        foreach(int size in new[]{2,3,4})
        foreach(int level in Shift.Order) {
            uint seed=Seed(80000+size*10+level);
            var m=Match.ForNight(seed,Heroes(size),new NightRoutes(seed).Next()).WithTurns(true,level,party:true);
            var s=m.State; var n=s.Night; var t=s.Turn;
            int slot=0,venues=0,lastKey=-1;
            while(s.Phase!=Phase.Result) {
                Check(n.Valid(s),"party state "+s.Now+" "+n.Key);
                if(s.Phase==Phase.Draw && lastKey!=n.Key) {
                    venues++;
                    lastKey=n.Key;
                    var projection=new Match.NightOdds(s).Trial(7390021u);
                    var trial=projection.State;
                    Check(trial.Night.Party && trial.Night.Signals && trial.Night.Shown==n.Shown,"show forecast");
                    projection.NextNightBeat(); projection.SkipToAction();
                    Check(!n.ShowSlot || SignalTicket.Is(trial.Turn.Stub) && (n.Shown&(1<<(trial.Turn.Stub-SignalTicket.First)))==0,
                        "forecast respects remaining schedule");
                    if(n.Leg==5 && n.ShowSlot) Check(NightCatalog.Bits(n.Shown)==5,"last show is known");
                }
                if(t.Step==TurnStep.Showing && t.At==s.Now && t.Number==1 && n.ShowSlot) {
                    slot++;
                    Check(t.Kind==Surprise.Signal && n.PaidSignals==0,"scheduled slot");
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(copy.Night.Valid(copy),"show resume");
                    if(n.Boss) copy.Night.BossShows=0;
                    else copy.Night.StreetShows=0;
                    Check(!copy.Night.Valid(copy),"lost a scheduled episode");
                }
                if(s.Picking) for(int j=0;j<size;j++) m.Stamp(j,t.Id,8-j);
                m.Tick();
            }
            var blank=NightBook.Blank();
            Check(n.Valid(s) && !n.Scored && !blank.Record(s,0,1) && blank.Shifts==0 &&
                n.StreetShows==63 && n.BossShows==63 && slot==12 && venues==n.Played,"complete special");
        }
        Console.WriteLine("Broadcasts · 100,000,000 weights, "+checks+" natural starts, 18 specials × 12 shows, normal archive only");
    }

    // Find regular tour footage, never force a stub or use the special show.
    // Test the first optional reel before building an entire practice match.
    static void CastSignals(bool boss)
    {
        bool broke=false;
        var starts=new uint[SignalTicket.Count];
        int[] seen=new int[SignalTicket.Count];
        for(uint seed=1;seed!=0;seed++) {
            int i=SignalTicket.Reel(seed).Pick(SignalTicket.Faces);
            if(i>=seen.Length || (seen[i]>=10 && (boss || starts[i]!=0) && (!boss || i!=5 || broke))) continue;
            var wheel=new DrawBag(seed^0xb8f310a1u);
            for(int turn=1;turn<=(boss?205:9);turn++) {
                if(GoldTicket.Ticket(wheel.Pick(GoldTicket.Range))!=SignalTicket.Envelope) continue;
                if(boss && turn<36) break;
                if(turn==1 && starts[i]==0) starts[i]=seed;
                var route=new NightRoutes(seed^0x1a67e6d3u).Next();
                int zone=boss?route[5]:(i+seen[i])%5;
                var practice=boss?PracticeRound.BossTrial(seed,0,route,1,true,carry:false):PracticeRound.StreetTrial(seed,0,zone,1,true,carry:false);
                var s=practice.State; var t=s.Turn;
                while(s.Phase!=Phase.Result && t.Id<=turn) {
                    if(s.Picking) practice.Stamp(t.Id,5+t.Id%4);
                    practice.Tick();
                    if(t.Step!=TurnStep.Showing || t.Stub!=SignalTicket.First+i) continue;
                    int key=t.Id;
                    int a=s.Team,b=s.Enemy,star=t.Star,roll=s.Roll;
                    while(s.Phase==Phase.Fight && t.Id==key) practice.Tick();
                    string hits=string.Join(",",s.Hits.Where(h=>h.Root>roll)
                        .Select(h=>h.From+">"+h.To+":"+h.Delta));
                    Console.WriteLine($"{i} new Stop({seed},{zone},{key},{star}), team {a}->{s.Team} enemy {b}->{s.Enemy} · {hits}");
                    seen[i]++;
                    if(i==5 && s.Team==0) broke=true;
                    break;
                }
                break;
            }
            if((!boss || broke || seen[5]>=70) && seen.All(c=>c>=6) && (boss || starts.All(v=>v>0))) break;
        }
        Console.WriteLine("Starts "+string.Join(",",starts));
    }
}
