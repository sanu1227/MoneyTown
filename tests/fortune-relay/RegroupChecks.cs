using FestivalRelay;
using Sillyeok;

internal static class RegroupChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("lobby: "+reason);
    }

    public static void Run()
    {
        var cmd=new Request {Op="next",Run=3,Value=2,Code="omit",Ticket="omit",Name="omit",Screen=42,SupportsLobby=true};
        var sent=Wire.Decode<Request>(Wire.Encode(cmd.GuestCommand()));
        Check(sent.Op=="next" && sent.Value==2 && sent.Run==3 && sent.Screen==0 &&
            sent.Ticket==null && sent.Name==null && sent.Code==null && !sent.SupportsLobby,"guest vote only");
        for(int count=2;count<=4;count++) {
            Verify(count,false);
            Verify(count,true);
        }
        Console.WriteLine("REGROUP PASS | 2-4, old guest, split votes, screening, switch, late join, same code, stale, disconnect");
    }

    static void Verify(int n,bool older)
    {
        var rooms=new Rooms(()=>37u);
        var players=new Rooms.Client[4];
        var ids=new long[4];
        string code=null;
        void Join(int i)
        {
            var entry=rooms.Enter(new Request {Protocol=Wire.Protocol, Op=code==null?"create":"join",Code=code,
                Hero=i,Name=Roster.Names[i],SupportsLobby=!(older && i==1)});
            Check(entry.error==null,"enter");
            players[i]=entry.player;
            ids[i]=entry.id;
            code=entry.player.Code;
        }
        Report Read(int i=0)
        {
            var r=Wire.Decode<Report>(rooms.Snapshot(players[i],ids[i]));
            Check(r.IsValid() && r.Self==i && r.Code==code,"same seat and code");
            return r;
        }
        void Post(int i,string op,int value=0,int run=1,int screen=0)
        {
            Check(rooms.Receive(players[i],ids[i],new Request{Op=op,Value=value,Run=run,Screen=screen}),"send "+op);
        }
        void Finish() { for(int t=0;t<10000;t++) rooms.Tick(); }

        for(int i=0;i<n;i++) Join(i);
        var tickets=Enumerable.Range(0,n).Select(i=>Read(i).Ticket).ToArray();
        Post(0,"next",2,0);
        Check(!Read().CanRegroup && !Read().Seats[0].Lobby,"initial lobby");
        for(int i=0;i<n;i++) Post(i,"ready",1);
        Post(0,"next",2);
        Check(!Read().CanRegroup && Read().Playing && !Read().Seats[0].Lobby,"ignore early vote");
        Finish();
        Check(Read().State.Phase==Phase.Result && Read().CanRegroup!=older,"negotiated with every guest");
        Post(0,"next",2,0);
        Post(0,"next",1,2);
        Post(0,"next",3);
        Post(0,"next",-1);
        Check(!Read().Seats[0].Ready && !Read().Seats[0].Lobby,"wrong run or invalid choice");
        if(older) {
            Post(0,"next",2);
            Check(!Read().Seats[0].Lobby,"old room hides vote");
            for(int i=0;i<n;i++) Post(i,"ready",1);
            Check(Read().Run==2 && Read().State.Phase==Phase.Draw,"legacy rematch");
            Finish();
            for(int i=1;i<n;i++) rooms.Exit(players[i],ids[i],true);
            Check(Read().Playing && !Read().CanRegroup && Read().State.Phase==Phase.Result,"alone on old results");
            Post(0,"ready",1,2);
            Check(!Read().Playing && Read().Run==2 && Read().Seats.Length==1 && !Read().Seats[0].Ready,
                "legacy solo ready returns to the same lobby without starting a match");
            return;
        }

        var frozen=Wire.Encode(Read().State);
        Post(0,"next",2);
        Post(1,"next",1);
        var mixed=Read();
        Check(mixed.Seats[0].Lobby && mixed.Seats[1].Ready && mixed.Run==1,"no split decision");
        mixed.Seats[0].Ready=true;
        Check(!mixed.IsValid(),"no double votes");
        mixed=Read();
        mixed.Seats[0].Online=false;
        Check(!mixed.IsValid(),"no absent voters");
        mixed=Read();
        mixed.CanRegroup=false;
        Check(!mixed.IsValid(),"no hidden vote");
        Post(0,"next");
        Check(!Read().Seats[0].Lobby && !Read().Seats[0].Ready,"withdraw");
        Post(0,"next",2);
        Post(0,"inviteFilm",1);
        int id=Read().Show.Id;
        Check(!Read().Seats[0].Lobby,"inviter withdraws");
        Post(1,"next",2);
        Post(1,"joinFilm",screen:id);
        Post(1,"next",2);
        Check(!Read().Seats[1].Lobby && Read().Show.Multiple,"viewer cannot also vote");
        mixed=Read();
        mixed.Seats[0].Lobby=true;
        Check(!mixed.IsValid(),"viewer cannot claim a vote");
        Post(1,"exitFilm",screen:id);
        Post(0,"exitFilm",screen:id);
        Check(Wire.Encode(Read().State)==frozen,"reading and voting preserve the result");

        for(int i=1;i<n;i++) Post(i,"next",2);
        Check(Read().Playing,"last vote required");
        Post(0,"next",2);
        Post(0,"next",1);
        for(int i=0;i<n;i++) {
            var lobby=Read(i);
            Check(!lobby.Playing && lobby.Run==1 && lobby.Show==null && lobby.State==null && !lobby.CanRegroup &&
                lobby.Ticket==tickets[i] && lobby.Seats[i].Name==Roster.Names[i] && lobby.Seats[i].Hero==i &&
                lobby.Seats.All(s=>!s.Ready && !s.Lobby && s.Want==0),"fresh lobby with no leaked votes");
        }
        Post(0,"choose",1);
        Post(1,"choose",0);
        Check(Read().Seats[1].Hero==0 && Read().Seats[0].Hero==1,"trade again");
        int total=n;
        if(n<4) { Join(n); total++; }
        for(int i=0;i<total;i++) Post(i,"ready",1);
        Check(Read().State.Count==total && Read().Run==2 && Read().State.Players[0].Hero==1,"fresh draw after new join");
        Finish();
        Post(0,"next",2);
        Check(!Read().Seats[0].Lobby,"stale run after regroup");
        for(int i=0;i<total;i++) Post(i,"next",1,2);
        Check(Read().Run==3 && Read().State.Phase==Phase.Draw && Read().Seats.All(p=>!p.Ready && !p.Lobby),"quick rematch");
        Finish();
        Post(total-1,"next",2,3);
        rooms.Exit(players[total-1],ids[total-1],true);
        Check(!Read().Seats[total-1].Lobby,"disconnect clears pending choice");
        for(int i=0;i<total-1;i++) Post(i,"next",2,3);
        Check(!Read().Playing && Read().Seats.Length==total-1,"absent seat freed");
        Join(total-1);
        Check(Read().Seats.Length==total,"another friend can join");
    }
}
