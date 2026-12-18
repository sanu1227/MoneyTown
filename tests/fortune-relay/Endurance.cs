using System.Diagnostics;
using System.Text;
using Sillyeok;

// A bounded real-time test over loopback. No rendezvous service, Unity profile,
// saved names, invitations or tickets are used outside these processes.
sealed class Endurance
{
    readonly Uri address;
    readonly int people;
    readonly RoomLink[] sockets;
    readonly Report[] view;
    readonly long[] last;
    readonly int[] pressAt, cheerAt;
    readonly Stopwatch timer=new();
    readonly long[] gaps=new long[101];
    int largest,completed,recovered,screened,commands,applied,regrouped,studied;
    bool traded;
    int Hero(int seat) => seat<2 && traded ? 1-seat : seat;
    long maxGap,frames,traffic;

    Endurance(Uri endpoint,int count)
    {
        address=endpoint;
        people=count;
        sockets=new RoomLink[count];
        view=new Report[count];
        last=new long[count];
        pressAt=new int[count];
        cheerAt=new int[count];
    }

    void Require(bool ok,string reason) {
        if(!ok) throw new Exception($"Endurance {people}P, game {completed+1} at {timer.Elapsed}: {reason}");
    }

    void Read(int i)
    {
        var socket=sockets[i];
        if(socket==null) return;
        Require(!socket.Closed,"unexpected disconnect");
        var raw=socket.Take();
        if(raw==null) return;
        var r=Wire.Decode<Report>(raw);
        var prev=view[i];
        Require(r!=null && r.IsValid() && r.Self==i && r.Seats[i].Online &&
            (!r.Playing || r.Seats[i].Hero==Hero(i)) && r.Seats.Length<=people,"invalid seat or state");
        long now=timer.ElapsedMilliseconds;
        if(prev!=null) {
            Require(prev.Code==r.Code && prev.Run<=r.Run && prev.Ticket==r.Ticket,"different room or seat");
            if(prev.Playing && !r.Playing) {
                Require(prev.State.Phase==Phase.Result && r.Run==prev.Run && !r.CanRegroup,"left a running round");
            } else if(prev.Playing && prev.Run==r.Run) {
                Require(r.State.Now>=prev.State.Now,"time went backwards");
                if(last[i]>0 && prev.State.Phase!=Phase.Result) {
                    long gap=now-last[i];
                    gaps[Math.Min(gap/10,gaps.Length-1)]++;
                    maxGap=Math.Max(maxGap,gap);
                }
            }
        }
        int bytes=Encoding.UTF8.GetByteCount(raw);
        Require(bytes<=32768,"oversized report");
        traffic+=bytes;
        frames++;
        largest=Math.Max(largest,bytes);
        last[i]=now;
        view[i]=r;
    }

    async Task Wait(Func<bool> done,string step,int seconds=15)
    {
        long until=timer.ElapsedMilliseconds+seconds*1000;
        do {
            for(int i=0;i<people;i++) Read(i);
            if(done()) return;
            Require(timer.ElapsedMilliseconds<until,"timeout during "+step);
            await Task.Delay(32);
        } while(true);
    }

    async Task Enter()
    {
        for(int i=0;i<people;i++) {
            sockets[i]=new RoomLink(address,new Request {
                Protocol=Wire.Protocol,Op=i==0?"create":"join",Code=view[0]?.Code,Hero=i,SupportsLobby=true,SupportsPayback=true
            });
            await Wait(()=>view[i]!=null,"entry");
        }
        await Wait(()=>view.All(v=>v.Seats.Length==people),"lobby");
        Require(view.Select(v=>v.Ticket).Distinct().Count()==people,"tickets not distinct");
    }

    async Task Disconnect(int seat)
    {
        var before=view[seat];
        int observer=(seat+1)%people;
        sockets[seat].Dispose();
        sockets[seat]=null;
        await Wait(()=>!view[observer].Seats[seat].Online &&
            view[observer].State.Now>=before.State.Now+Frame.Rate,"offline");
        last[seat]=0;
        sockets[seat]=new RoomLink(address,new Request {
            Op="resume", Protocol=Wire.Protocol, Code=before.Code, Ticket=before.Ticket, SupportsLobby=true, SupportsPayback=true
        });
        await Wait(()=>view[seat]!=before && view.All(r=>r.Seats[seat].Online),"resume");
        var after=view[seat];
        Require(after.Run==before.Run && after.State.Now>before.State.Now &&
            after.State.Players[seat].Inputs>=before.State.Players[seat].Inputs,"lost seat on resume");
        recovered++;
    }

    // Every second run returns to the original lobby, with the same clients
    // but a different pair of heroes. Other runs take the fast rematch.
    async Task Regroup()
    {
        int run=view[0].Run;
        Require(view.All(r=>r.CanRegroup),"missing lobby vote");
        for(int i=0;i<people;i++) await sockets[i].Command("next",i==0?1:2,run);
        await Wait(()=>view.All(r=>r.CanRegroup && r.Seats[0].Ready && r.Seats.Skip(1).All(p=>p.Lobby)),"split");
        await sockets[0].Command("next",2,run);
        await Wait(()=>view.All(r=>!r.Playing && r.Run==run && r.Seats.All(p=>!p.Ready && !p.Lobby)),"back to lobby");
        // A late vote for the finished run must never ready the new lobby.
        await sockets[0].Command("next",1,run);
        await sockets[0].Command("choose",Hero(1));
        await Wait(()=>view.All(r=>r.Seats[0].Want==Hero(1)+1 && !r.Seats[0].Ready),"offer trade");
        await sockets[1].Command("choose",Hero(0));
        traded=!traded;
        await Wait(()=>view.All(r=>r.Seats[0].Hero==Hero(0) && r.Seats[1].Hero==Hero(1) &&
            r.Seats.All(p=>p.Want==0 && !p.Ready)),"trade accepted");
        regrouped++;
    }

    async Task Fight()
    {
        int game=completed+1;
        bool rematch=view[0].Playing;
        foreach(var s in sockets) await s.Command(rematch?"next":"ready",1,completed);
        await Wait(()=>view.All(r=>r.Playing && r.Run==game && r.State.Phase==Phase.Draw &&
            r.Show==null && r.Seats.All(c=>c.Online && !c.Ready && !c.Lobby)),"fresh run");
        int caller=completed%people;
        await sockets[caller].Command(Reading.Extend,0,game);
        await Wait(()=>view.All(r=>r.Readers.Reader==caller+1 && r.Readers.Remaining>0),"shared time");
        foreach(var s in sockets) await s.Command(Reading.Done,0,game);
        await Wait(()=>view.All(r=>r.State.Phase==Phase.Fight && !r.Readers.Used),"confirmed");
        studied++;
        var sent=new int[people];
        Array.Clear(pressAt);
        Array.Clear(cheerAt);
        bool tested=false;
        long until=timer.ElapsedMilliseconds+400_000;
        while(true) {
            for(int i=0;i<people;i++) {
                Read(i);
                var f=view[i].State;
                if(f.Phase!=Phase.Fight) continue;
                if(f.Now>=pressAt[i]) {
                    await sockets[i].Command("press",1+(commands++ +i)%8);
                    // Alternate early and late delivery by seat, up to four ticks
                    // apart from the nominal 0.35 s. Missed reports can add more.
                    int shift=(++sent[i]&1)==1?-(i+1):i+1;
                    pressAt[i]=f.Now+Frame.MoveTicks+shift;
                }
                if(f.Now>=cheerAt[i]) {
                    await sockets[i].Command("react",1+(i+f.Now/40)%Roster.Cheers.Length);
                    cheerAt[i]=f.Now+2*Frame.Rate;
                }
            }
            if(!tested && view.All(v=>v.State.Players.All(p=>p.Inputs>0))) {
                await Disconnect(completed%people);
                tested=true;
            }
            if(view.All(r=>r.State.Phase==Phase.Result)) break;
            Require(timer.ElapsedMilliseconds<until,"match did not end");
            await Task.Delay(32);
        }
        Require(tested && view.All(v=>v.State.Count==people),"outage not exercised");
        for(int i=0;i<people;i++) {
            int executed=view[0].State.Players[i].Inputs;
            Require(executed>0 && executed<=sent[i],"missing player or duplicate actions");
            applied+=executed;
        }
    }

    async Task Watch()
    {
        string result=Wire.Encode(view[0].State);
        Require(view.All(v=>Wire.Encode(v.State)==result),"results diverged");
        int owner=(completed+1)%people, run=view[0].Run;
        var state=view[owner].State;
        int square=Array.FindIndex(state.Bingo,x=>x.At>0);
        int pick=Screening.Select(state.Stage,-1,0);
        if(square>=0 && completed%2==0) {
            Bingo.Replay(state,square,out int contact);
            pick=Screening.Select(state.Stage,square,contact);
        }
        await sockets[owner].Command("inviteFilm",pick,run);
        await Wait(()=>view.All(v=>v.Show?.Pick==pick && v.Show.Owner==owner),"offer");
        int id=view[owner].Show.Id;
        for(int i=0;i<people;i++)
            if(i!=owner) await sockets[i].Command("joinFilm",0,run,id);
        await Wait(()=>view.All(v=>v.Show?.Id==id && v.Show.Count==people && v.Show.Started),"watch");
        for(int i=0;i<people;i++) await sockets[i].Command("cheerFilm",1+i,run,id);
        await Wait(()=>view.All(v=>v.Show?.Id==id &&
            v.Show.Cheers.Take(people).SequenceEqual(Enumerable.Range(1,people))),"shared cheers");
        await Wait(()=>view.All(v=>v.Show==null),"screening end");
        Require(view.All(v=>Wire.Encode(v.State)==result),"screening changed the result");
        screened++;
    }

    long Percentile95()
    {
        long target=(gaps.Sum()*95+99)/100;
        for(int i=0;i<gaps.Length;i++) if((target-=gaps[i])<=0) return (i+1)*10;
        return maxGap;
    }

    async Task Play(TimeSpan duration, CancellationTokenSource stop)
    {
        timer.Start();
        try {
            await Enter();
            do {
                if(stop.IsCancellationRequested) return;
                await Fight();
                await Watch();
                if(completed%2==0) await Regroup();
                completed++;
                Console.WriteLine($"SOAK {people}P t={timer.Elapsed.TotalSeconds:F1}s games={completed} resumes={recovered} " +
                    $"shows={screened} lobbies={regrouped} extended={studied} frames={frames} MiB={traffic/1048576.0:F1} max={largest}B " +
                    $"p95<{Percentile95()}ms maxGap={maxGap}ms applied={applied}/{commands}");
            } while(timer.Elapsed<duration);
        } catch {
            stop.Cancel();
            throw;
        } finally {
            foreach(var socket in sockets)
                if(socket!=null) await socket.Leave();
        }
    }

    public static async Task Run(Uri endpoint,Process relay,string period)
    {
        if(!endpoint.IsLoopback || !int.TryParse(period,out int minutes) || minutes is <1 or >720)
            throw new ArgumentException("--soak expects 1..720 minutes, loopback only");
        Console.WriteLine($"ENDURANCE START | 3 rooms, 9 clients | {minutes} min minimum plus the last match");
        using var stop=new CancellationTokenSource();
        var rooms=Enumerable.Range(2,3).Select(n=>new Endurance(endpoint,n)).ToArray();
        await Task.WhenAll(rooms.Select(room=>room.Play(TimeSpan.FromMinutes(minutes),stop)));
        relay.Refresh();
        Console.WriteLine($"ENDURANCE PASS | {rooms.Sum(r=>r.completed)} games, {rooms.Sum(r=>r.recovered)} resumes, " +
            $"{rooms.Sum(r=>r.screened)} screenings, {rooms.Sum(r=>r.applied)}/{rooms.Sum(r=>r.commands)} presses, " +
            $"{rooms.Sum(r=>r.regrouped)} lobbies, {rooms.Sum(r=>r.studied)} extensions, " +
            $"{rooms.Sum(r=>r.frames)} samples, largest {rooms.Max(r=>r.largest)} B, " +
            $"relay peak {relay.PeakWorkingSet64/1048576.0:F1} MiB, CPU {relay.TotalProcessorTime.TotalSeconds:F1}s");
    }
}
