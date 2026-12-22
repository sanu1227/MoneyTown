using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Sillyeok;
using FestivalRelay;

static void Check(bool value, string reason) {
    if(!value) throw new Exception(reason);
}
static Report View(Rooms hub, Rooms.Client seat,long id) =>
    Wire.Decode<Report>(hub.Snapshot(seat,id));

static void VerifyMarketReports()
{
    int guests=0,twins=0,pouches=0,paybacks=0,finals=0,largest=0;
    for(int n=2;n<=4;n++) {
        int[] heroes=Enumerable.Range(0,n).ToArray();
        var report=new Report {
            Playing=true, Protocol=Wire.Protocol, Code="ABCD23",Ticket=new string('0',32), Run=1,
            Seats=heroes.Select(i=>new Seat {Hero=i,Name=Roster.Names[i],Online=true}).ToArray()
        };
        for(uint seed=1;seed<=128;seed++) {
            var m=new Match(unchecked(seed*2654435761u),heroes);
            var s=report.State=m.State;
            do {
                m.Tick();
                if(s.Latest?.At!=s.Now && s.Phase!=Phase.Result) continue;
                Check(report.IsValid(),"valid event on live 12-hit window");
                var h=s.Latest;
                if(s.Phase!=Phase.Result && h.Cue==SealCue.None && h.Cause!=Technique.Pouch && h.Cause!=Technique.Payback) continue;
                string packet=Wire.Encode(report);
                var copy=Wire.Decode<Report>(packet);
                Check(copy.IsValid(),"round-trip market report");
                largest=Math.Max(largest,System.Text.Encoding.UTF8.GetByteCount(packet));
                if(s.Phase==Phase.Result) {
                    finals++;
                    Check(RoundReceipt.Available(copy.State),"published receipts");
                    var receipt=copy.State.Receipts[0];
                    int assists=receipt.Assists;
                    receipt.Assists++;
                    Check(!copy.IsValid(),"orphan assist");
                    receipt.Assists=assists;
                    int[] hits=receipt.Hits;
                    receipt.Hits=Array.Empty<int>();
                    Check(!copy.IsValid(),"missing target");
                    receipt.Hits=hits;
                    int saved=receipt.Restored[0];
                    receipt.Restored[0]=int.MaxValue;
                    Check(!copy.IsValid(),"overflowing recovery");
                    receipt.Restored[0]=saved;
                    Check(copy.IsValid(),"restored receipt");
                    var earned=Array.FindIndex(copy.State.Bingo,x=>x.At>0);
                    if(earned>=0) {
                        copy.State.Bingo[earned].At=1;
                        Check(!copy.IsValid(),"result must contain the exact witness");
                    }
                    continue;
                }
                var hit=copy.State.Latest;
                if(h.Cue==SealCue.Guest) guests++;
                else if(h.Cue==SealCue.Twin) twins++;
                else if(h.Cause==Technique.Payback) {
                    paybacks++;
                    var live=copy.State;
                    live.Repaid=0;
                    Check(!copy.IsValid(),"unrecorded return");
                    live.Repaid=s.Repaid;
                    live.AllowPayback=false;
                    Check(!copy.IsValid(),"old pool cannot add returns");
                    live.AllowPayback=true;
                    hit.Delta=h.From<0?-1:1;
                    Check(!copy.IsValid(),"return direction follows original transfer");
                    hit.Delta=h.Delta;
                    Check(copy.IsValid(),"restored return");
                } else pouches++;
                hit.From=(hit.From+1)%n;
                Check(!copy.IsValid(),"a different seat cannot claim a partner event");
                hit.From=h.From;
                hit.Cue=(SealCue)99;
                Check(!copy.IsValid(),"unknown event type");
            } while(s.Phase!=Phase.Result);
        }
    }
    Check(largest<32768 && guests>0 && twins>0 && pouches>0 && paybacks>0,"event coverage and relay limit");
    Console.WriteLine($"MARKET PASS | {guests} guests, {twins} twin stamps, {pouches} pouches, {paybacks} returns, {finals} results, max {largest} B");
}

static void Verify(int count)
{
    var hub=new Rooms(()=>300u);
    Check(hub.Enter(Wire.Decode<Request>("{\"Op\":\"create\"}")).error==Wire.VersionError && hub.Count==0,"legacy hello creates no room");
    Check(hub.Enter(new Request { Op="create",Protocol=2 }).error==Wire.VersionError && hub.Count==0,"pre-duet client creates no room");
    Check(hub.Enter(new Request { Op="create",Protocol=3 }).error==Wire.VersionError && hub.Count==0,"pre-market client creates no room");
    Check(hub.Enter(new Request { Op="create",Protocol=4 }).error==Wire.VersionError && hub.Count==0,"fixed odds client creates no room");
    Check(hub.Enter(new Request { Op="create",Protocol=5 }).error==Wire.VersionError && hub.Count==0,"fixed timer client creates no room");
    var slots=new List<(Rooms.Client seat,long id)>();
    string code=null;
    for(int i=0;i<count;i++) {
        var j=hub.Enter(new Request {Protocol=Wire.Protocol,Op=i==0?"create":"join",Code=code,Hero=0,Name=i==0?"첫째":"둘째"});
        Check(j.error==null && j.player!=null,"join");
        code=j.player.Code;
        slots.Add((j.player,j.id));
    }
    Report Snapshot(int seat) => View(hub,slots[seat].seat,slots[seat].id);
    bool Tell(int i,string op,int value) =>
        hub.Receive(slots[i].seat,slots[i].id,new Request{Op=op,Value=value});
    var o=Snapshot(0);
    Check(code.Length==6 && o.IsValid() && o.Seats.Select(s=>s.Hero).Distinct().Count()==count,"unique heroes");
    Check(o.Seats[0].Name=="첫째" && o.Ticket!=Snapshot(1).Ticket,"private ticket");
    var old=Snapshot(0);
    old.Protocol=0;
    Check(!old.IsValid(),"missing relay protocol");
    Check(hub.Enter(new Request {Op="join",Code=code,Protocol=99}).error==Wire.VersionError &&
        Snapshot(0).Seats.Length==count,"incompatible clients take no seat");
    Tell(0,"choose",-1);
    Tell(0,"choose",4);
    Check(Snapshot(0).Seats[0].Hero==0,"invalid hero ignored");
    if(count<4) {
        Tell(0,"choose",3);
        Check(Snapshot(1).Seats[0].Hero==3,"choose vacant hero");
        Tell(0,"choose",0);
    }
    Tell(0,"choose",1);
    Check(Snapshot(1).Seats[0].Want==2 && Snapshot(1).Seats[0].Hero==0,"trade requires consent");
    Tell(1,"ready",1);
    Tell(0,"choose",1);
    Check(Snapshot(0).Seats[0].Want==0 && Snapshot(0).Seats[1].Hero==1,"ready player locked");
    Tell(1,"ready",0);
    Tell(1,"choose",0);
    Tell(0,"choose",1);
    var swap=Snapshot(1);
    Check(swap.IsValid() && swap.Seats[0].Hero==1 && swap.Seats[1].Hero==0 &&
        swap.Seats[0].Name=="첫째" && swap.Seats.All(c=>c.Want==0),"reciprocal trade, original identity");
    if(count==4) Check(hub.Enter(new Request {Protocol=Wire.Protocol,Op="join",Code=code}).error!=null,"no fifth");
    for(int i=0;i<count;i++) {
        Check(!Snapshot(i).Playing,"wait until all ready");
        Tell(i,"ready",1);
    }
    Check(Snapshot(0).Playing && Snapshot(0).Run==1,"start");
    var intro=Snapshot(0);
    Check(MarketRule.Allowed(0,intro.State.Rule) && intro.State.Rule==Snapshot(1).State.Rule,"shared first table");
    var wrongTable=Snapshot(1);
    wrongTable.State.Rule=wrongTable.State.Rule==MarketRule.Knot?MarketRule.Tonic:MarketRule.Knot;
    Check(!wrongTable.IsValid(),"opening record and displayed rule must agree");
    wrongTable.State.Starts[0].Rule=wrongTable.State.Rule=MarketRule.Twin;
    Check(!wrongTable.IsValid(),"semifinal table rejected in qualifier");
    Check(intro.State.Bingo.Length==Bingo.Count && new BingoView(intro.State.Bingo).Marked==0 &&
        Wire.Encode(intro.State.Bingo)==Wire.Encode(Snapshot(1).State.Bingo),"same fresh ticket");
    var invalid=Snapshot(1);
    invalid.State.Bingo[1]=invalid.State.Bingo[0];
    Check(!invalid.IsValid(),"reject duplicate bingo tile");
    invalid=Snapshot(1);
    invalid.State.Bingo[0].At=invalid.State.Now+1;
    Check(!invalid.IsValid(),"reject future stamp");
    invalid=Snapshot(1);
    invalid.State.Bingo[0].From=count;
    Check(!invalid.IsValid(),"reject missing actor on card");
    invalid.State.Bingo=new BingoStamp[8];
    Check(!invalid.IsValid(),"reject truncated bingo");
    invalid.State.Bingo=null;
    Check(!invalid.IsValid(),"every room needs a complete card");
    invalid=Snapshot(0);
    invalid.State.Rule=MarketRule.Twin;
    Check(!invalid.IsValid(),"no semifinal rule in the qualifier");
    var opening=new Match.RoundOdds(intro.State);
    var expected=opening.Simulate();
    for(int seat=1;seat<count;seat++) {
        var forecast=new Match.RoundOdds(Snapshot(seat).State).Simulate();
        Check(forecast.Wins==expected.Wins && forecast.Titles==expected.Titles,"identical pre-fight and title forecasts");
    }
    var malformed=Snapshot(0);
    malformed.State.Starts[0].Team--;
    Check(!malformed.IsValid(),"incorrect public opening health");
    malformed=Snapshot(0);
    malformed.State.Starts[0].Stamps[0]=6;
    Check(!malformed.IsValid(),"unknown opening stamp");
    malformed=Snapshot(0);
    malformed.State.Starts.Clear();
    Check(!malformed.IsValid(),"missing published draw");
    malformed=Snapshot(0);
    malformed.State.Starts.Add(malformed.State.Starts[0]);
    Check(!malformed.IsValid(),"premature preview of another round");
    malformed=Snapshot(0);
    malformed.State.Players[0].Seals=63;
    Check(!malformed.IsValid(),"invalid full deck");
    malformed=Snapshot(0);
    malformed.State.Players[0].LastSeal=(malformed.State.Players[0].LastSeal+1)%6;
    Check(!malformed.IsValid(),"newest seal not owned");
    intro.State.Enemy--;
    Check(!intro.IsValid(),"opening cannot start with an injured rival");
    intro=Snapshot(0);
    intro.State.Team=0;
    Check(!intro.IsValid(),"opening needs a surviving team");
    intro=Snapshot(0);
    intro.State.Cue=SealCue.Guest;
    Check(!intro.IsValid(),"no automatic seal before contact");
    Tell(0,"choose",0);
    Tell(1,"choose",1);
    Check(Snapshot(0).Seats[0].Hero==1,"frozen roster");
    Check(hub.Enter(new Request {Protocol=Wire.Protocol,Op="join",Code=code}).error!=null,"no late joins");
    for(int tick=0;tick<175;tick++) hub.Tick();
    var corrupt=Snapshot(0);
    Check(corrupt.IsValid(),"live arena");
    Check(corrupt.State.Incidents==null || corrupt.State.Incidents.Length==0,"no replay traffic during combat");
    corrupt.State.Incidents=new[] {new Moment()};
    Check(!corrupt.IsValid(),"reject premature incident");
    corrupt=Snapshot(0);
    corrupt.State.Team=corrupt.State.MaxTeam+1;
    Check(!corrupt.IsValid(),"invalid health");
    corrupt=Snapshot(0);
    corrupt.State.Hits.Add(new Impact { Order=1, Cause=6 });
    Check(!corrupt.IsValid(),"invalid seal index");
    corrupt=Snapshot(0);
    corrupt.State.Hits[0].Cue=SealCue.Guest;
    corrupt.State.Hits[0].Order=0;
    Check(!corrupt.IsValid(),"opening seal cannot be a root action");
    corrupt=Snapshot(0);
    corrupt.State.Charge=corrupt.State.Capacity+1;
    Check(!corrupt.IsValid(),"overflowing charge");
    corrupt=Snapshot(0);
    corrupt.State.Latest.Cause=Technique.Duet;
    corrupt.State.Latest.ChargeBefore=corrupt.State.Capacity;
    corrupt.State.Latest.From=corrupt.State.Latest.Partner=0;
    Check(!corrupt.IsValid(),"single actor pretending to be a pair");
    corrupt=Snapshot(0);
    corrupt.State.PartnerVerb=9;
    Check(!corrupt.IsValid(),"invalid support gesture");
    corrupt=Snapshot(0);
    corrupt.State.Latest.Cause=Technique.Bloom;
    Check(!corrupt.IsValid(),"foreign stage move");
    corrupt=Snapshot(0);
    corrupt.State.Phase=Phase.Replay;
    corrupt.State.Hits.Clear();
    Check(!corrupt.IsValid(),"empty replay");
    Tell(0,"react",5);
    Check(Snapshot(1).State.Players[0].Cheer==0,"invalid reaction");
    Tell(0,"react",2);
    Tell(0,"react",4);
    var reaction=Snapshot(1);
    Check(reaction.IsValid() && reaction.State.Players[0].Cheer==2 && reaction.State.Players[0].CheerAt==reaction.State.Now,"one reaction");
    reaction.State.Players[0].Cheer=7;
    Check(!reaction.IsValid(),"invalid cue rejected");
    Tell(0,"press",5);
    Check(Snapshot(1).State.Players[0].Inputs==1,"remote input");
    hub.Exit(slots[0].seat,slots[0].id);
    int now=Snapshot(1).State.Now;
    for(int tick=0;tick<100;tick++) hub.Tick();
    Check(Snapshot(1).State.Now==now+100 && !Snapshot(1).Seats[0].Online,"continues without creator");
    Check(hub.Enter(new Request {Protocol=Wire.Protocol,Op="resume",Code=code,Ticket="wrong"}).error!=null,"resume auth");
    var returned=hub.Enter(new Request {Protocol=Wire.Protocol,Op="resume",Code=code,Ticket=o.Ticket});
    Check(returned.error==null && !Tell(0,"press",1),"stale socket rejected");
    slots[0]=(returned.player,returned.id);
    Check(Snapshot(0).Self==0 && Wire.Encode(Snapshot(0).State)==Wire.Encode(Snapshot(1).State),"exact restore");
    int duets=0,beats=0,gestureRoll=-1;
    bool sawGestures=false;
    for(int tick=0;tick<7400;tick++) {
        hub.Tick();
        if(tick%5!=0) continue;
        var frame=Snapshot(0);
        Check(frame.IsValid(),"live move deserialized");
        if(frame.State.Phase==Phase.Result) break;
        var state=frame.State;
        if(gestureRoll<0 && state.Phase==Phase.Fight && state.Cause==Technique.Duet &&
           state.Now-state.Players[state.Actor].MoveAt>=7 && state.Now-state.Players[state.Partner].MoveAt>=7) {
            Tell(state.Actor,"press",7);
            Tell(state.Partner,"press",8);
            var forecast=Snapshot(state.Partner);
            Check(forecast.IsValid() && forecast.State.Verb==7 && forecast.State.PartnerVerb==8 &&
                Wire.Encode(forecast.State)==Wire.Encode(Snapshot(state.Actor).State),"both clients see the two gestures");
            gestureRoll=state.Roll;
            forecast.State.PartnerVerb=1;
            Check(!forecast.IsValid(),"walking is not an assist gesture");
            // Press changes both fighters immediately. Compare the post-input snapshots.
            frame=Snapshot(0);
        }
        var h=frame.State.Latest;
        if(h==null || frame.State.Now-h.At>=5) continue;
        if(h.Order==0 && h.Root==gestureRoll) {
            Check(h.Cause==Technique.Duet && h.Verb==7 && h.PartnerVerb==8,"duet gestures arrive together");
            sawGestures=true;
        }
        if(h.Partner>=0) duets++;
        if(Technique.IsExtra(h.Cause)) beats++;
        Check(Wire.Encode(frame.State)==Wire.Encode(Snapshot(1).State),"same live cues on both clients");
    }
    Check(duets>0 && beats>0 && sawGestures,"room transmits duet, gestures and second beat");
    var finished=Snapshot(0);
    Check(finished.IsValid() && Wire.Utf8.GetByteCount(Wire.Encode(finished))<32768,"result size");
    for(int i=0;i<Bingo.Count;i++)
        Check((finished.State.Bingo[i].At>0)==(Bingo.Replay(finished.State,i,out _)!=null),"each stamp has a clip");
    if(finished.State.Incidents.Length>0) {
        finished.State.Incidents[0].Feet.Clear();
        Check(!finished.IsValid(),"damaged incident");
        finished=Snapshot(0);
        finished.State.Incidents[0].Stage=int.MaxValue;
        Check(!finished.IsValid(),"foreign incident stage");
        finished=Snapshot(0);
        Array.Clear(finished.State.Bingo);
        Check(!finished.IsValid(),"ignore clips without witnesses");
        finished=Snapshot(0);
    }
    finished.State.Incidents=new[] {finished.State.Moments[0]};
    Check(!finished.IsValid(),"do not send a highlight twice");
    finished=Snapshot(0);
    finished.State.Incidents=new Moment[Bingo.Count+1];
    Check(!finished.IsValid(),"too many incidents");
    finished=Snapshot(0);
    finished.State.Incidents=null;
    finished.State.Bingo=null;
    Check(!finished.IsValid(),"reject missing team card");
    finished=Snapshot(0);
    finished.State.Moments[0].Feet.Clear();
    Check(!finished.IsValid(),"reject truncated replay");
    finished=Snapshot(0);
    finished.State.Moments[0].Hits[0].From=count;
    Check(!finished.IsValid(),"reject invalid cast");
    finished=Snapshot(0);
    finished.State.Star=count;
    Check(!finished.IsValid(),"reject invalid prize");
    for(int i=0;i<count;i++){
        var r=Snapshot(i);
        Check(r.IsValid() && r.State.Phase==Phase.Result && Wire.Encode(r.State)==Wire.Encode(Snapshot(0).State),"same result");
        Tell(i,"ready",1);
    }
    Check(Snapshot(0).Run==2 && Snapshot(1).State.Now==0 && Snapshot(0).Code==code,"rematch");
    Check(new BingoView(Snapshot(1).State.Bingo).Marked==0,"rematch clears stamps");
    hub.Exit(slots[0].seat,slots[0].id,true);
    Check(hub.Enter(new Request {Protocol=Wire.Protocol,Op="resume",Code=code,Ticket=o.Ticket}).error!=null,"retired ticket");
    Check(hub.Enter(new Request {Protocol=Wire.Protocol,Op="resume",Code=code}).error!=null,"no null ticket");
    for(int i=1;i<count;i++) hub.Exit(slots[i].seat,slots[i].id);
    for(int tick=0;tick<=610;tick++) hub.Tick();
    Check(hub.Count==0,"abandoned rooms expire");
}

static async Task<Report> Until(IRoomLink link,Func<Report,bool> predicate)
{
    var limit=Stopwatch.StartNew();
    while(limit.ElapsedMilliseconds<(link is FriendsLink?33000:12000)) {
        string msg=link.Take();
        if(msg!=null) {
            var r=Wire.Decode<Report>(msg);
            if(predicate(r)) return r;
            if(!string.IsNullOrEmpty(r.Error)) throw new Exception("Unexpected refusal from relay: "+r.Error);
        }
        if(link.Closed) throw new Exception("Connection closed "+link.Failure);
        await Task.Delay(15);
    }
    throw new Exception("No matching snapshot");
}

static async Task VerifyScreening(Uri endpoint,bool sharedFinish)
{
    // Exercise the actual shipped relay, including older builds that ignore
    // SupportsFinish. Never send a private recording or change the result.
    using var host=new RoomLink(endpoint,Request.Opening("create",null,null,"매표소",0));
    var lobby=await Until(host,r=>r.Seats?.Length==1);
    using var guest=new RoomLink(endpoint,Request.Opening("join",lobby.Code,null,"분실물",1));
    await Until(host,r=>r.Seats?.Length==2);
    await Until(guest,r=>r.Seats?.Length==2);
    await host.Command("pace",2);
    await Until(host,r=>r.Pace==2);
    await Until(guest,r=>r.Pace==2);
    int fast=Shift.Confirmation(0,false,false,2);
    await host.Command("ready",1,0,fast);
    await guest.Command("ready",1,0,fast);
    var timer=Stopwatch.StartNew();
    int last=-1,turns=0;
    Report final=null,other=null;
    while(timer.Elapsed<TimeSpan.FromMinutes(4)) {
        Check(!guest.Closed && !host.Closed,"two consecutive connections");
        for(int slot=0;slot<2;slot++) {
            var data=(slot==0?host:guest).Take();
            if(data==null) continue;
            var r=Wire.Decode<Report>(data);
            Check(r.IsValid() && string.IsNullOrEmpty(r.Error),"compatible turn snapshots");
            if(r.State?.Phase==Phase.Result) {
                if(slot==0) final=r; else other=r;
            } else if(slot==0 && r.State?.Picking==true && last!=r.State.Turn.Id) {
                last=r.State.Turn.Id;
                turns++;
                await host.Command("stamp",5,r.Run,last);
                await guest.Command("stamp",6,r.Run,last);
            }
        }
        if(final!=null && other!=null) break;
        await Task.Delay(15);
    }
    Check(final!=null && other!=null && turns>0 && final.CanShareFinish==sharedFinish &&
        other.CanShareFinish==sharedFinish,"both saw the expected invitation options");
    var before=Wire.Encode(final.State);
    Check(before==Wire.Encode(other.State),"final result reaches both clients");
    int pick=sharedFinish?Screening.Select(final.State.Stage,Screening.FinishCell,final.State.Latest.Order):1;
    await host.Command("inviteFilm",pick,final.Run);
    var offer=await Until(guest,r=>r.Show?.Pick==pick);
    await guest.Command("joinFilm",0,offer.Run,offer.Show.Id);
    var play=await Until(host,r=>r.Show?.Started==true);
    var peer=await Until(guest,r=>r.Show?.Started==true);
    Check(play.Show.Count==2 && peer.Show.Count==2 && play.Show.Pick==pick && peer.Show.Pick==pick &&
        peer.Show.Start==play.Show.Start && peer.Show.Duration==play.Show.Duration,"same screening start and duration");
    var end=await Until(host,r=>r.Show==null && r.State?.Phase==Phase.Result);
    var returned=await Until(guest,r=>r.Show==null && r.State?.Phase==Phase.Result);
    Check(before==Wire.Encode(end.State) && before==Wire.Encode(returned.State),"result after screening");
    Console.WriteLine($"SCREENING PASS | sharedFinish={sharedFinish} turns={turns} pick={pick} viewers=2");
}

static async Task VerifyInternet(string path,string guestPath=null)
{
    string exe=Path.GetFullPath(path);
    string otherExe=guestPath==null?exe:Path.GetFullPath(guestPath);
    foreach(string binary in new[]{exe,otherExe})
        Check(File.Exists(binary) && File.Exists(Path.Combine(Path.GetDirectoryName(binary),"FestivalTransit.exe")),"build the Windows relay first");
    var clients=new List<FriendsLink>();
    var reports=new List<Report>();
    var time=Stopwatch.StartNew();
    FriendsLink Add(Request request)
    {
        // The second guest shares the host version. The first and third
        // exercise the other relay's inputs, rejoin and explicit leave.
        var link=new FriendsLink(clients.Count%2==1?otherExe:exe,request);
        clients.Add(link);
        return link;
    }
    try {
        var owner=Add(new Request { Protocol=Wire.Protocol,Op="create",Name="떡볶이대장" });
        var lobby=await Until(owner,r=>r.IsValid() && r.Self==0);
        Check(Wire.IsInvite(lobby.Code) && lobby.Seats.Length==1,"private host");
        Console.WriteLine($"HOST PASS | {time.ElapsedMilliseconds} ms");
        reports.Add(lobby);
        // The owner keeps the legacy input path. Send the real player flags
        // for guests: a v0.64 relay encodes each false one byte longer than true.
        Request Join(string code,string ticket=null) =>
            Request.Opening(ticket==null?"join":"resume",code,ticket,"밤샘배달",0);
        // Six is the game limit. Current relays can also carry protocol names of ten.
        string firstName=guestPath==null?"막차를놓친야간알바생":"막차달리기왕";
        Request FirstGuest(string ticket=null) {
            var input=Request.Opening(ticket==null?"join":"resume",lobby.Code,ticket,firstName,3);
            input.Pin=16;
            input.Shelf=31;
            input.Veteran=true;
            return input;
        }
        for(int i=1;i<=3;i++) {
            time.Restart();
            var peer=Add(i==1?FirstGuest():Join(lobby.Code));
            var view=await Until(peer,r=>r.IsValid() && r.Self==i && r.Seats.Length==i+1);
            Check(view.Code==lobby.Code && view.Seats[0].Name=="떡볶이대장" && view.Seats[i].Name==(i==1?firstName:"밤샘배달"),"shared seats");
            Check(reports.All(x=>x.Ticket!=view.Ticket),"private resume tokens");
            reports.Add(view);
            Console.WriteLine($"JOIN PASS | {i+1} seats | {time.ElapsedMilliseconds} ms");
        }
        using(var other=new FriendsLink(exe,Join(lobby.Code))) {
            var refused=await Until(other,r=>r.Error?.Contains("모두 찼어")==true);
            Check(refused.Code==null && refused.Ticket==null,"reject fifth without token");
        }
        using(var other=new FriendsLink(exe,Join(lobby.Code,new string('0',32)))) {
            var refused=await Until(other,r=>r.Error?.Contains("자리가 없어")==true);
            Check(refused.Ticket==null && !refused.Retry,"reject a forged resume");
        }
        foreach(var p in clients) await p.Command("ready",1);
        foreach(var p in clients) await Until(p,r=>r.Playing && r.IsValid() && r.State.Phase==Phase.Fight);
        time.Restart();
        await clients[1].Command("press",7);
        await clients[1].Command("react",2);
        var game=await Until(clients[2],r=>r.State.Players[1].Inputs>0 && r.State.Players[1].Cheer==2);
        Console.WriteLine($"GAME PASS | input + cheer to another guest in {time.ElapsedMilliseconds} ms");
        clients[1].Dispose();
        await Until(owner,r=>!r.Seats[1].Online);
        clients[1]=new FriendsLink(otherExe,FirstGuest(reports[1].Ticket));
        var back=await Until(clients[1],r=>r.IsValid() && r.Playing && r.Self==1 && r.Run==1);
        Check(back.State.Now>game.State.Now && back.State.Players[1].Inputs>0,"private resume");
        Check(back.Seats[1].Name==reports[1].Seats[1].Name && back.Seats[1].Hero==reports[1].Seats[1].Hero,
            "name and character on return");
        Console.WriteLine($"FULL NAME PASS | {firstName.Length} Hangul, current flags, same hero on resume");
        await clients[3].Leave();
        await Until(owner,r=>!r.Seats[3].Online);
        using(var other=new FriendsLink(exe,Join(lobby.Code,reports[3].Ticket))) {
            await Until(other,r=>r.Error?.Contains("자리가 없어")==true);
        }
        await owner.Leave();
        for(int i=1;i<=2;i++) await Until(clients[i],r=>r.Error?.Contains("방장이 방을 닫았어")==true);
        using(var stale=new FriendsLink(exe,Join(lobby.Code))) {
            await Until(stale,r=>r.Retry && r.Error?.Contains("방을 찾을 수 없어")==true);
        }
        if(guestPath!=null) Console.WriteLine("MIXED RELAYS PASS | seats 1 and 3, input, rejoin, leave");
        Console.WriteLine("INTERNET PASS | 4 players, full room, ticket rejection, leave, resume, host shutdown, expired code");
    } finally {
        foreach(var client in clients) client.Dispose();
    }
}

static void VerifyInvites()
{
    const string example="ABCD2345WXYZ";
    Check(Wire.IsInvite(example) && !Wire.IsCode(example) && !Wire.IsInvite("ABCDEF"),"different code formats");
    Check(Wire.ReadInvite("  abcd-2345 wxYz\n",out var parsed) && parsed==example &&
          Wire.ShowInvite(parsed)=="ABCD-2345-WXYZ","clipboard normalization");
    Check(Wire.ShowInvite("ABCD2")=="ABCD-2" && Wire.ShowInvite("")=="","partial input");
    foreach(var bad in new[]{null, "", "ABCD2345WXY", "ABCD2345WXYZ2", "host#"+example, "I1O02345WXYZ", "가BCD2345WXYZ"})
        Check(!Wire.ReadInvite(bad,out _),"reject invalid invitation");
    var room=new Rooms(invite:example);
    var request=new Request {Protocol=Wire.Protocol,Op="create"};
    var host=room.Enter(request);
    Check(host.player.Code==example && View(room,host.player,host.id).IsValid(),"private snapshot");
    Check(room.Enter(request).error!=null && room.Count==1,"only one room per invitation");
    var wrong=room.Enter(new Request{Protocol=Wire.Protocol,Op="join",Code="ABCD2345WXY3"});
    Check(wrong.error!=null && View(room,host.player,host.id).Seats.Length==1,"wrong private code rejected");
}

VerifyInvites();
RejoinChecks.Run();
ReturnChecks.Run();
StreamChecks.Bounds();
if(args.Length==1 && args[0]=="--stream") { StreamChecks.Run(); return; }
if(args.Length==2 && args[0]=="--time-rooms") { PaceRooms.Measure(int.Parse(args[1])); return; }
if(args.Length==1 && args[0]=="--pace") { PaceRooms.Run(); return; }
if(args.Length==1 && args[0]=="--night") { NightRooms.Run(); return; }
if(args.Length is 2 or 3 && args[0]=="--friends") {
    await VerifyInternet(args[1],args.Length==3?args[2]:null);
    return;
}
bool soak=args.Length>0 && args[0]=="--soak";
bool screening=args.Length is 2 or 3 && args[0]=="--screening" && args[1] is "current" or "legacy";
bool stamps=args.Length is 2 or 3 && args[0]=="--stamps" && args[1] is "2" or "3" or "4" or "all";
bool serialPackage=args.Length==2 && args[0]=="--package-serial";
Check(args.Length==0 || serialPackage || screening || stamps || (soak && args.Length is 2 or 3),
    "Usage: RelayChecks [--friends path [alternate guest path] | --stream | --package-serial path-to-FortuneRelay.exe | --screening current|legacy [path to FortuneRelay.exe] | --stamps 2|3|4|all [path to FortuneRelay.exe] | --soak minutes [path to packaged FortuneRelay.exe]]");
string packaged=null;
if(serialPackage || ((soak || screening || stamps) && args.Length==3)) {
    packaged=Path.GetFullPath(args[^1]);
    Check(File.Exists(packaged) && string.Equals(Path.GetFileName(packaged),"FortuneRelay.exe",StringComparison.OrdinalIgnoreCase),
        "Expected the Windows package's Relay/FortuneRelay.exe");
}
for(int i=2;i<=4;i++) Verify(i);
ShelfChecks.Run();
VerifyMarketReports();
ScreeningChecks.Run();
ReadingChecks.Run();
RegroupChecks.Run();
PaybackRooms.Run();
PaceRooms.Run();
NightRooms.Run();
BufferedChecks.Run();
Check(!Wire.IsName("<bad>") && !Wire.IsName("ㅊ\nㄱ"),"reject tags");
Check(!Wire.TryAddress("file:///test",out _) && Wire.TryAddress("wss://example.org",out var wss) &&
       wss.Scheme=="wss" && wss.AbsolutePath==Wire.Path,"address validation");
Check(Wire.IsCode("ab38hZ") && !Wire.IsCode("0O2345") && !Wire.IsCode("12") && !Wire.IsCode(null),"invitation alphabet");
Console.WriteLine("ROOMS PASS | 2,3,4 | auth, vacancy, continuation, history, rematch, expiry");

using var reservation=new TcpListener(IPAddress.Loopback,0);
reservation.Start();
int port=((IPEndPoint)reservation.LocalEndpoint).Port;
reservation.Stop();
string address="127.0.0.1:"+port;
Check(Wire.TryAddress(address,out var endpoint),"loopback URI");
var info=new ProcessStartInfo(packaged ?? "dotnet"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
if(packaged==null) info.ArgumentList.Add(typeof(Rooms).Assembly.Location);
else {
    info.WorkingDirectory=Path.GetDirectoryName(packaged);
    using var file=File.OpenRead(packaged);
    Console.WriteLine("PACKAGED RELAY | SHA256 "+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file)));
}
info.ArgumentList.Add("--urls");
info.ArgumentList.Add("http://"+address);
using var proc=Process.Start(info);
try {
    using var http=new HttpClient(new HttpClientHandler {UseProxy=false}) {Timeout=TimeSpan.FromSeconds(2)};
    bool healthy=false;
    for(int i=0;i<60;i++) {
        if(proc.HasExited) throw new Exception(await proc.StandardError.ReadToEndAsync());
        try { healthy=await http.GetStringAsync("http://"+address+"/health")==Wire.Health; }
        catch(HttpRequestException) { }
        catch(TaskCanceledException) { }
        if(healthy) break;
        await Task.Delay(120);
    }
    Check(healthy,"server available");
    if(serialPackage || soak || screening || stamps) {
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        if(serialPackage) {
            await VerifyScreening(endpoint,true);
            for(int count=2;count<=4;count++) await StampRooms.Run(endpoint,count);
            Console.WriteLine("PACKAGE SERIAL PASS | current screening, 2P, 3P, 4P");
        }
        else if(screening) await VerifyScreening(endpoint,args[1]=="current");
        else if(stamps) {
            int[] counts=args[1]=="all"?new[]{2,3,4}:new[]{int.Parse(args[1])};
            await Task.WhenAll(counts.Select(n=>StampRooms.Run(endpoint,n)));
        }
        else await Endurance.Run(endpoint,proc,args[1]);
        return;
    }
    // Read from both sides for at least two 1.5 s heartbeat periods.
    // A quiet room still needs a pulse, and a change should not wait for it.
    using(var observer=new RoomLink(endpoint,new Request {Protocol=Wire.Protocol,Op="create"})) {
        var host=await Until(observer,r=>r.IsValid());
        using var joiner=new RoomLink(endpoint,new Request {Protocol=Wire.Protocol,Op="join",Code=host.Code});
        await Until(observer,r=>r.Seats.Length==2);
        await Until(joiner,r=>r.IsValid());
        var timer=Stopwatch.StartNew();
        int count=0;
        while(timer.ElapsedMilliseconds<3400) {
            await Task.Delay(20);
            if(observer.Take()!=null) count++;
        }
        Check(count is >=1 and <=3,"a quiet room receives only heartbeat updates");
        await joiner.Command("ready",1);
        await Until(observer,r=>r.Seats[1].Ready);
        await joiner.Leave();
        await Until(observer,r=>r.Seats.Length==1);
        await observer.Leave();
        Console.WriteLine($"QUIET PASS | {count} pulses in 3400ms, readiness and exit forwarded");
    }
    foreach(int legacy in new[]{0,4})
    using(var oldLink=new RoomLink(endpoint,new Request {Op="create",Protocol=legacy})) {
        var refusal=await Until(oldLink,r=>r.Error==Wire.VersionError);
        Check(refusal.Ticket==null && refusal.Code==null,"no ticket for a legacy client");
    }
    var clients=new List<RoomLink>();
    var views=new List<Report>();
    for(int i=0;i<4;i++) {
        var link=new RoomLink(endpoint,new Request {Protocol=Wire.Protocol,Op=i==0?"create":"join",Hero=i,Code=i==0?null:views[0].Code });
        clients.Add(link);
        views.Add(await Until(link,r=>r.IsValid() && r.Self==i));
    }
    foreach(var c in clients) await c.Command("ready",1);
    foreach(var c in clients) await Until(c,r=>r.Playing && r.State.Phase==Phase.Fight);
    await clients[2].Command("press",7);
    await clients[2].Command("react",3);
    var live=await Until(clients[3],r=>r.State.Players[2].Inputs==1 && r.State.Players[2].Cheer==3);
    clients[0].Dispose();
    await Until(clients[1],r=>!r.Seats[0].Online);
    clients[0]=new RoomLink(endpoint,new Request {Protocol=Wire.Protocol,Op="resume",Ticket=views[0].Ticket,Code=views[0].Code});
    var again=await Until(clients[0],r=>r.Self==0 && r.Playing && r.State.Now>live.State.Now);
    Check(again.State.Players[2].Inputs==1 && again.IsValid(),"socket restore");
    foreach(var c in clients) await c.Leave();
    Console.WriteLine("NETWORK PASS | version check, 4 real WebSocket peers, trades, reaction, input, loss, resume");
} finally {
    if(!proc.HasExited) proc.Kill();
    await proc.WaitForExitAsync();
}
