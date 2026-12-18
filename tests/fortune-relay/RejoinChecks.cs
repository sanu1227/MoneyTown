using Sillyeok;

static class RejoinChecks
{
    static void Require(bool ok) {
        if(!ok) throw new InvalidOperationException("rejoin state");
    }
    public static void Run()
    {
        var plan=new Rejoin();
        Require(!plan.Queued && !plan.BeginIfDue(0));
        plan.Queue(75);
        plan.Queue(76);
        Require(plan.Queued && plan.Due==77 && !plan.BeginIfDue(76.99f));
        Require(plan.BeginIfDue(77) && plan.Dialing && !plan.BeginIfDue(78));
        plan.Received(80);
        Require(!plan.Queued && !plan.Dialing && plan.Attempts==1);
        plan.Received(94);
        plan.Queue(95);
        Require(plan.Due==100 && plan.BeginIfDue(100));
        plan.Queue(105);
        Require(!plan.Queued && !plan.BeginIfDue(106) && plan.Attempts==Rejoin.Limit);
        plan.Received(110);
        plan.Received(125);
        Require(plan.Attempts==0);
        plan.Queue(130);
        plan.Cancel();
        Require(!plan.Queued && !plan.BeginIfDue(133));
        plan.Queue(140);
        Require(plan.BeginIfDue(142));
        plan.Cancel();
        Require(!plan.Dialing && !plan.BeginIfDue(153));
        plan.Reset();
        Require(!plan.Queued && plan.Attempts==0);

        Report Seat(int n,int t) => new Report {
            Playing=true, Ticket="local"+n, Self=n, Run=3, Code="ABCD23",
            Seats=new []{new Seat(),new Seat{Hero=1}}, State=new Frame {Now=t}
        };
        var before=Seat(1,20);
        var next=Seat(1,32);
        Require(Rejoin.SameSeat(before,next) && !Rejoin.SameSeat(before,Seat(1,19)));
        Require(!Rejoin.SameSeat(before,Seat(0,32)) && !Rejoin.SameSeat(before,null));
        next.Run=4;
        Require(!Rejoin.SameSeat(before,next));
        next.Run=3; next.Ticket="different";
        Require(!Rejoin.SameSeat(before,next));
        next=Seat(1,32); next.Code="OTHER";
        Require(!Rejoin.SameSeat(before,next));
        next=Seat(1,32); next.Seats[1].Hero=2;
        Require(!Rejoin.SameSeat(before,next));
        Console.WriteLine("REJOIN PASS | delays, two-attempt limit, cancel, flapping link, identity, timeline");
    }
}
