using FestivalRelay;
using Sillyeok;

static class PaybackRooms
{
    static void Check(bool valid,string why)
    {
        if(!valid) throw new InvalidOperationException("Semifinal room: "+why);
    }

    public static void Run()
    {
        int rooms=0,returns=0;
        for(int n=2;n<=4;n++) {
            int[] actors=Enumerable.Range(0,n).ToArray();
            uint seed=1;
            for(;seed<512;seed++) {
                var sample=new Match(seed,actors);
                var s=sample.State;
                while(s.Stage<2 && s.Phase!=Phase.Result && s.Repaid!=3) sample.Tick();
                if(s.Repaid==3) break;
            }
            Check(seed<512,"both kinds of returns");
            for(int mask=0;mask<(1<<n);mask++) {
                bool expanded=mask==(1<<n)-1;
                var server=new Rooms(()=>seed);
                var clients=new Rooms.Client[n];
                var ids=new long[n];
                string code=null;
                for(int i=0;i<n;i++) {
                    var entry=server.Enter(new Request {
                        Op=i==0?"create":"join",Protocol=Wire.Protocol,Code=code,Hero=i,
                        SupportsLobby=true,SupportsPayback=(mask&(1<<i))!=0
                    });
                    Check(entry.error==null,"admit every mix");
                    clients[i]=entry.player;
                    ids[i]=entry.id;
                    code=entry.player.Code;
                }
                Report Read(int seat=0) {
                    var r=Wire.Decode<Report>(server.Snapshot(clients[seat],ids[seat]));
                    Check(r.IsValid() && r.Self==seat,"reported seat");
                    return r;
                }
                for(int i=0;i<n;i++) Check(server.Receive(clients[i],ids[i],new Request{Op="ready",Value=1}),"ready");
                var expected=Match.ForRoom(seed,actors,expanded);
                Check(Read().State.AllowPayback==expanded,"unanimous support required");
                var opening=new Match.RoundOdds(Read().State).Simulate();
                int last=n-1;
                var ticket=Read(last).Ticket;
                server.Exit(clients[last],ids[last]);
                if(expanded) {
                    var incompatible=server.Enter(new Request{Op="resume",Protocol=Wire.Protocol,
                        Code=code,Ticket=ticket});
                    Check(incompatible.error==Wire.VersionError && !Read().Seats[last].Online,"older resume cannot change rules");
                }
                var joined=server.Enter(new Request {
                    Op="resume",Protocol=Wire.Protocol,Code=code,Ticket=ticket,
                    SupportsLobby=true,SupportsPayback=true
                });
                Check(joined.error==null && joined.player==clients[last],"return with support");
                ids[last]=joined.id;
                Check(Read(last).State.AllowPayback==expanded,"no mid-match upgrades");
                int observed=0;
                while(expected.State.Phase!=Phase.Result) {
                    expected.Tick();
                    server.Tick();
                    var s=expected.State;
                    bool paid=s.Latest!=null && s.Latest.At==s.Now && s.Latest.Cause==Technique.Payback;
                    if(s.Now%101==0 || paid || s.Phase==Phase.Result || s.Cause==Technique.Payback) {
                        var view=Read(last).State;
                        Check(Wire.Encode(s)==Wire.Encode(view),"live clock and draws follow agreed market pool");
                        if(paid) observed++;
                    }
                }
                Check(observed==(expanded?2:0),"only advertised rule");
                var restore=RoundStart.Estimate(Read(last).State,0).Simulate();
                Check(opening.Wins==restore.Wins && opening.Titles==restore.Titles,"forecasts survive return");
                for(int i=0;i<n;i++) Check(server.Receive(clients[i],ids[i],
                    new Request{Op="next",Value=1,Run=1}),"rematch");
                Check(Read().Run==2 && Read().State.AllowPayback==((mask|(1<<last))==(1<<n)-1),"recheck on next run");
                rooms++;
                returns+=observed;
            }
        }
        Console.WriteLine($"PAYBACK ROOMS PASS | {rooms} capability mixes | {returns} returns | resume and rematch");
    }
}
