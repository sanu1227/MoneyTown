using FestivalRelay;
using Sillyeok;

internal static class ReturnChecks
{
    const string Invite="ABCD2345WXYZ";

    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("result return: "+reason);
    }

    public static void Run()
    {
        for(int players=2;players<=4;players++) {
            Verify(players,1);
            Verify(players,2);
        }
        Console.WriteLine("RESULT RETURN PASS | internet 2-4, dropped before vote and after vote, no ghost ready, timeout, leave, lobby, replay");
    }

    static void Verify(int count,int vote)
    {
        var rooms=new Rooms(()=>37u,Invite);
        var players=new Rooms.Client[count];
        var ids=new long[count];
        var tickets=new string[count];
        void Join(int seat,bool resume=false)
        {
            var req=new Request {Protocol=Wire.Protocol, Op=resume?"resume":seat==0?"create":"join",
                Hero=seat, Name=Roster.Names[seat], Code=seat>0?Invite:null, Ticket=tickets[seat], SupportsLobby=true};
            var entry=rooms.Enter(req);
            Check(entry.error==null,"enter "+seat);
            players[seat]=entry.player;
            ids[seat]=entry.id;
            var view=View(seat);
            if(resume) Check(view.Ticket==tickets[seat] && !view.Seats[seat].Ready &&
                !view.Seats[seat].Lobby,"same ticket and fresh vote");
            tickets[seat]=view.Ticket;
        }
        Report View(int i=0) {
            var view=Wire.Decode<Report>(rooms.Snapshot(players[i],ids[i]));
            Check(view.IsValid() && view.Self==i && view.Code==Invite,"seat and report");
            return view;
        }
        void Wait(int ticks) { while(ticks-->0) rooms.Tick(); }
        void Start()
        {
            for(int i=0;i<count;i++) Join(i);
            for(int i=0;i<count;i++) Check(rooms.Receive(players[i],ids[i],new Request {Op="ready", Value=1}),"ready");
        }
        void Vote(int i,int choice) {
            Check(rooms.Receive(players[i],ids[i],new Request {Op="next",Value=choice,Run=1}),"vote");
        }
        void Drop(int i) => rooms.Exit(players[i],ids[i]);
        void Transition(int members)
        {
            var next=View();
            Check(next.Seats.Length==members && next.Seats.All(s=>s.Online && !s.Ready && !s.Lobby) &&
                (vote==1 && members>1 ? next.Playing && next.Run==2 : !next.Playing && next.Run==1),
                "next game or lobby");
        }
        Start();
        Wait(10000);
        var before=View(count-1);
        Check(before.CanRegroup,"has results");
        for(int i=1;i<count;i++) Drop(i);
        Vote(0,vote);
        var paused=View();
        Check(paused.CanRegroup && paused.Run==1 && paused.Seats.Length==count,"keep final until return");
        Check(paused.ReturnSeconds==Wire.ReturnWindow,"advertise grace");
        paused.ReturnSeconds=-1;
        Check(!paused.IsValid(),"negative countdown");
        paused.ReturnSeconds=Wire.ReturnWindow+1;
        Check(!paused.IsValid(),"oversized countdown");
        paused.ReturnSeconds=1;
        paused.Code="ABCD23";
        Check(!paused.IsValid(),"no LAN hold");
        Wait(29*Frame.Rate);
        Check(View().CanRegroup && View().ReturnSeconds==1,"grace not expired");
        Vote(0,0);
        for(int i=1;i<count;i++) {
            long former=ids[i];
            Join(i,true);
            rooms.Exit(players[i],former);
            Check(View(i).CanRegroup,"old pipe cannot evict returned seat");
        }
        var restored=View(count-1);
        Check(Rejoin.SameSeat(before,restored) && restored.ReturnSeconds==0,"kept final and identity");
        restored.ReturnSeconds=1;
        Check(!restored.IsValid(),"no phantom wait after all returned");
        for(int i=0;i<count-1;i++) Vote(i,vote);
        Wait(Frame.Rate);
        Check(View().CanRegroup,"waiting for last friend");
        Drop(count-1);
        Wait(30*Frame.Rate-1);
        Check(View().CanRegroup,"hold until last tick");
        Wait(1);
        Transition(count-1);

        rooms=new Rooms(()=>37u,Invite);
        Start();
        Wait(10000);
        for(int i=0;i<count-1;i++) Vote(i,vote);
        Check(!rooms.Receive(players[count-1],ids[count-1],new Request {Op="leave"}),"explicit exit");
        Transition(count-1);

        // Do not add a new wait for someone already absent for the
        // duration of the fight. Keep allowing their return until the vote.
        rooms=new Rooms(()=>37u,Invite);
        Start();
        Drop(count-1);
        Wait(10000);
        Check(View().ReturnSeconds==0,"old absence");
        for(int i=0;i<count-1;i++) Vote(i,vote);
        Transition(count-1);
    }
}
