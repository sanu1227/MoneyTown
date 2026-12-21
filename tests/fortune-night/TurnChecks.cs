using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // A 0.18 PC peer recorded this public opening before the expanded
    // tickets existed. Both versions must display identical forecasts.
    static void OpeningTickets()
    {
        var legacy=new Match(7722,2,0).WithTurns(true,0,false).State;
        legacy.AllowPayback=true;
        legacy.Rule=0;
        foreach(var (seat,stamp) in new[]{(0,5),(1,1)}) {
            legacy.Players[seat].LastSeal=stamp;
            legacy.Players[seat].Seals=1<<stamp;
        }
        var first=new Match.RoundOdds(legacy).Simulate();
        Check(first.Wins==4044 && first.Titles==3125,"0.18 forecast "+first.Wins+"/"+first.Titles);

        foreach(int venue in new[]{0,5,10,15,20,25})
        foreach(int stub in new[]{1,2,5,9})
        foreach(int who in new[]{-1,0})
        foreach(int power in new[]{-4,3}) {
            var s=new Match(13,0,1).WithTurns().State;
            s.Expeditions=new[]{new NightState {Zones=new[]{venue},Round=0}};
            s.Actor=0; s.Turn.Stub=stub;
            var draw=new DrawBag(99);
            int target=who,value=power;
            TurnTable.Card(s,draw,ref target,ref value);
            Check(target==who && value==power && draw.Pick(100000)==new DrawBag(99).Pick(100000),
                "opening unexpectedly applied ride "+venue+"/"+stub);
        }
    }

    static void TurnChecks()
    {
        OpeningTickets();
        int[] mix=new int[5];
        for(int i=1;i<=TurnTable.Tickets;i++) mix[(int)TurnTable.Kind(i)]++;
        Check(mix.SequenceEqual(new[]{148,4,4,4,40}),"wheel ranges");
        int[] faces=new int[BlackTicket.Last+1];
        for(int i=0;i<BlackTicket.Range;i++) faces[BlackTicket.Ticket(i)]++;
        for(int i=1;i<faces.Length;i++)
            Check(faces[i]==(i==200?0:BlackTicket.Weight(i)),"ticket weight "+i);
        Check(faces.Skip(BlackTicket.First).Sum()==500 && faces[211]==1 && faces[212]==1,"black ticket split");
        var routes=new NightRoutes(932);
        var p=new PracticeRound(123,2,routes.Next(),31,true);
        var solo=p.State;
        while(solo.Phase==Phase.Draw) p.Tick();
        int now=solo.Now,team=solo.Team;
        for(int i=0;i<9000;i++) p.Tick();
        Check(solo.Picking && solo.Turn.Ready==3 && solo.Now==now && solo.Team==team &&
            solo.Hits.Count==0 && solo.Turn.Stub==0 && solo.Roll==0 && solo.Turn.Waited==0,"solo waits forever");
        Check(!p.Stamp(0,8) && !p.Stamp(1,4) && !p.Press(7) && p.Stamp(1,5) && !p.Stamp(1,8),"one pick");
        p.Tick();
        Check(!solo.Picking && solo.Turn.Stub==0,"sealed spinner");
        Check(!p.Stamp(1,7) && !p.Stamp(2,7),"no queue");
        while(solo.Turn.Stub==0) p.Tick();
        var t=solo.Turn;
        Check(t.Step==TurnStep.Showing && t.Draws==1 && solo.Night.Valid(solo),"wheel opens once");

        var net=Match.ForNight(731,Heroes(4),routes.Next()).WithTurns(true);
        var s=net.State;
        while(!s.Picking) net.Tick();
        t=s.Turn;
        net.Stamp(1,t.Id,5);
        net.Stamp(3,t.Id,8);
        for(int i=1;i<TurnTable.OnlineSeconds*Frame.Rate;i++) net.Tick();
        Check(s.Picking && t.Ready==2 && t.Seconds==1 && t.TimedOut==0 && s.Night.Valid(s),"wait last tick");
        net.Tick();
        Check(t.TimedOut==5 && t.Picks[1]==5 && t.Picks[3]==8 && t.Ready==4 && !s.Picking && s.Night.Valid(s),"only missing");
        int[] picks=t.Picks; t.Picks=new int[3]; Check(!s.Night.Valid(s),"missing seat"); t.Picks=picks;
        int first=t.Order[0]; t.Order[0]=t.Order[1]; Check(!s.Night.Valid(s),"duplicate actor"); t.Order[0]=first;
        t.Stub=5; Check(!s.Night.Valid(s),"early reveal"); t.Stub=0;
        t.Totals[3]=1; Check(!s.Night.Valid(s),"impossible count"); t.Totals[3]=0;
        t.Rare[1]=int.MaxValue; Check(!s.Night.Valid(s),"rare id"); t.Rare[1]=0;
        Check(s.Night.Valid(s),"restore");

        int seen=0,windows=0,casts=0,checks=0;
        int[] rides=new int[6];
        for(int count=2;count<=4;count++) for(int run=0;run<12;run++) {
            var route=routes.Next();
            uint seed=Seed(run+145);
            var game=Match.ForNight(seed,Heroes(count),route,31).WithTurns();
            var fast=Match.ForNight(seed,Heroes(count),route,31).WithTurns();
            var timed=Match.ForNight(seed,Heroes(count),route,31).WithTurns(true);
            s=game.State;
            int stall=0;
            (int X,int Y)[] spots=null;
            while(s.Phase!=Phase.Result) {
                if(s.Picking) {
                    if(s.Turn.Number==1) spots=s.Players.Select(f=>(f.X,f.Y)).ToArray();
                    else Check(spots.SequenceEqual(s.Players.Select(f=>(f.X,f.Y))),"regroup before every deal");
                    int id=s.Turn.Id;
                    Check(timed.State.Picking && timed.State.Turn.Id==id,"turn sync");
                    for(int seat=0;seat<count;seat++) {
                        Check(game.Stamp(seat,id,5+(seat+id)%4),"legal pick");
                        Check(!game.Stamp(seat,id,5),"no replacement");
                    }
                    for(int tick=0;tick<TurnTable.OnlineSeconds*Frame.Rate-1;tick++) timed.Tick();
                    windows++;
                }
                int previous=s.Now;
                game.Tick(); timed.Tick();
                if(previous==s.Now) {
                    Check(++stall<3 && s.Turn.Step==TurnStep.Spinning,"no hidden stall");
                    continue;
                }
                stall=0;
                if(!s.Night.Valid(s)) {
                    Console.WriteLine("cuts "+Wire.Encode(s.Turn.Cuts));
                    throw new Exception($"turn state {s.Turn.Step} {s.Night.Key} {s.Now}, {s.Night.StuntId} seat {s.Night.StuntBy}");
                }
                checks++;
                if(s.Turn.Step==TurnStep.Showing && s.Turn.At==s.Now) {
                    int ticket=s.Turn.Stub;
                    Check(ticket==timed.State.Turn.Stub && s.Turn.Order.SequenceEqual(timed.State.Turn.Order),"same draw");
                    if(ticket<=12) {
                        seen|=1<<(ticket-1);
                        Check(s.Turn.Rare[0]==ticket && s.Turn.When[0]==s.Turn.Number &&
                            s.Turn.Where[0]==s.RoundKey,"rare log");
                        if(ticket==1) {
                            if(s.Night.Boss) Check(s.Enemy==1,"boss 1");
                            else for(int j=0;j<s.Night.Pack.Count;j++) {
                                var pack=s.Night.Pack;
                                if((pack.InPlay&(1<<j))!=0) Check(pack.Life[j]==1,"live 1");
                                if(pack.Joined[j]<0) Check(pack.Life[j]==s.Night.UnitHP(j),"wait intact");
                            }
                        }
                        if(ticket==2) Check(s.Team==s.MaxTeam && s.Charge==s.Capacity,"refill");
                        if(ticket==5) Check(s.Team==1 && s.Charge==0,"1 hp");
                    } else if(ticket<=52) {
                        int area=s.Night.Zone/5;
                        bool good=ticket<=32;
                        rides[area]|=good?1:2;
                        if(area==5) Check(s.Turn.Order[good?count:0]==-1 && s.Charge==(good?s.Capacity:0),"train");
                    }
                }
                if(s.Phase==Phase.Fight && !s.Between) {
                    for(int j=0;j<count;j++) {
                        game.Press(j,1+(j+s.Now)%4);
                        game.React(j,1+(j+s.Now)%4);
                    }
                    if(s.Streak==0 && s.Actor>=0) Check(s.Verb==s.Turn.Picks[s.Actor],"seat card retained");
                }
                if(s.Latest?.At==s.Now || s.Age==0) {
                    fast.NextNightBeat();
                    Same(s,timed.State,true);
                    Same(s,fast.State,false);
                    if(s.Latest?.At==s.Now) casts++;
                }
            }
        }
        Check(seen==4095 && rides.All(x=>x==3),"all 12 events / 6 rides, both sides");
        Console.WriteLine($"Turn checks · {checks} ticks, {windows} picks, {casts} hits, manual/timeout/skip parity, 12 events, 12 ride outcomes");
        QuickTurns();
        ShuffleScenes();
        SampleTurns();
        ComicChecks();
    }

    static void ShuffleScenes()
    {
        CheckSearch();
        Check(SceneRack.Totals.SequenceEqual(new[]{28,278,218,326,563}),"section counts");
        var entries=SceneRack.Groups.SelectMany(row=>row).ToArray();
        Check(entries.Distinct().Count()==27 && entries.Length==27,"all shelves");
        var seen=new bool[TurnSample.Total];
        var reel=Reel.Rare;
        foreach(var target in entries) {
            var e=SceneRack.Get(reel);
            Check(reel==target && e.Pages>0 && e.Count>0 && e.Count%e.Pages==0 &&
                SceneRack.Lookup(e.Id,out var choice) && choice==reel,"cycling section "+reel);
            for(int i=e.Start;i<e.End;i++) {
                int item=e.Focus(i)-e.Headers(i);
                Check(!seen[i] && SceneRack.At(i)==target && item>=0 && item<e.PerPage &&
                    e.Page(i)*e.PerPage+item==i-e.Start,"return folder "+i);
                seen[i]=true;
            }
            reel=e.Next;
        }
        Check(reel==Reel.Rare && seen.All(v=>v) && !SceneRack.Lookup("turnFilmBogus",out _),"one cycle");
        for(uint seed=0;seed<80;seed++) {
            int last=-1;
            var deck=new SceneRack(seed);
            for(int pass=0;pass<3;pass++) {
                Array.Clear(seen,0,seen.Length);
                if(pass==0) for(int n=0;n<seen.Length;n+=3) { deck.Open(n); deck.Open(n); seen[n]=true; last=n; }
                int count=seen.Count(b=>!b);
                for(int j=0;j<count;j++) {
                    int index=deck.Draw();
                    Check(index!=last && !seen[index],"no repeated shuffle "+seed);
                    seen[index]=true; last=index;
                    deck.Open(index);
                    Check(deck.Remaining==count-j-1,"no duplicate charge");
                }
                Check(seen.All(v=>v),"no skipped scenes");
            }
        }
        Console.WriteLine("Cinema menu · 5 sections, "+entries.Length+" reels, "+seen.Length+" scenes, 80 seeds x 3 cycles");
    }

    static void SampleTurns()
    {
        Check(TurnSample.Count==TurnTable.Rare+NightCatalog.Zone.Length*2+BlackTicket.Count+GoldTicket.Count,"all replays");
        Check(TurnSample.MixStart==TurnSample.Count+NightStunt.Names.Length && TurnSample.SignalStart==TurnSample.MixStart+NightMix.Count &&
            TurnSample.CarryStart==TurnSample.SignalStart+SignalTicket.Count*2 && TurnSample.RoadStart==TurnSample.CarryStart+25 && TurnSample.ClauseStart==TurnSample.RoadStart+90 &&
            TurnSample.BandStart==TurnSample.ClauseStart+ClauseTicket.Count*2 && TurnSample.TapeStart==TurnSample.BandStart+12 &&
            TurnSample.VisitorStart==TurnSample.TapeStart+NightTape.Clips && TurnSample.HabitStart==TurnSample.VisitorStart+VisitorTicket.Count &&
            TurnSample.MenuStart==TurnSample.HabitStart+NightHabit.Count && TurnSample.MaskStart==TurnSample.MenuStart+54 &&
            TurnSample.RibbonStart==TurnSample.MaskStart+MaskTicket.Count && TurnSample.TransferStart==TurnSample.RibbonStart+68 &&
            TurnSample.TandemStart==TurnSample.TransferStart+NightTransfer.Count &&
            TurnSample.BonusStart==TurnSample.TandemStart+24 && TurnSample.RescueStart==TurnSample.BonusStart+56 &&
            TurnSample.DrinkStart==TurnSample.RescueStart+24 && TurnSample.CharmStart==TurnSample.DrinkStart+24 &&
            TurnSample.DodgeStart==TurnSample.CharmStart+32 && TurnSample.CupStart==TurnSample.DodgeStart+72 && TurnSample.KickStart==TurnSample.CupStart+64 &&
            TurnSample.TuneStart==TurnSample.KickStart+80 && TurnSample.Total==TurnSample.TuneStart+344,"all boarding scenes");
        int runs=0,frames=0;
        for(int i=0;i<TurnSample.Total;i++) {
            int ticket=0,ally=-1,foe=-1;
            RoadPass firstLane=default;
            for(int seat=0;seat<4;seat++) {
                var sample=new TurnSample(i,seat);
                var p=sample.Round;
                var s=p.State;
                int id=s.Turn.Id,opened=s.Now;
                Check(s.Turn.FunnyCount==0,"no invisible comic");
                Check(s.Night.Boss==TurnSample.Boss(i) && s.Night.IsRehearsal && s.Picking && !sample.Ended &&
                    s.Night.Valid(s) && !s.Turn.Chosen(seat) && TurnSample.Venue(i)==s.Night.Zone &&
                    (i<12 || i>=TurnSample.BlackStart || s.Night.Zone==(i-12)/2),"open scene "+i);
                Check(p.Stamp(id,5+(seat+i)%4),"pick in scene "+i);
                int guard=900;
                while(!sample.Ended && --guard>0) {
                    p.Tick();
                    Check(s.Night.Valid(s) && s.Turn.Id==id,"scene "+i+" seat "+seat+" tick "+s.Now);
                    frames++;
                    if(s.Turn.Step!=TurnStep.Showing) continue;
                    int stub=s.Turn.Stub;
                    Check(TurnSample.Matches(i,stub) && (ticket==0 || ticket==stub),"sample ticket "+i);
                    ticket=stub;
                    if(i==1) Check(sample.Team==1 && s.Team==80 && s.Charge==s.Capacity,"last chance");
                    if(i==4) Check(sample.Team==80 && s.Team==1 && s.Charge==0,"lose everything");
                    if(i==8) Check(s.Team==sample.Team-48 && s.Enemy==sample.Enemy+25,"swap");
                }
                Check(guard>0 && sample.Ended && ticket!=0 && !s.Picking && s.Night.IsRehearsal &&
                    (seat==0 || ally==s.Team && foe==s.Enemy),"irrelevant seats and gestures "+i);
                if(sample.Road) {
                    var pass=s.Night.Crossing;
                    if(seat==0) firstLane=pass;
                    else Check(pass.Equals(firstLane),"road changed with performer "+i);
                    Check(s.Night.Zone==(i-TurnSample.RoadStart)/3 && s.Night.Round==(i-TurnSample.RoadStart)%3 &&
                        pass.Hit && pass.At>opened && pass.Applied>0 && pass.Delta!=0 &&
                        s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Traffic &&
                        s.Turn.Cuts[0].Vehicle==pass.Face,"road scene "+i);
                }
                if(sample.Parcel) {
                    var receipt=s.Night.Incoming;
                    Check(receipt.Opened && receipt.At>opened && receipt.Opener==sample.Employee &&
                        s.Night.Origin==i-TurnSample.CarryStart && receipt.Delta!=0 && s.Turn.CutCount==1 &&
                        s.Turn.Cuts[0].Joke==Gag.Delivery && s.Turn.Cuts[0].Parcel==s.Night.Origin+1,
                        "delivery performance "+i);
                }
                if(sample.Tune) {
                    int item=i-TurnSample.TuneStart;
                    var n=s.Night;
                    var a=n.TuneAt(n.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && !sample.Kick && n.Boss &&
                        n.Leg>=3 && n.TuneLog.Length==1 && a.Result==TurnSample.TuneFace(item) &&
                        a.Id==TurnSample.TuneId(item) && a.Mate==TurnSample.TuneMate(item) &&
                        a.Input==TurnSample.TuneTarget(item) && a.Power==TurnSample.TuneInput(item) &&
                        a.Raw==TurnSample.TuneForce(item) && a.To==a.Original && (a.Delta!=0 || a.Charge!=0) &&
                        (item>=64 || a.Id%64==item) && (item!=86 || a.Delta==-56 && a.Left==0) &&
                        (item!=87 || a.Delta==-80 && a.Left==0),"repair cast "+item);
                }
                if(sample.Kick) {
                    int item=i-TurnSample.KickStart;
                    var n=s.Night;
                    var a=n.KickAt(n.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && !sample.Drink && !sample.Cup &&
                        !sample.Dodge && n.Leg>=4 && !n.Boss && a.Id==TurnSample.KickId(item) &&
                        a.Result==TurnSample.KickFace(item) && a.Hit==TurnSample.KickHit(item) &&
                        a.Fallen==TurnSample.KickFallen(item) && a.Raw==TurnSample.KickForce(item) &&
                        n.KickLog.Length==1 && a.To==a.Original && (a.Delta==0)==(item==77) &&
                        (item>=64 || a.Id==item) && (item!=78 || a.Delta==75 && a.Charge==4) &&
                        (item!=79 || a.Delta==-74 && a.Left==0 && a.Charge==-5),"kick cast "+item);
                }
                if(sample.Dodge) {
                    int item=i-TurnSample.DodgeStart;
                    var n=s.Night;
                    var a=n.DodgeAt(n.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && !sample.Charm && !n.Boss &&
                        a.Pitcher==TurnSample.Thrower(item) && a.Id==TurnSample.CourtId(item) &&
                        a.Result==TurnSample.CourtFace(item) && a.Raw==TurnSample.CourtForce(item) && n.DodgeLog.Length==1 &&
                        a.To==a.Original && a.Delta!=0 && (item>=64 || a.Id==item) &&
                        (item<69 || a.ShieldGain>0) && (item!=70 || a.Delta==39 && a.ShieldGain==13) &&
                        (item!=71 || a.Delta==-80 && a.Left==0 && a.ShieldGain==4),"dodge cast "+item);
                }
                if(sample.Charm) {
                    int item=i-TurnSample.CharmStart;
                    var n=s.Night;
                    var a=n.CharmAt(n.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && !sample.Drink && n.Boss &&
                        a.Zone==TurnSample.Pendant(item) && a.Ring==TurnSample.Clasp(item) &&
                        a.Result==TurnSample.CharmFace(item) && a.Fee>0 && n.CharmLog.Length==1 &&
                        (n.WinnerAt(a.Leg*4-1)==1)==TurnSample.WonCharm(item) &&
                        (item>=25 || a.Zone==item && a.Ring==item%16 && a.Result==NightCharm.Forward) &&
                        (item<25 || a.Result!=NightCharm.Forward) &&
                        (item<30 || a.Raw==-99 && a.Left==0 && a.To==(item==30?-1:a.Owner) &&
                            a.Delta==(item==30?-32:-34)),"charm sample "+item);
                }
                if(sample.Cup) {
                    int cupId=i-TurnSample.CupStart;
                    var a=s.Night.DrinkAt(0);
                    Check(sample.Drink && !sample.Dodge && a.Seen && a.At>opened && a.Owner==sample.Employee &&
                        s.Night.FizzLog.Length==1 && a.Key==0 && a.Waste>0 && a.Id==cupId && a.Result==NightFizz.Lid,
                        "same recipe as the printed journal "+cupId);
                } else if(sample.Drink) {
                    int item=i-TurnSample.DrinkStart;
                    var a=s.Night.DrinkAt(0);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && !sample.Rescue && a.Key==0 &&
                        a.Id==TurnSample.OrderId(item) && a.Result==TurnSample.FlavorRoll(item) && a.Waste>0 &&
                        s.Night.FizzLog.Length==1 && (item>=16 || NightFizz.Flavor(a.Id)==item) &&
                        (item<16 || item>=20 || NightFizz.Cup(a.Id)==item-16) &&
                        (item!=20 || a.Gain==2 && a.Delta<0) && (item!=21 || a.Blocked>0 && a.Delta==0) &&
                        (item<22 || a.To==a.Owner && a.Delta==(item==22?33:-80) && a.Gain==(item==22?4:-5)),
                        "refill sample "+item);
                }
                if(sample.Rescue) {
                    int item=i-TurnSample.RescueStart;
                    var a=s.Night.RescueAt(s.Night.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && a.Starter==TurnSample.Caller(item) &&
                        s.Night.Key==16 && a.Id==TurnSample.Uniform(item) && a.Result==TurnSample.Response(item) &&
                        a.Delta!=0 && !sample.Bonus && s.Night.RescueLog.Length==1 &&
                        (item>=16 || NightRescue.Suit(a.Id)==item) && (item<16 || item>=20 || NightRescue.Dept(a.Id)==item-16) &&
                        (item!=20 || a.Change<0 && a.Delta<0) && (item!=21 || a.Change>0 && a.Delta>0) &&
                        (item<22 || a.To==a.Starter && a.Delta==(item==22?19:-79)),"rescue sample "+item);
                }
                if(sample.Bonus) {
                    int item=i-TurnSample.BonusStart;
                    var a=s.Night.BonusAt(s.Night.Leg);
                    Check(a.Seen && a.At>opened && a.Owner==sample.Employee && s.Night.Final &&
                        a.Id==TurnSample.BonusItem(item) && a.Result==TurnSample.BonusOutcome(item) &&
                        a.To==a.Original && a.Delta!=0 && !sample.Tandem && s.Night.BonusLog.Length==1 &&
                        (item<54 || a.To<0 && a.Delta==(item==54?-68:42)),"2+1 performance "+item);
                }
                if(sample.Tandem) {
                    int item=i-TurnSample.TandemStart;
                    var a=s.Night.TandemAt(s.Night.Leg);
                    Check(a.Seen && a.At>opened && a.Lead==sample.Employee && a.Mate!=a.Lead && a.Mate==TurnSample.SceneMate(item) &&
                        a.Id==TurnSample.ScenePair(item) && a.Result==TurnSample.SceneEffect(item) &&
                        a.To==a.Original && a.Delta!=0 && !sample.Transfer && s.Night.PairLog.Length==1,
                        "tandem sample "+item);
                }
                if(sample.Transfer) {
                    int item=i-TurnSample.TransferStart;
                    var a=s.Night.Transfer(sample.Employee);
                    var k=s.Night.Kits[sample.Employee];
                    Check(s.Night.Final && !s.Night.Scored && !sample.Ribbon && a.Seen && a.At>opened &&
                        NightTransfer.Paired(k) && a.Result==item && s.Hits.Any(a.Matches),"transfer scene "+i);
                    var events=s.Hits.Where(h=>h.Root==a.Root && h.Order>0).ToArray();
                    for(int slot=2;slot<=3;slot++) if(a.Includes(slot))
                        Check(events.Any(h=>h.From==sample.Employee && h.Source==k.Items[slot]+1),"shown skill "+item);
                    if(item==NightTransfer.Friend) Check(events.Any(h=>h.From==a.Guest &&
                        h.Source==s.Night.Kits[a.Guest].Items[a.Slot]+1),"passenger");
                    if(item>=NightTransfer.Eject) Check(events.Any(h=>NightTransfer.Is(h.Source-1) &&
                        h.Delta< -32 && (item==NightTransfer.Eject)==(h.To<0)),"rare disembarkation");
                }
                if(sample.Ribbon) {
                    int item=i-TurnSample.RibbonStart;
                    var k=s.Night.Kits[sample.Employee];
                    var a=s.Night.Tie(sample.Employee);
                    Check(s.Night.Final && !s.Night.Scored && a.Seen && a.At>opened &&
                        NightRibbon.Id(k)==TurnSample.RibbonId(item) && a.Result==TurnSample.RibbonResult(item) &&
                        (item<NightRibbon.Count || NightRibbon.Paired(k.Items[10],k.Items[11])),"ribbon scene "+i);
                }
                if(sample.Mask) {
                    Check(s.Night.Masks && !s.Night.Scored && s.Turn.Star==sample.Employee &&
                        s.Turn.Kind==Surprise.Mask && s.Turn.Stub==MaskTicket.First+i-TurnSample.MaskStart &&
                        s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Mask && s.Turn.Cuts[0].From==sample.Employee,
                        "costume scene "+i);
                }
                if(sample.Menu) {
                    int item=i-TurnSample.MenuStart;
                    var open=sample.MenuHit;
                    Check(s.Night.Recipes && open!=null && open.At>opened && open.From==sample.Employee &&
                        open.Drawn==NightRecipe.Start+TurnSample.Dish(item)+1 && !s.Night.Scored,"menu scene "+i);
                    if(item>=48) {
                        var last=s.Hits.Last(h=>h.Root==open.Root && h.Source==open.Drawn);
                        Check(last.Delta<0 && (last.To<0)==(item%2==0) &&
                            (item<50?last.Delta==-16:item==50?last.Delta==-8:item==51?last.Delta==-2:true),
                            "menu bonus target "+item);
                    }
                }
                if(sample.Habit) {
                    var h=sample.HabitHit;
                    var k=s.Night.Kits[sample.Employee];
                    Check(s.Night.Habits && h!=null && h.At>opened && h.Source==i-TurnSample.HabitStart+NightHabit.Start+1 &&
                        k.Habit.Matches(h) && k.Habit.FirstAt<opened && s.Turn.Kind==Surprise.Normal && !s.Night.Scored &&
                        s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Habit &&
                        s.Turn.Cuts[0].Habit==i-TurnSample.HabitStart+1,"habit scene "+i);
                }
                if(sample.Visitor) {
                    Check(s.Night.Visitors && s.Turn.Star==sample.Employee && s.Turn.Kind==Surprise.Visitor &&
                        s.Turn.Stub==VisitorTicket.First+i-TurnSample.VisitorStart && !s.Night.Scored &&
                        s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Visitor,"visitor scene "+i);
                }
                if(sample.Tape) {
                    var hit=sample.TapeHit;
                    Check(hit!=null && hit.At>opened && hit.From==sample.Employee && s.Night.Taped && !s.Night.Scored &&
                        hit.Raw+NightTape.Change(hit.Tape,hit.Raw,hit.Original)==hit.Delta &&
                        NightTape.Clip(NightTape.Id(hit.Tape),NightTape.Outcome(NightTape.Read(hit.Tape)))==i-TurnSample.TapeStart,
                        "matching tape roll "+i);
                }
                if(sample.Band) {
                    var b=s.Night.Band;
                    int clip=i-TurnSample.BandStart;
                    int[] delta={16,16,3,3,2,3,5,4,-20,-12,0,19};
                    int[] crates={38,8,229,256};
                    Check(s.Night.OnDuty && b.At>opened && b.By==sample.Employee && b.Change==delta[clip] &&
                        b.Face==(clip<8?0:crates[clip-8]) && !s.Night.Scored &&
                        s.Turn.Level==TurnSample.BandLevel(clip) && s.Turn.CutCount==1 &&
                        s.Turn.Cuts[0].Joke==Gag.Foreman && s.Turn.Cuts[0].At==b.At,"armband clip "+clip);
                }
                if(sample.Clause) {
                    int clip=i-TurnSample.ClauseStart;
                    int[] team={80,80,0,0,78,0,75,0,30,0,76,0};
                    int[] foeLife={0,0,28,24,0,20,0,17,0,72,0,33};
                    Check(s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Clause &&
                        !s.Night.Waiver && s.Night.Clauses && s.Turn.Star==sample.Employee &&
                        s.Team==team[clip] && s.Enemy==foeLife[clip] && !s.Night.Scored,
                        "clause outcome "+clip+" "+s.Team+" "+s.Enemy);
                }
                if(sample.Signal) {
                    Check(s.Turn.CutCount==1 && s.Turn.Cuts[0].Joke==Gag.Broadcast &&
                        s.Turn.Cuts[0].Speak==s.Turn.Cuts[0].From,"broadcast strip "+i);
                    int clip=i-TurnSample.SignalStart;
                    int[] team={80,76,48,46,0,80,79,0,0,35,63,0};
                    int[] enemy={0,25,19,0,23,0,0,42,45,0,0,16};
                    Check(!s.Night.Party && s.Night.Signals && s.Turn.Star==sample.Employee &&
                        s.Team==team[clip] && s.Enemy==enemy[clip] && !s.Night.Scored,"broadcast outcome "+clip);
                }
                if(sample.Mix) {
                    var k=s.Night.Kits[sample.Employee];
                    Check(k.MixAt>opened && k.MixDelta!=0 && k.MixFace>0 &&
                        NightMix.Code(k)==NightMix.Start+i-TurnSample.MixStart,"mix performance "+i);
                }
                if(sample.Stunt) {
                    Check(s.Night.StuntRoll>0 && s.Night.StuntId==i-TurnSample.Count && s.Night.StuntAt>opened &&
                        s.Night.Arrived && s.Night.StuntDelta!=0 && s.Night.StuntBy==(i-TurnSample.Count+s.Night.Leg)%4,
                        "ride performance "+i);
                    Check(s.Turn.CutCount>0 && s.Turn.Cuts[0].Ride==s.Night.StuntId+1 &&
                        s.Turn.Cuts[0].Delta==s.Night.StuntDelta,"passenger comic "+i);
                }
                if(ticket==BlackTicket.Finish) Check(s.Team==80 && s.Enemy==0,"finish whole fight");
                if(ticket==BlackTicket.Fired) Check(s.Team==0 && s.Enemy>0,"lose whole fight");
                if(BlackTicket.Is(ticket)) Check(s.Turn.BlackCount>0 && s.Turn.Rare[0]==ticket,"black log");
                ally=s.Team; foe=s.Enemy; runs++;
            }
        }
        Console.WriteLine($"Sample reels · {runs} plays, {frames} frames, all {TurnSample.Total} scenes and 4 seats");
    }

    static void QuickTurns()
    {
        int mask=0,verified=0;
        var seats=Enumerable.Range(0,4).Select(i=>new Seat {Hero=i,Name="알바"+i,Online=true}).ToArray();
        for(int run=0;run<750;run++) {
            var g=new Match(Seed(71+run),0,1,2,3).WithTurns();
            var s=g.State;
            var view=new Report {Protocol=Wire.Protocol,Code="ABCDEF",Ticket=new string('A',32),Run=1,
                Self=0,Playing=true,NewRules=true,GoldRules=true,Seats=seats,State=s};
            if(run==0) {
                var direct=new Match.RoundOdds(s).Simulate();
                var repeat=RoundStart.Estimate(s,0).Simulate();
                Check(repeat.Wins==direct.Wins && repeat.Titles==direct.Titles && s.Age==0,"odds re-entry");
            }
            while(true) {
                if(s.Picking || s.Age==0 || s.Turn.At==s.Now || s.Latest?.At==s.Now || s.Phase==Phase.Result) {
                    Check(view.IsValid(),"quick turn "+run+" "+s.Phase+" "+s.Stage+" "+s.Turn.Step+" "+s.Now);
                    verified++;
                }
                if(s.Phase==Phase.Result) break;
                if(s.Picking) for(int seat=0;seat<s.Count;seat++) g.Stamp(seat,s.Turn.Id,5+seat);
                if(s.Turn.Step==TurnStep.Showing && s.Turn.Stub<=12) mask|=1<<(s.Turn.Stub-1);
                g.Tick();
            }
        }
        Check(mask==4095,"quick event coverage");
        Console.WriteLine($"Quick turns · {verified} frames, 750 games, all rare tickets, odds + recording");
    }
}
