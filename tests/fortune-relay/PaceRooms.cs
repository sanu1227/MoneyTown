using Sillyeok;
using FestivalRelay;

// Compare the relay to the same unaccelerated Match. A room owns the clock,
// never the tickets, gestures or per-player RNG streams of a second machine.
internal static class PaceRooms
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new Exception("Room pace: "+message);
    }

    static Request Hello(string code,int seat,bool night,bool modern=true) => new Request {
        Op=code==null?"create":"join",Code=code,Protocol=Wire.Protocol,Hero=seat,
        SupportsLobby=true,SupportsPayback=true,SupportsTurns=true,SupportsBlack=true,
        SupportsGold=true,SupportsStunts=true,SupportsMix=true,SupportsSignals=true,
        SupportsCarry=true,SupportsTraffic=true,SupportsClauses=true,SupportsBands=true,
        SupportsTape=true,SupportsVisitors=true,SupportsHabits=true,SupportsPace=modern,SupportsDetours=modern,SupportsRecipes=modern,SupportsMasks=modern,SupportsRibbons=modern,SupportsBooths=modern,SupportsTransfers=modern,SupportsTandems=modern,SupportsBonuses=modern,SupportsParades=modern,SupportsRescues=modern,SupportsDrinks=modern,SupportsCharms=modern,SupportsDodges=modern,SupportsKicks=modern,SupportsTunes=modern,SupportsScratches=modern,
        Expedition=code==null && night,Shelf=1
    };

    // 0.93 supports the current turn rules, but has no random flag in its
    // handshake and sends the prior fixed-level confirmation while waiting.
    static void CheckPriorClient(bool night)
    {
        int draws=0;
        var hub=new Rooms(()=>41,night?"ABCDEF234567":null,()=>{ draws++; return 4; });
        var create=Hello(null,0,night);
        create.Value=Request.RandomDifficulty;
        var host=hub.Enter(create);
        Check(host.error==null,"open mixed room");
        var old=Hello(host.player.Code,1,night);
        Check(old.SupportsBlack && old.Value==0,"fixed lobby guest from 0.93");
        var peer=hub.Enter(old);
        Check(peer.error==null,"join with previous client");
        var before=Wire.Decode<Report>(hub.Snapshot(host.player,host.id));
        Check(before.RandomLevel && before.NewRules && before.Level==0,"wait for both clients");
        Check(hub.Receive(peer.player,peer.id,new Request {Op="ready",Value=1,Screen=Shift.Confirmation(0,false)}),
            "previous lobby confirmation");
        Check(hub.Receive(host.player,host.id,new Request {Op="ready",Value=1,Screen=Shift.Confirmation(0,false,random:true)}),
            "new lobby confirmation");
        var a=Wire.Decode<Report>(hub.Snapshot(host.player,host.id));
        var b=Wire.Decode<Report>(hub.Snapshot(peer.player,peer.id));
        Check(a.IsValid() && b.IsValid() && a.Playing && b.Playing && draws==1 && a.Level==4 &&
            a.State.Turn.Level==4 && b.Level==4 && b.State.Turn.Level==4,"0.93 and current share one level");
        b.RandomLevel=false;
        Check(b.IsValid(),"previous client does not need the new flag in combat");
        Console.WriteLine($"ROOM_PREVIOUS_OK night={night} draws={draws} level={b.Level}");
    }

    static void CheckRandomDifficulty(bool night)
    {
        CheckPriorClient(night);
        int draws=0;
        int[] expected={5,5,1,0,2,3,4};
        var hub=new Rooms(()=>771,night?"ABCDEF234567":null,()=>expected[draws++]);
        var create=Hello(null,0,night);
        create.Value=Request.RandomDifficulty;
        create.Level=2;
        Check(hub.Enter(create).error!=null,"cannot force level on random room");
        create.Level=0;
        var host=hub.Enter(Wire.Decode<Request>(Wire.Encode(create)));
        Check(host.error==null,"random host");
        string code=host.player.Code;
        var join=Hello(code,1,night);
        join.Value=Request.RandomDifficulty;
        var guest=hub.Enter(join);
        Check(guest.error==null,"random guest");
        Report View(bool peer=false) {
            var p=peer?guest:host;
            var report=Wire.Decode<Report>(hub.Snapshot(p.player,p.id));
            Check(report.IsValid() && report.RandomLevel,"valid random room");
            return report;
        }
        void Send(bool peer,string op,int value,int run) {
            var p=peer?guest:host;
            Check(hub.Receive(p.player,p.id,new Request{Op=op,Run=run,Value=value,
                Screen=op=="ready"?Shift.Confirmation(0,false,random:true):0}),"random command");
        }
        // The level field remains zero for both a fixed standard lobby and a
        // lobby that will draw later. Neither approval can cross that change.
        Send(false,"ready",1,0);
        Check(View().Seats[0].Ready,"one approval before a mixed join");
        var previous=hub.Enter(new Request{Op="join",Code=code,Protocol=Wire.Protocol,Hero=2,
            SupportsTurns=true,SupportsLobby=true,SupportsPayback=true});
        Check(previous.error==null && !View().NewRules && !View().Seats[0].Ready,"joining older peer clears ready");
        Send(true,"ready",1,0);
        Check(!View().Seats[1].Ready,"stale approval of random");
        void Fixed(bool peer) {
            var p=peer?guest:host;
            Check(hub.Receive(p.player,p.id,new Request{Op="ready",Value=1}),"fixed approval");
        }
        Fixed(false); Fixed(true);
        Check(View().Seats[0].Ready && View().Seats[1].Ready && draws==0,"wait for older peer");
        hub.Exit(previous.player,previous.id,true);
        Fixed(true);
        Check(!View().Playing && View().NewRules && !View().Seats[0].Ready && !View().Seats[1].Ready &&
            draws==0,"leave never rolls and a delayed fixed approval stays rejected");
        for(int run=0;run<expected.Length;run++) {
            if(run==0 || run==2) {
                Send(false,"level",4,run);
                Send(true,"ready",1,run);
                Check(!View().Playing && View(true).Level==0 && draws==run,"no lobby draws or manual selection");
                Send(false,"ready",1,run);
            } else {
                Send(false,"next",1,run);
                Check(draws==run && View(true).CanRegroup,"one vote does not draw");
                Send(true,"next",1,run);
            }
            Send(false,"next",1,run);
            var a=View(); var b=View(true);
            Check(a.Playing && a.Run==run+1 && a.Level==expected[run] && a.Level==b.State.Turn.Level &&
                a.Level==a.State.Turn.Level && draws==run+1,"one shared draw");
            if(run==0) {
                hub.Exit(guest.player,guest.id);
                var resume=Hello(code,1,night);
                resume.Op="resume"; resume.Ticket=b.Ticket; resume.Value=Request.RandomDifficulty;
                guest=hub.Enter(resume);
                Check(guest.error==null && View(true).Level==a.Level && draws==1,"reconnect preserves difficulty");
            }
            for(int i=0;i<100000;i++) {
                if(i%500==0 && View().CanRegroup) break;
                hub.Tick();
            }
            Check(View().CanRegroup && View(true).Level==expected[run] && draws==run+1,"stable through results");
            if(run==1) {
                Send(true,"next",2,2); Send(false,"next",2,2);
                Check(!View().Playing && View().Level==0 && draws==2,"regroup clears old level");
            }
        }
        Console.WriteLine($"ROOM_RANDOM_OK night={night} draws={draws} resume=1 regroup=1");
    }

    static void CheckLobby(bool night)
    {
        var hub=new Rooms(()=>771);
        var leader=hub.Enter(Hello(null,0,night));
        Check(leader.error==null,"host");
        var code=leader.player.Code;
        using var original=new SemaphoreSlim(0,1);
        var guest=hub.Enter(Hello(code,1,night),original);
        Check(guest.error==null,"guest");
        Report View() => Wire.Decode<Report>(hub.Snapshot(leader.player,leader.id));
        void Send(int seat,string op,int value,int screen=0,int run=0) {
            var p=seat==0?leader:guest;
            Check(hub.Receive(p.player,p.id,new Request {Op=op,Value=value,Run=run,Screen=screen}),"send");
        }
        Check(new Request{Op="pace",Value=1}.GuestCommand()==null,"owner command excluded");
        Check(View().PaceRules && View().Pace==0,"normal start");
        Send(1,"ready",1);
        Send(1,"pace",2);
        Send(0,"pace",int.MaxValue);
        Send(0,"pace",-1);
        Send(0,"pace",2,run:1);
        Send(0,"pace",0);
        Check(View().Pace==0 && View().Seats[1].Ready,"invalid and unchanged speed retain ready");
        Send(0,"pace",2);
        Check(View().Pace==2 && !View().Seats.Any(x=>x.Ready),"speed resets everyone");
        Send(1,"ready",1);
        Check(!View().Seats[1].Ready,"stale approval after speedup");
        int fast=Shift.Confirmation(0,false,false,2);
        Send(1,"ready",1,fast);
        Check(View().Seats[1].Ready,"explicit confirmation");
        var broken=View();
        broken.PaceRules=false;
        Check(!broken.IsValid(),"rate without capability");
        broken.PaceRules=true;
        broken.Pace=3;
        Check(!broken.IsValid(),"invalid speed");
        var old=hub.Enter(Hello(code,2,night,false));
        Check(old.error==null && !View().PaceRules && View().Pace==0 && !View().Seats.Any(x=>x.Ready),
            "older join resets speed and ready");
        Send(0,"pace",1);
        Check(View().Pace==0,"older guest locks clock");
        hub.Exit(old.player,old.id,true);
        Check(View().PaceRules && View().Pace==0,"leaving guest restores option only");
        // A lobby client can resume while the original connection is still
        // alive. A capability downgrade must not strand the host at 2x.
        Send(0,"pace",2);
        Send(0,"ready",1,fast);
        var swap=Hello(code,1,night,false);
        swap.Op="resume";
        swap.Ticket=Wire.Decode<Report>(hub.Snapshot(guest.player,guest.id)).Ticket;
        guest=hub.Enter(swap);
        Check(guest.error==null && View().IsValid() && View().Pace==0 &&
            !View().PaceRules && !View().Seats[0].Ready,"lobby resume resets speed");
        swap.SupportsPace=swap.SupportsDetours=swap.SupportsRecipes=swap.SupportsMasks=swap.SupportsRibbons=swap.SupportsBooths=swap.SupportsTransfers=swap.SupportsTandems=true;
        guest=hub.Enter(swap);
        Check(guest.error==null && View().PaceRules && View().Pace==0,"re-enable on new connection");
        Send(0,"pace",2);
        Send(1,"ready",1,fast); Send(0,"ready",1,fast);
        Check(View().Playing && View().Pace==2,"start");
        Send(0,"pace",1,run:1);
        Check(View().Pace==2,"in-game rate is fixed");
        var from=Wire.Decode<Report>(hub.Snapshot(guest.player,guest.id));
        hub.Exit(guest.player,guest.id);
        var resume=Hello(code,1,night,false);
        resume.Op="resume"; resume.Ticket=from.Ticket;
        Check(hub.Enter(resume).error!=null,"old client cannot resume a fast run");
        resume.SupportsPace=resume.SupportsDetours=resume.SupportsRecipes=resume.SupportsMasks=resume.SupportsRibbons=resume.SupportsBooths=resume.SupportsTransfers=resume.SupportsTandems=resume.SupportsBonuses=resume.SupportsParades=resume.SupportsRescues=resume.SupportsDrinks=resume.SupportsCharms=resume.SupportsDodges=resume.SupportsKicks=resume.SupportsTunes=resume.SupportsScratches=true;
        using var restored=new SemaphoreSlim(0,1);
        var back=hub.Enter(resume,restored);
        Check(back.error==null && Wire.Decode<Report>(hub.Snapshot(back.player,back.id)).Pace==2,
            "same pace on resume");
        for(int i=0;i<1000 && restored.CurrentCount==0;i++) hub.Tick();
        Check(restored.Wait(0) && !original.Wait(0),"only the new connection receives a launch");
        hub.Exit(back.player,back.id);
        Check(back.player.Launch==null,"release disconnected sender");
    }

    static void CheckOpening(int count)
    {
        var heroes=Enumerable.Range(0,count).ToArray();
        uint seed=1;
        int[] Deal(bool spread) => Match.ForRoom(seed,heroes,true,spread).State.Starts[0].Stamps;
        while(seed<1000 && Deal(false).SequenceEqual(Deal(true))) seed++;
        Check(seed<1000,"sample a changed opening");
        // One older peer anywhere in the room preserves the previous deal.
        for(int old=-1;old<count;old++) {
            var hub=new Rooms(()=>seed);
            var clients=new (Rooms.Client player,long id,string error)[count];
            string code=null;
            for(int i=0;i<count;i++) {
                var a=clients[i]=hub.Enter(Hello(code,i,false,i!=old));
                Check(a.error==null,"open quick lobby");
                code=a.player.Code;
            }
            foreach(var p in clients) Check(hub.Receive(p.player,p.id,new Request{Op="ready",Value=1}),"ready quick");
            int[] expected=Deal(old<0);
            Report View(int seat) {
                var p=clients[seat];
                var report=Wire.Decode<Report>(hub.Snapshot(p.player,p.id));
                Check(report.IsValid() && report.Playing && report.State.Starts[0].Stamps.SequenceEqual(expected),
                    "same published first seals");
                return report;
            }
            for(int i=0;i<count;i++) View(i);
            int last=count-1;
            var restore=Hello(code,last,false,last!=old);
            restore.Op="resume";
            restore.Ticket=View(last).Ticket;
            hub.Exit(clients[last].player,clients[last].id);
            clients[last]=hub.Enter(restore);
            Check(clients[last].error==null,"resume preserved lobby");
            View(last);
        }
    }

    static bool Accelerate(Frame s)
    {
        var t=s.Turn;
        return s.Phase==Phase.Fight && t.Step==TurnStep.Acting &&
            (t.Kind==Surprise.Normal || t.Kind==Surprise.Ride) &&
            s.Cause!=Technique.Overtime && s.Now-s.SlowAt>=22 && !GoldTicket.Applies(t);
    }

    static int snapshots,contacts,waited,rare,turns;
    static int frames,pushes,previousPushes,advanced,burstChecks;
    static int lastQuick,lastStreet,lastBoss;
    static (int real,int simulated) Play(uint seed,int count,bool night,int speed,bool measure=false)
    {
        var hub=new Rooms(()=>seed);
        using var notice=new SemaphoreSlim(0,1);
        using var slow=new SemaphoreSlim(0,1);
        var players=new (Rooms.Client player,long id,string error)[count];
        string code=null;
        for(int i=0;i<count;i++) {
            players[i]=hub.Enter(Hello(code,i,night),i==0?notice:i==count-1?slow:null);
            Check(players[i].error==null,"enter");
            code=players[i].player.Code;
        }
        Report View(int i=0) {
            var report=Wire.Decode<Report>(hub.Snapshot(players[i].player,players[i].id));
            Check(report.IsValid() && report.Pace==speed && report.PaceRules,"valid state "+snapshots);
            if(!measure) snapshots++;
            return report;
        }
        void Send(int i,string op,int value,int screen=0,int run=0) =>
            Check(hub.Receive(players[i].player,players[i].id,new Request {
                Op=op,Value=value,Run=run,Screen=screen}),op);
        int level=measure?0:(int)(seed%6);
        Send(0,"level",level); Send(0,"pace",speed);
        for(int i=0;i<count;i++) Send(i,"ready",1,Shift.Confirmation(level,false,false,speed));
        var heroes=Enumerable.Range(0,count).ToArray();
        var match=(night?Match.ForNight(seed,heroes,new NightRoutes(seed).Next()):
            Match.ForRoom(seed,heroes,true,spread:true)).WithTurns(true,level);
        var s=match.State;
        if(night) s.Night.Id=View().State.Night.Id;
        int owed=0,real=0,simulated=0;
        bool timed=measure;
        var updates=new InternetGame.GuestUpdates();
        int sentAt=0,pairs=0;
        bool lastRound=false,lastLeader=false;
        Report priorReport=null,airborne=null;
        while(s.Phase!=Phase.Result) {
            Check(++real<100000,"run ends");
            bool input=false;
            if(s.Picking && !timed) {
                Check(s.Turn.Waited==waited%(TurnTable.OnlineSeconds*Frame.Rate),"selection open");
                if(s.Turn.Waited==TurnTable.OnlineSeconds*Frame.Rate-1) timed=true;
                waited++;
            } else if(s.Picking && s.Turn.Waited==(measure?Frame.Rate*2:4)) {
                if(!measure) turns++;
                input=true;
                for(int i=0;i<count;i++) {
                    int action=5+(i+s.Turn.Id)%4;
                    Send(i,"stamp",action,s.Turn.Id,1);
                    Check(match.Stamp(i,s.Turn.Id,action),"sealed input");
                }
            }
            bool active=Accelerate(s);
            if(!active) owed=0;
            else owed+=speed;
            if(!measure && s.Phase==Phase.Fight && !s.Picking && s.Turn.Kind!=Surprise.Normal &&
                s.Turn.Kind!=Surprise.Ride) rare++;
            var prior=s.Latest;
            match.Tick(); simulated++;
            if(owed>=2 && Accelerate(s)) { match.Tick(); simulated++; owed-=2; }
            if(!Accelerate(s)) owed=0;
            hub.Tick();
            bool strike=s.Latest!=null && prior!=s.Latest;
            if(!measure) {
                Check(notice.Wait(0)==strike,"exact direct launch including history rotation");
                bool sent=updates.Due(players[0].player,input);
                bool old=input || real%2==0;
                Check(sent==(strike || input || real-sentAt==2),"one quiet tick between guest reports");
                if(sent) { pushes++; sentAt=real; }
                if(sent && (pairs<3 || !lastRound || night && s.Night.Boss && !lastLeader)) {
                    // Compress three real reports for one remote seat into two
                    // draws, without editing the hit or the serialized state.
                    var report=View(count-1);
                    bool ending=s.Phase==Phase.Replay;
                    bool leader=night && s.Night.Boss;
                    if(priorReport?.State?.Phase==Phase.Fight && airborne?.State?.Phase==s.Phase &&
                        (ending ? !(leader?lastLeader:lastRound) : s.Phase==Phase.Fight && pairs<3) &&
                        priorReport.State.RoundKey==s.RoundKey && !priorReport.State.Picking && !s.Picking &&
                        priorReport.State.Turn.Id==s.Turn.Id && s.Latest!=null && s.Latest.Delta<0 &&
                        s.Latest.Cause!=Technique.Overtime && airborne.State.Latest?.At==s.Latest.At &&
                        priorReport.State.Latest?.At!=s.Latest.At && airborne.State.Now<s.Latest.At+2 &&
                        s.Now>=s.Latest.At+2 && s.Now<=s.Latest.At+5) {
                        Check(ReportInbox.FlightPair(priorReport,airborne,report,priorReport.State.Now,2),
                            "two genuine reports from one attack");
                        if(!ending) { pairs++; burstChecks++; }
                        else if(leader) { lastLeader=true; lastBoss++; }
                        else {
                            lastRound=true;
                            if(night) lastStreet++; else lastQuick++;
                        }
                    }
                    priorReport=airborne; airborne=report;
                }
                if(old) previousPushes++;
                frames++;
                if(strike) {
                    contacts++;
                    if(!old) advanced++;
                    Check(sent && s.Now-s.Latest.At<2,"guests sent the launch before contact");
                }
            }
            if(s.Phase==Phase.Result || !measure && (real%83==0 || strike || real<=TurnTable.OnlineSeconds*Frame.Rate+2)) {
                var seen=View(snapshots%count).State;
                Check(Wire.Encode(s)==Wire.Encode(seen),
                    $"clock mismatch night={night} seats={count} speed={speed} tick={real} expected={s.Now} got={seen.Now}");
            }
        }
        if(!measure) Check(pairs==3,"live room burst coverage "+night+"x"+count+" speed="+speed+" count="+pairs);
        if(!measure) Check(slow.Wait(0) && !slow.Wait(0),"slow receiver coalesces all launches");
        Check(timed,"at least one auto choice");
        return (real,simulated);
    }

    // Count in-process relay ticks after lobby approval with a fixed 2-second
    // think time. No fast-forward vote and no extra reading time are used.
    public static void Measure(int samples)
    {
        Check(samples>=1 && samples<=10000,"sample limit");
        foreach(bool night in new[]{false,true}) for(int n=2;n<=4;n++) {
            int count=n;
            var values=new int[samples*3];
            Parallel.For(0,samples,new ParallelOptions { MaxDegreeOfParallelism=4 },i=>{
                uint seed=unchecked(2571649u+(uint)i*2654435761u);
                int baseline=0;
                for(int speed=0;speed<3;speed++) {
                    var run=Play(seed,count,night,speed,true);
                    if(speed==0) baseline=run.simulated;
                    Check(run.simulated==baseline,"same ticks at every speed");
                    values[speed*samples+i]=run.real;
                }
            });
            for(int i=0;i<3;i++) {
                Array.Sort(values,i*samples,samples);
                double At(int pct)=>values[i*samples+(samples-1)*pct/100]/(double)Frame.Rate;
                Console.WriteLine($"ROOM_TIME night={night} players={count} speed={i} seeds={samples} p10={At(10):F2}s p50={At(50):F2}s p90={At(90):F2}s");
            }
        }
    }

    static void CheckReportBursts()
    {
        var box=new ReportInbox();
        bool Keep(string a,string b)=>a=="launch" && b=="landed";
        box.Put("older",1); box.Put("launch",2); box.Put("landed",3);
        Check(box.Take(Keep,4)=="launch" && box.Take(Keep,5)=="landed" && box.Take(Keep,6)==null,
            "one airborne frame before the same hit, no replay");
        // The first of three reports is the only one still in flight.
        box.Put("launch",8); box.Put("touch",39); box.Put("landed",71);
        Check(box.Take(Keep,73)=="launch" && box.Take(Keep,74)=="landed" && box.Take(Keep,75)==null,
            "third-newest report preserves the only launch within 65 ms");
        box.Put("launch",8); box.Put("touch",39); box.Put("landed",71);
        Check(box.Take(Keep,74)=="landed" && box.Take(Keep,75)==null,"discard a stale third report");
        box.Put("launch",77); box.Put("launch",78); box.Put("late",79); box.Put("landed",80);
        int comparisons=0;
        Check(box.Take((a,b)=>{ comparisons++; return false; },81)=="landed" && comparisons==2,
            "bounded work even after a longer burst");
        box.Put("launch",82); box.Put("launch2",83); box.Put("landed",84);
        Check(box.Take((a,b)=>a.StartsWith("launch"),85)=="launch2" && box.Take(null,86)=="landed",
            "prefer closest airborne state");
        box.Put("launch",int.MaxValue-2); box.Put("touch",int.MaxValue); box.Put("landed",int.MinValue);
        Check(box.Take(Keep,int.MinValue+2)=="launch" && box.Take(null,int.MinValue+4)=="landed",
            "three reports across clock wrap");
        box.Put("launch",7); box.Put("landed",8);
        Check(box.Take(Keep,9)=="launch","one deferred frame");
        box.Put("vote",10);
        Check(box.Take(Keep,11)=="vote" && box.Take(Keep,12)==null,"never queue behind a vote");
        box.Put("launch",13); box.Put("landed",14);
        Check(box.Take(null,15)=="landed","latest outside combat");
        box.Put("launch",16); box.Put("landed",94);
        Check(box.Take(Keep,95)=="landed","no catch-up after suspension");
        box.Put("launch",int.MaxValue); box.Put("landed",int.MinValue);
        Check(box.Take(Keep,int.MinValue+2)=="launch" && box.Take(null,int.MinValue+4)=="landed","clock wrap");
        box.Put("launch",1); box.Put("landed",2);
        Check(box.Take((a,b)=>{ box.Put("fresh",4); return Keep(a,b); },3)=="launch" &&
            box.Take(Keep,5)=="fresh" && box.Take(null,6)==null,"packet during decoding wins next draw");

        Report Snapshot(int tick,bool hit) {
            var state=new Match(21,0,1,2,3).WithTurns(true).State;
            state.Phase=Phase.Fight;
            state.Turn.Step=TurnStep.Acting;
            state.Now=tick;
            if(hit) state.Hits.Add(new Impact { From=1,To=2,Delta=-3,Root=1,At=40 });
            return new Report {Protocol=Wire.Protocol,Playing=true,State=state,Run=4,Self=1};
        }
        var before=Snapshot(39,false);
        var first=Snapshot(40,true);
        var second=Snapshot(42,true);
        bool Pair(float shown=40)=>ReportInbox.FlightPair(before,first,second,shown,2);
        for(int early=0;early<3;early++) for(int late=1;late<=6;late++) {
            first.State.Now=40+early; second.State.Now=40+late;
            Check(Pair()==(early<2 && late>=2 && late<=5),"flight overlap "+early+"/"+late);
        }
        first.State.Now=41;
        second.Pace=2;
        for(int late=2;late<=9;late++) {
            second.State.Now=40+late;
            Check(Pair()==(late<=7),"accelerated flight boundary "+late);
        }
        second.State.Now=47;
        Check(!Pair(42),"never replay an impact that has already been shown");
        second.State.Turn.Step=TurnStep.Landing;
        Check(!Pair(),"do not extend the window after accelerated acting");
        second.State.Turn.Step=TurnStep.Acting;
        second.Pace=0;
        second.State.Now=43;
        Check(Pair(41.99f) && !Pair(42),"never repeat a contact");
        first.Run++; Check(!Pair(),"rematch"); first.Run--;
        first.Self++; Check(!Pair(),"seat"); first.Self--;
        first.State.Stage++; Check(!Pair(),"round"); first.State.Stage--;
        first.State.Latest.At--; Check(!Pair(),"older strike"); first.State.Latest.At++;
        first.State.Latest.Delta=0; Check(!Pair(),"wrong result"); first.State.Latest.Delta=-3;
        first.State.Phase=Phase.Replay;
        Check(!Pair(),"mixed phases");
        second.State.Phase=Phase.Replay;
        first.State.Since=second.State.Since=40;
        first.State.Team=second.State.Team=60;
        first.State.Enemy=second.State.Enemy=0;
        Check(Pair() && !Pair(42),"last live contact before the highlight");
        first.State.Since++; Check(!Pair(),"other replay start"); first.State.Since--;
        second.State.Team--; Check(!Pair(),"changed result"); second.State.Team++;
        first.State.Enemy=second.State.Enemy=3;
        Check(!Pair(),"no finish without a knockout");
        first.State.Team=second.State.Team=0;
        Check(Pair(),"the team can lose on the last strike");
        second.State.Now=54; Check(!Pair(),"do not rewind a highlight");
        second.State.Now=43;
        first.State.Phase=second.State.Phase=Phase.Fight;
        before.State.Hits.Add(first.State.Latest);
        Check(!Pair(),"already in flight");
        Console.WriteLine("REPORT_BURSTS_OK offsets=18 turns=1 timeout=1 wrap=1 triple=5 fast=8");
    }

    public static void Run()
    {
        CheckReportBursts();
        for(int count=2;count<=4;count++) CheckOpening(count);
        Console.WriteLine("ROOM_SEALS_OK modern=3 mixed=9 resume=12");
        foreach(bool night in new[]{false,true}) {
            CheckRandomDifficulty(night);
            CheckLobby(night);
            foreach(int count in new[]{2,3,4}) {
                uint seed=(uint)(39956+count);
                var a=Play(seed,count,night,0);
                var b=Play(seed,count,night,1);
                var c=Play(seed,count,night,2);
                Check(a.real==a.simulated && a.real==b.simulated && b.simulated==c.simulated &&
                    c.real<b.real && b.real<a.real,"tied simulated clocks, faster real clocks");
                Console.WriteLine($"PACE_RUN night={night} seats={count} ticks={a.real}/{b.real}/{c.real}");
            }
        }
        Check(waited==18*Frame.Rate*TurnTable.OnlineSeconds && rare>0 && turns>0,"full choice windows");
        Check(advanced>0 && pushes<=previousPushes+advanced,"bounded extra reports");
        Check(lastQuick>0 && lastStreet>0 && lastBoss>0,"finishing flight coverage");
        Console.WriteLine($"FINAL_BURSTS_OK quick={lastQuick} street={lastStreet} boss={lastBoss}");
        Console.WriteLine($"REAL_BURSTS_OK pairs={burstChecks} rooms=18");
        Console.WriteLine($"DIRECT_LAUNCH_OK ticks={frames} contacts={contacts} rejoin=2 slow=18");
        Console.WriteLine($"GUEST_LAUNCH_OK ticks={frames} pushes={pushes} before={previousPushes} advanced={advanced}");
        Console.WriteLine($"ROOM_PACE_OK frames={snapshots} contacts={contacts} turns={turns} rareTicks={rare} waiting={waited}");
    }
}
