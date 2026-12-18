using FestivalRelay;
using Sillyeok;

static class BufferedChecks
{
    static void Check(bool valid,string message)
    {
        if(!valid) throw new InvalidOperationException("Input buffer: "+message);
    }

    public static void Run()
    {
        for(int n=2;n<=4;n++) Verify(n);
        Console.WriteLine("INPUT BUFFER PASS | 2,3,4 | cooldown, priority, resume, jitter, round boundary");
    }

    static void Verify(int count)
    {
        // A second round is required to detect leakage through the draw.
        uint seed=1;
        int[] heroes=Enumerable.Range(0,count).ToArray();
        for(;seed<128;seed++) {
            var sample=new Match(seed,heroes);
            while(sample.State.Phase!=Phase.Replay) sample.Tick();
            if(sample.State.Team>0) break;
        }
        Check(seed<128,"qualifier win");
        var idle=new Match(seed,heroes);
        var s=idle.State;
        var server=new Rooms(()=>seed);
        var clients=new Rooms.Client[count];
        var ids=new long[count];
        for(int i=0;i<count;i++) {
            var entry=server.Enter(new Request{Op=i==0?"create":"join",Protocol=Wire.Protocol,Hero=i,
                SupportsPayback=true,Code=i==0?null:clients[0].Code});
            Check(entry.error==null,"join");
            clients[i]=entry.player;
            ids[i]=entry.id;
        }
        Report Read(int seat=0) {
            var r=Wire.Decode<Report>(server.Snapshot(clients[seat],ids[seat]));
            Check(r.IsValid() && r.State.Now==s.Now && r.State.Phase==s.Phase &&
                  r.State.Team==s.Team && r.State.Enemy==s.Enemy,"same clock and health as idle");
            return r;
        }
        void Send(int i,int value,string op="press") =>
            Check(server.Receive(clients[i],ids[i],new Request{Op=op,Value=value}),"command");
        void Advance(int ticks) {
            for(int t=0;t<ticks;t++) { idle.Tick(); server.Tick(); }
        }
        for(int i=0;i<count;i++) Send(i,1,"ready");
        Send(0,6);
        Advance(Frame.IntroTicks);
        Check(Read().State.Players[0].Inputs==0,"ignore during draw");
        Send(0,1);
        Send(0,2);
        Send(0,8);
        Send(0,5);
        Send(0,4);
        Send(0,0);
        Send(0,9);
        Send(0,int.MaxValue);
        Send(1,6);
        Send(1,8);
        var guest=Read(1);
        server.Exit(clients[1],ids[1]);
        var rejoin=server.Enter(new Request{Op="resume",Protocol=Wire.Protocol,Ticket=guest.Ticket,
            SupportsPayback=true,Code=clients[0].Code});
        Check(rejoin.error==null && rejoin.player==clients[1],"resume");
        Check(!server.Receive(clients[1],ids[1],new Request{Op="press",Value=8}),"stale socket ignored");
        ids[1]=rejoin.id;
        Advance(6);
        var p=Read().State.Players;
        Check(p[0].Inputs==1 && p[0].Verb==1,"no early movement");
        Advance(1);
        p=Read().State.Players;
        Check(p[0].Inputs==2 && p[0].Verb==5 && p[0].MoveAt==s.Now,"last deliberate on tick seven");
        Check(p[1].Inputs==1 && p[1].Verb==6,"cancel guest action on reconnect");
        Advance(7);
        Check(Read().State.Players[0].Inputs==2,"only one action carried over");

        // First packet after each new step arrives 1..5 ticks early on
        // different seats. The server must preserve the full recovery time.
        int[] before=Read().State.Players.Select(f=>f.Inputs).ToArray();
        for(int step=0;step<12;step++) {
            for(int i=0;i<count;i++) Send(i,1+(i+step)%8);
            int ahead=1+step%5;
            Advance(7-ahead);
            for(int i=0;i<count;i++) Send(i,1+(i+step+1)%8);
            Advance(ahead);
            p=Read().State.Players;
            for(int i=0;i<count;i++)
                Check(p[i].Inputs==before[i]+(step+1)*2 && p[i].MoveAt==s.Now &&
                      p[i].Verb==1+(i+step+1)%8,"independent taps on each seat");
            Advance(7);
        }

        while(s.Phase==Phase.Fight) {
            idle.Tick();
            if(s.Phase==Phase.Replay) { Send(0,5); Send(0,8); }
            server.Tick();
        }
        Check(s.Phase==Phase.Replay,"end of opening fight");
        int total=Read().State.Players[0].Inputs;
        Send(0,7);
        Advance(Frame.ReplayTicks+Frame.IntroTicks+8);
        Check(s.Stage==1 && Read().State.Players[0].Inputs==total,"no taps leaking through a replay");
    }
}
