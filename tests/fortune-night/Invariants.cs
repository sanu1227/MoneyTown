using System;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void Invariants()
    {
        var routes=new NightRoutes(146);
        var last=new int[]{-1,-1,-1,-1,-1,-1};
        int block=0;
        for(int run=0;run<500;run++) {
            var r=routes.Next();
            Check(NightRoutes.Valid(r),"route bounds");
            for(int leg=0;leg<6;leg++) {
                Check(r[leg]!=last[leg] && (block&(1<<r[leg]))==0,"repeat");
                block|=1<<r[leg];
            }
            last=r;
            if(run%5==4) { Check(block==(1<<30)-1,"no gaps"); block=0; }
        }
        var deck=new DrawBag(19);
        for(int i=0;i<2000;i++) {
            var k=new NightKit();
            k.Deal(deck);
            int first=k.Play(deck,false,false);
            Check(k.Play(deck,false,true)!=first,"double drew duplicate");
            first=k.Play(deck,false,false); k.Add(3,deck);
            int second=k.Play(deck,false,false),third=k.Play(deck,false,false);
            Check(first!=second && second!=third && first!=third,"bag insertion");
            k.Add(10,deck);
            int left=k.Hand;
            Check(k.Play(deck,true,false)==10 && k.Hand==left,"ultimate spent a card");
            Check(k.Play(deck,true,true)!=10,"double spent ultimate");
        }
        for(int players=2;players<=4;players++) for(int i=0;i<20;i++) {
            int[] path=routes.Next();
            var idle=Match.ForNight(Seed(i+1),Heroes(players),path,31);
            var live=Match.ForNight(Seed(i+1),Heroes(players),path,31);
            var fast=Match.ForNight(Seed(i+1),Heroes(players),path,31);
            var s=idle.State;
            int beats=0;
            while(s.Phase!=Phase.Result) {
                for(int seat=0;seat<players;seat++) {
                    live.Press(seat,1+(s.Now+seat)%8);
                    live.React(seat,1+(s.Now+seat)%4);
                    if(s.Night.GiftRound) {
                        live.Wish(seat,(s.Now+seat)%4);
                        live.OpenGift(seat);
                    }
                }
                idle.Tick(); live.Tick();
                if(s.Latest?.At==s.Now || s.Age==0) {
                    beats++;
                    fast.NextNightBeat();
                    Same(s,live.State,true);
                    Same(s,fast.State,false);
                }
            }
            Check(beats>12,"truncated run");
            for(int k=0;k<players;k++) {
                var a=s.Night.Kits[k];
                Check(a.Items.SequenceEqual(live.State.Night.Kits[k].Items) &&
                    a.Items.SequenceEqual(fast.State.Night.Kits[k].Items),"opening order changed gift");
            }
        }
        var f=Match.ForNight(72,Heroes(3),routes.Next());
        var frame=f.State;
        var n=frame.Night;
        Check(n.Valid(frame),"opening");
        var kit=n.Kits[0]; var items=kit.Items;
        kit.Items=new int[11]; Check(!n.Valid(frame),"short items"); kit.Items=items;
        n.Zones[2]+=5; Check(!n.Valid(frame),"zone group"); n.Zones[2]-=5;
        n.Settled=4; Check(!n.Valid(frame),"payout injection"); n.Settled=0;
        n.Status[0].Shield=5; Check(!n.Valid(frame),"shield overflow"); n.Status[0].Shield=0;
        int skill=items[2]; items[2]=items[1]; Check(!n.Valid(frame),"cross kind"); items[2]=skill;
        Check(n.Valid(frame),"restore");
        Console.WriteLine("Passed · 500 routes · 2,000 bags · 60 full input/idle/skip trios · malformed state");
    }

    static void Same(Frame a,Frame b,bool live)
    {
        var x=a.Night; var y=b.Night;
        Check(a.Phase==b.Phase && a.Now==b.Now && a.Roll==b.Roll && a.Stage==b.Stage && a.Rule==b.Rule &&
            a.Team==b.Team && a.Enemy==b.Enemy && a.Charge==b.Charge && x.Visited==y.Visited &&
            x.Victories==y.Victories && x.Machine==y.Machine && x.Tickets==y.Tickets && a.Won==b.Won,
            "input or clock changed outcome");
        Check(a.Latest?.Source==b.Latest?.Source && a.Latest?.To==b.Latest?.To &&
            a.Latest?.Delta==b.Latest?.Delta && a.Latest?.From==b.Latest?.From,"changed hit");
        if(!x.Boss) {
            Check(x.Pack.Life.SequenceEqual(y.Pack.Life) && x.Pack.Joined.SequenceEqual(y.Pack.Joined) &&
                x.Pack.Acting==y.Pack.Acting && x.Pack.Down.SequenceEqual(y.Pack.Down),"input changed group");
            if(a.Latest!=null) {
                var one=x.Pack.Trail[^1]; var two=y.Pack.Trail[^1];
                Check(one.By==two.By && one.To==two.To && one.Spill==two.Spill && one.Cast==two.Cast,"input changed target");
            }
        }
        if(live) Check(y.Valid(b),"invalid gesture frame");
    }
}
