using FestivalRelay;
using Sillyeok;

internal static class ReadingChecks
{
    static void Check(bool valid,string reason)
    {
        if(!valid) throw new InvalidOperationException("reading: "+reason);
    }

    public static void Run()
    {
        foreach(string op in new[]{Reading.Done,Reading.Undo,Reading.Extend}) {
            var request=new Request {Op=op,Run=42,Value=2,Code="omit",Name="omit",Ticket="omit",Screen=99};
            var forwarded=Wire.Decode<Request>(Wire.Encode(request.GuestCommand()));
            Check(forwarded.Op==op && forwarded.Value==2 && forwarded.Run==42 && forwarded.Screen==0 &&
                forwarded.Code==null && forwarded.Name==null && forwarded.Ticket==null,"forward only stage and run");
        }
        for(int n=2;n<=4;n++) {
            foreach(int tick in new[]{-1,0,Reading.Settled,Frame.IntroTicks-2,Frame.IntroTicks-1})
                Verify(n,tick,false);
            Verify(n,0,true);
            Verify(n,Frame.IntroTicks-1,true);
        }
        Console.WriteLine("READING PASS | 21 matched tournaments, 2-4 seats, expiry, extension, vote, stale messages, reconnect");
    }

    static void Verify(int n,int requestAt,bool skip)
    {
        uint seed=(uint)(100+n*11+requestAt);
        var server=new Rooms(()=>seed);
        var clients=new Rooms.Client[n];
        var links=new long[n];
        string code=null;
        for(int i=0;i<n;i++) {
            var joined=server.Enter(new Request{Protocol=Wire.Protocol,Op=i==0?"create":"join",Code=code,Hero=i,SupportsPayback=true});
            Check(joined.player!=null,"enter");
            clients[i]=joined.player;
            links[i]=joined.id;
            code=joined.player.Code;
        }
        Report View(int seat=0) {
            var report=Wire.Decode<Report>(server.Snapshot(clients[seat],links[seat]));
            Check(report.IsValid(),"report round-trip");
            return report;
        }
        void Send(int i,string op,int stage=0,int run=1) {
            Check(server.Receive(clients[i],links[i],new Request{Op=op,Run=run,Value=stage}),op);
        }
        void Step(int ticks) { for(int t=0;t<ticks;t++) server.Tick(); }
        Send(0,Reading.Extend);
        var lobby=View();
        lobby.Readers.Reader=1;
        Check(!lobby.IsValid(),"reading outside draw");
        for(int i=0;i<n;i++) Send(i,"ready",1);
        var expected=new Match(seed,Enumerable.Range(0,n).ToArray());
        void Same(string label) => Check(Wire.Encode(expected.State)==Wire.Encode(View().State),label);
        Same("initial hand");
        Send(0,Reading.Extend,0,0);
        Send(1,Reading.Done,1);
        Send(1,Reading.Extend,-1);
        var initial=View();
        Check(!initial.Readers.Used && initial.Readers.Count==0,"ignore wrong match and stage");
        foreach(var broken in new[]{new Reading{Confirmed=1<<n},new Reading{Reader=n+1},
            new Reading{Reader=-1},new Reading{Remaining=1},new Reading{Reader=1,Remaining=-1},
            new Reading{Reader=1,Remaining=Reading.Extra+1}}) {
            initial.Readers=broken;
            Check(!initial.IsValid(),"reject invalid timer");
        }

        int elapsed=0;
        if(requestAt>=0) {
            Step(requestAt);
            elapsed+=requestAt;
            Send(1,Reading.Done);
            Send(1,Reading.Done);
            Check(View().Readers.Count==1,"repeated done is idempotent");
            Send(1,Reading.Extend);
            Send(0,Reading.Extend);
            Check(View().Readers.Reader==2 && View().Readers.Remaining==Reading.Extra && !View().Readers.Ready(1),
                "first extension only, clear requester vote");
            Send(1,Reading.Done);
            var lost=View(1);
            server.Exit(clients[1],links[1]);
            var pending=View();
            Check(!pending.Readers.Ready(1) && pending.Readers.Used,"drop vote on disconnect, retain shared limit");
            pending.Readers.Confirmed|=2;
            Check(!pending.IsValid(),"impossible offline vote");
            var back=server.Enter(new Request {Op="resume",Code=code,Ticket=lost.Ticket,Protocol=Wire.Protocol,SupportsPayback=true});
            Check(back.player==clients[1],"restore seat");
            links[1]=back.id;
            Send(0,Reading.Done);
            Send(0,Reading.Undo);
            Check(View(1).Readers.Count==0,"withdraw");
            if(skip) {
                for(int i=1;i<n;i++) Send(i,Reading.Done);
                Step(1);
                Check(View().State.Phase==Phase.Draw && View().Readers.Count==n-1,"partial vote cannot skip");
                Send(0,Reading.Done);
                Step(1);
            }
        }
        if(!skip) {
            int full=Frame.IntroTicks+(requestAt<0?0:Reading.Extra);
            Step(full-elapsed-1);
            if(requestAt>=0) Send(0,Reading.Extend);
            var last=View();
            Check(last.State.Phase==Phase.Draw && last.State.Age==Frame.IntroTicks-1 &&
                last.Readers.Remaining==0,"last draw tick and no extension stacking");
            Step(1);
        }
        for(int t=0;t<Frame.IntroTicks;t++) expected.Tick();
        Same("exact fight opening");
        Send(0,Reading.Extend);
        Send(1,Reading.Done);
        var live=View();
        Check(live.State.Age==0 && live.State.Phase==Phase.Fight && !live.Readers.Used && live.Readers.Count==0,
            "no draw flags in fight");
        bool later=false;
        while(expected.State.Phase!=Phase.Result && expected.State.Now<30000) {
            if(expected.State.Phase==Phase.Draw && expected.State.Age==0) {
                later=true;
                int stage=expected.State.Stage;
                Send(0,Reading.Done,stage-1);
                Send(1,Reading.Extend,stage-1);
                Check(!View().Readers.Used && View().Readers.Count==0,"stale stage cannot extend or vote");
                if(skip) {
                    Send(0,Reading.Extend,stage);
                    for(int i=0;i<n;i++) Send(i,Reading.Done,stage);
                    for(int t=0;t<Frame.IntroTicks;t++) expected.Tick();
                    Step(1);
                    Same("later stage exact opening");
                    continue;
                }
            }
            expected.Tick();
            server.Tick();
        }
        Check(expected.State.Phase==Phase.Result && later==(expected.State.Stage>0),"tournament end");
        Same("same health, seals, action results, bingo, highlights and awards");
        for(int i=0;i<n;i++) Send(i,"ready",1);
        Send(0,Reading.Extend);
        Send(1,Reading.Done);
        var next=View();
        Check(next.Run==2 && !next.Readers.Used && next.Readers.Count==0,"no stale rematch");
    }
}
