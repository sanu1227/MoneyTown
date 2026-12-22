using FestivalRelay;
using Sillyeok;

internal static class ScreeningChecks
{
    static void Check(bool condition,string reason)
    {
        if(!condition) throw new InvalidOperationException(reason);
    }

    public static void Run()
    {
        foreach(string op in new[]{"inviteFilm","joinFilm","exitFilm","cheerFilm"}) {
            var send=new Request {Op=op, Run=3, Screen=5, Value=2, Code="unused", Ticket="private", Name="local"};
            var pass=Wire.Decode<Request>(Wire.Encode(send.GuestCommand()));
            Check(pass.Op==op && pass.Run==3 && pass.Screen==5 && pass.Value==2 &&
                pass.Ticket==null && pass.Code==null && pass.Name==null,"guest command fields");
        }
        Check(new Request{Op="resume"}.GuestCommand()==null,"no repeat identity");
        for(int n=2;n<=4;n++) { Verify(n); VerifyFinish(n); }
        Console.WriteLine("SHARED FINISH PASS | 2-4 viewers, mixed versions, resumed seats, original ids, stable result");
        Console.WriteLine("SCREENING PASS | 2-4 opt-in, countdown, cheer lock, stale commands, timeout, independent exits, rematch");
    }

    static void VerifyFinish(int n)
    {
        var hub=new Rooms(()=>1703u);
        var clients=new Rooms.Client[n];
        var ids=new long[n];
        void Enter(int seat,bool compatible)
        {
            var fresh=clients[seat]==null;
            var request=Request.Opening(fresh?seat==0?"create":"join":"resume",
                clients[0]?.Code,clients[seat]?.Ticket,Roster.Names[seat],seat);
            Check(request.SupportsFinish,"new clients advertise finish playback");
            request.SupportsFinish=compatible;
            var open=hub.Enter(Wire.Decode<Request>(Wire.Encode(request)));
            Check(open.error==null,"finish seat or resume");
            clients[seat]=open.player;
            ids[seat]=open.id;
        }
        Report Read(int seat=0)
        {
            var report=Wire.Decode<Report>(hub.Snapshot(clients[seat],ids[seat]));
            Check(report.IsValid(),"valid optional screening report");
            return report;
        }
        void Send(int seat,string op,int value,int show=0) =>
            Check(hub.Receive(clients[seat],ids[seat],new Request {Op=op,Value=value,
                Screen=op=="ready"?Shift.Confirmation(0,false,false,0):show,Run=op=="ready"?0:1}),op);
        void Step(int count) { for(int i=0;i<count;i++) hub.Tick(); }

        for(int i=0;i<n;i++) Enter(i,i!=n-1);
        Check(!Read().CanShareFinish,"no finish before result");
        for(int i=0;i<n;i++) Send(i,"ready",1);
        Step(35000);
        var old=Read();
        Check(old.State?.Phase==Phase.Result && old.State.Turn!=null && !old.CanShareFinish,
            "legacy participant keeps normal screenings");
        var before=Wire.Encode(old.State);
        var last=old.State.Latest;
        int pick=Screening.Select(old.State.Stage,Screening.FinishCell,last.Order);
        Check(Screening.IsFinish(pick) && !Screening.IsFinish(48) && !Screening.IsFinish(53),
            "existing ids do not move");
        Send(0,"inviteFilm",pick);
        Check(Read().Show==null,"cannot force finish on legacy viewer");
        Enter(n-1,true);
        Check(Read().CanShareFinish,"modern resume enables final chain");
        for(int beat=0;beat<4;beat++) {
            int candidate=Screening.Select(old.State.Stage,Screening.FinishCell,beat);
            var movie=Screening.Resolve(old.State,candidate,out int from,out int at);
            Check((movie!=null)==(beat<=last.Order) && from==Screening.FinishCell && at==beat,
                "only existing contacts can be marked");
        }
        Send(0,"inviteFilm",pick);
        var offer=Read(1);
        Check(offer.Show?.Pick==pick && offer.Show.Count==1,"invitation is opt-in");
        offer.CanShareFinish=false;
        Check(!offer.IsValid(),"report cannot expose unsupported screening");
        Send(1,"joinFilm",0,offer.Show.Id);
        Step(Screening.CountIn+1);
        for(int i=0;i<n;i++) {
            var message=Read(i);
            var movie=Screening.Resolve(message.State,message.Show.Pick,out int from,out int at);
            Check(message.Show.Started && message.Show.Contains(i)==(i<2) &&
                movie.Hits[at].At==last.At && movie.Hits[at].Delta==last.Delta &&
                from==Screening.FinishCell && message.Show.Duration==Screening.Length(movie),
                "all viewers resolve identical finish");
        }
        Enter(n-1,false);
        Check(Read().Show==null && !Read(n-1).CanShareFinish,"older resume safely ends optional screening");
        Step(Screening.OfferGap);
        Send(0,"inviteFilm",1);
        Check(Read(n-1).Show?.Pick==1,"normal highlights stay available");
        Enter(n-1,false);
        Check(Read().Show?.Pick==1 && before==Wire.Encode(Read(n-1).State),
            "resume keeps ordinary screening and match result");
    }

    static void Verify(int n)
    {
        var hub=new Rooms(()=>10u);
        var clients=new Rooms.Client[n];
        var ids=new long[n];
        for(int i=0;i<n;i++) {
            var entered=hub.Enter(new Request { Protocol=Wire.Protocol,Op=i==0?"create":"join",
                Code=clients[0]?.Code,Hero=i,Name=Roster.Names[i] });
            Check(entered.error==null,"open screening fixture");
            clients[i]=entered.player;
            ids[i]=entered.id;
        }
        Report Read(int seat=0)
        {
            var message=Wire.Decode<Report>(hub.Snapshot(clients[seat],ids[seat]));
            Check(message.IsValid(),"screening snapshot");
            return message;
        }
        void Send(int seat,string op,int value=0,int screen=0,int run=1) =>
            Check(hub.Receive(clients[seat],ids[seat],new Request { Op=op,Value=value,Screen=screen,Run=run }),"send "+op);
        void Step(int count) { for(int i=0;i<count;i++) hub.Tick(); }

        for(int i=0;i<n;i++) Send(i,"ready",1);
        Send(0,"inviteFilm",1);
        Check(Read().Show==null,"no invitations before result");
        Step(10000);
        var result=Read();
        Check(result.State.Phase==Phase.Result,"settled fixture");
        var invalid=Read();
        invalid.Screenings=new Screening[1];
        Check(!invalid.IsValid(),"empty screening element");
        invalid.Screenings=new Screening[2];
        Check(!invalid.IsValid(),"conflicting screenings");
        var same=Wire.Encode(result.State);
        int cell=Array.FindIndex(result.State.Bingo,x=>x.At!=0);
        var clip=Bingo.Replay(result.State,cell,out int mark);
        Check(clip!=null && mark>=0,"recorded stamp");
        int pick=Screening.Select(clip.Stage,cell,mark);
        Check(Screening.Resolve(result.State,pick,out int which,out int where)==clip &&
              which==cell && where==mark,"stamp ticket");
        for(int i=0;i<result.State.Moments.Count;i++) {
            var reel=result.State.Moments[i];
            for(int h=0;h<reel.Hits.Count;h++)
                Check(Screening.Resolve(result.State,Screening.Select(i,-1,h),out int slot,out int beat)==reel &&
                    slot<0 && beat==h,"any ordinary contact");
        }
        foreach(int wrong in new[]{0,int.MinValue,int.MaxValue,49,Screening.Select(clip.Stage,cell,(mark+1)%4)})
            Send(0,"inviteFilm",wrong);
        Send(0,"inviteFilm",pick,run:2);
        Check(Read().Show==null,"invalid slot and foreign run");
        Send(0,"inviteFilm",pick);
        var first=Read(1).Show;
        Check(first.Pick==pick && first.Count==1 && first.Contains(0) && first.Start<0,"explicit opt-in");
        Send(1,"inviteFilm",1);
        Send(1,"joinFilm",screen:first.Id+1);
        Check(Read().Show.Id==first.Id && Read().Show.Count==1,"racing invite and stale click");
        Step(Screening.Wait-1);
        Check(Read().Show!=null,"wait window");
        Step(1);
        Check(Read().Show==null,"unanswered invitation expires");
        Send(0,"inviteFilm",pick);
        int previous=Read().Show.Id;
        Send(0,"exitFilm",screen:previous);
        Send(0,"inviteFilm",pick);
        Check(Read().Show==null,"inviter cancellation and cooldown");

        Step(3*Frame.Rate);
        Send(1,"ready",1);
        Send(0,"inviteFilm",pick);
        int id=Read().Show.Id;
        Send(1,"joinFilm",screen:id);
        Send(1,"ready",1);
        Send(0,"exitFilm",screen:previous);
        var booked=Read();
        Check(!booked.Seats[1].Ready && booked.Show.Multiple && booked.Show.Start==Screening.CountIn,"count-in holds seats");
        Step(7);
        Send(1,"exitFilm",screen:id);
        Check(Read().Show.Start<0,"reset count-in when one participant remains");
        Send(1,"joinFilm",screen:id);
        if(n>2) Send(2,"joinFilm",screen:id);
        Step(Screening.CountIn-1);
        Send(1,"cheerFilm",2,id);
        Check(!Read().Show.Started && Read().Show.Cheers[1]==0,"no reaction before first frame");
        Step(1);
        var start=Read();
        Check(start.Show.Started && start.Show.Age==start.Show.Start && start.Show.Duration==Screening.Length(clip),
            "start from one room clock");
        if(n==4) {
            Send(3,"joinFilm",screen:id);
            Send(3,"cheerFilm",3,id);
            Check(!Read(3).Show.Contains(3) && Read(3).Show.Cheers[3]==0,"non-viewers keep browsing results");
        }
        Send(1,"cheerFilm",2,id);
        Send(1,"cheerFilm",1,id);
        Check(Read().Show.Cheers[1]==2,"reaction is visible and rate limited");
        Step(Screening.CheerGap);
        Send(1,"cheerFilm",4,id);
        Check(Read().Show.Cheers[1]==4,"reaction replacement");
        for(int i=0;i<n;i++) Check(Wire.Encode(Read(i).Show)==Wire.Encode(Read().Show),"same screening state");
        var wrongId=Read();
        wrongId.Show.Pick=0;
        Check(!wrongId.IsValid(),"reject invalid film");
        wrongId=Read();
        wrongId.Show.Viewers=1<<n;
        Check(!wrongId.IsValid(),"reject unknown seat");
        wrongId=Read();
        wrongId.Show.Cheers[1]=999;
        Check(!wrongId.IsValid(),"reject unknown cheer");
        wrongId=Read();
        wrongId.Show.Duration++;
        Check(!wrongId.IsValid(),"reject bad timeline");

        Send(0,"exitFilm",screen:id);
        Check(!Read().Show.Contains(0) && Read(1).Show.Started,"independent departure");
        Step(Screening.CheerHold);
        Check(Read().Show.Cheers[1]==0,"reaction timeout");
        Step(start.Show.Duration+Screening.Tail-Screening.CheerGap-Screening.CheerHold);
        Check(Read().Show==null && Wire.Encode(Read().State)==same,"replay cannot change match, stats or card");

        Send(0,"inviteFilm",1);
        int last=Read().Show.Id;
        Send(1,"joinFilm",screen:last);
        string ticket=Read(1).Ticket;
        hub.Exit(clients[1],ids[1]);
        Check(Read().Show.Count==1 && Read().Show.Start<0,"disconnect removes the viewer");
        var back=hub.Enter(new Request {Protocol=Wire.Protocol,Op="resume",Code=clients[0].Code,Ticket=ticket});
        Check(back.error==null && back.player==clients[1],"resume seat");
        ids[1]=back.id;
        Check(!Read(1).Show.Contains(1),"rejoin remains opt-in");
        Send(0,"exitFilm",screen:last);
        for(int i=0;i<n;i++) Send(i,"ready",1);
        Check(Read().Run==2 && Read().Show==null,"new game clears the show");
        Step(10000);
        Send(0,"inviteFilm",1,run:1);
        Check(Read().Show==null,"old game request stays retired");
    }
}
