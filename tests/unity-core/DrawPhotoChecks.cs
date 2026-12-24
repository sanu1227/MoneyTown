using System;
using System.Collections.Generic;
using Sillyeok;
using C=Sillyeok.NightCatalog;

static class DrawPhotoChecks
{
    static void Require(bool ok,string message)
    {
        if(!ok) throw new Exception("Turn photo: "+message);
    }

    static void CheckDartPhotos()
    {
        var live=new TurnJournal();
        var delayed=new TurnJournal();
        var late=new TurnJournal();
        int hits=0,paths=0,zero=0,twice=0,retained=0,unknown=0;
        var seen=new Dictionary<int,string>();
        for(uint seed=1;seed<=100;seed++) {
            var match=PracticeRound.BoothTrial(seed,2,(int)(seed%5),3);
            var frame=match.State;
            var n=frame.Night;
            live.Reset(); delayed.Reset();
            seen.Clear();
            int guard=40000,checkedTurn=-1;
            while(frame.Phase!=Phase.Result && --guard>0) {
                live.Observe(frame);
                if(frame.Picking || frame.Now%31==0) delayed.Observe(frame);
                if(frame.Picking) {
                    if(frame.Turn.Number>1 && frame.Turn.Id!=checkedTurn) {
                        checkedTurn=frame.Turn.Id;
                        late.Reset();
                        late.Observe(frame);
                        for(int i=0;i<live.Count;i++) {
                            var h=live[i];
                            string path=seen[h.At];
                            Require(live.StreetMoment(frame,i)==path,"original dart path");
                            var other=delayed.StreetMoment(frame,i);
                            Require(other==path || other==null && delayed[i]==null,"batched dart path");
                            string restored=late.StreetMoment(frame,i);
                            Require(restored==null || restored==path,"no invented bounce on rejoin");
                            if(path!=null) {
                                paths++;
                                if(path.Contains("→0→")) twice++;
                                if(path.EndsWith("→0점")) zero++;
                                if(restored!=null) retained++;
                                else if(late[i]!=null) unknown++;
                                if(frame.Hits.Count<12 || i==live.Count-1) Require(restored==path,"known dart start");
                            }
                            hits++;
                        }
                    }
                    if(!frame.Turn.Chosen(2)) match.Stamp(frame.Turn.Id,5+frame.Turn.Number%4);
                }
                int before=n.SignScore;
                match.Tick();
                var hit=frame.Latest;
                if(frame.Phase!=Phase.Fight || hit==null || hit.At!=frame.Now) continue;
                int sum=before-hit.Delta;
                string label=null;
                if(hit.To<0 && hit.Delta<0 && sum>7) {
                    int bends=(sum-1)/7;
                    label=bends>2?bends+"번 반사 · "+n.SignScore+"점":
                        before+(bends==1?"→7→":"→7→0→")+n.SignScore+"점";
                }
                seen[hit.At]=label;
            }
            Require(guard>0,"dart practice ended");
        }
        Require(paths>0 && twice>0 && zero>0 && retained>0 && unknown>0,"dart photo coverage");
        Console.WriteLine($"Dart photos {hits} contacts, {paths} bounces, zero={zero} twice={twice} restored={retained} ambiguous={unknown}");
    }

    // Keep the actual offer immediately before the match consumes a card.
    // Compare it to the full journal and a fresh client's twelve-hit view.
    public static void Run()
    {
        CheckDartPhotos();
        var route=new NightRoutes(1952);
        var live=new TurnJournal();
        var late=new TurnJournal();
        var draws=new int[4];
        var energy=new Dictionary<Impact,int>();
        int meters=0,surges=0,spent=0,recovered=0;
        int instant=0,seatsChecked=0;
        int finals=0,forms=0,recipes=0,bypassed=0,missing=0,retained=0;
        for(int run=0;run<144;run++) {
            int[] seats=run%3==0?new[]{0,1}:run%3==1?new[]{3,1,2}:new[]{2,0,1,3};
            uint seed=unchecked((uint)(10586+4*run)*2654435761u);
            var match=Match.ForNight(seed,seats,route.Next(),31).WithTurns(true,run/3%6,
                party:run%9==3,waiver:run%9==4);
            var s=match.State;
            var offers=new int[seats.Length];
            var bypass=new bool[seats.Length];
            live.Reset();
            energy.Clear();
            int guard=90000;
            while(s.Phase!=Phase.Result && --guard>0) {
                if(s.Phase==Phase.Fight) live.Observe(s);
                if(s.Picking) {
                    // The winning turn goes straight to the next encounter.
                    // That fresh hand has no photo from the previous stage.
                    if(s.Turn.Number==1) {
                        Require(!live.Ready(s) && live.Count==0,"new stage clears old photos");
                        Array.Clear(offers,0,offers.Length);
                    }
                    late.Reset();
                    late.Observe(s);
                    Require(live.Known==live.Count && late.Count==live.Count,"turn length");
                    Require(live.ChargeAfter(-1)==-1 && live.ChargeAfter(live.Count)==-1,"outside meter history");
                    for(int j=0;j<live.Count;j++) {
                        var h=live[j];
                        int charge=energy[h];
                        Require(live.ChargeAfter(j)==charge,"charge at impact");
                        Require(late.ChargeAfter(j)==(late[j]==null?-1:charge),"charge after rejoining");
                        meters++;
                        if(charge-h.ChargeBefore>=2) surges++;
                        if(charge<h.ChargeBefore && h.Partner>=0) spent++;
                        if(late.Known<live.Count && late[j]!=null && charge!=s.Charge) recovered++;
                        int size=h.Drawn>0?offers[h.From]:0;
                        Require((size>0)==(h.Drawn>0),"offer for each draw");
                        Require(live.DrawOptions(s,j)==size,"original hand");
                        Require(late.DrawOptions(s,j)==(late[j]==null?0:size),"rejoined hand");
                        if(size==0) continue;
                        draws[size]++;
                        offers[h.From]=0;
                        if(late[j]==null) missing++;
                        else if(late.Known<live.Count) retained++;
                        if(bypass[h.From]) bypassed++;
                        if(NightRecipe.Is(h.Drawn-1)) recipes++;
                        else if(h.Drawn-1>=C.FormBase) forms++;
                        if(s.Night.Kits[h.From].Items[10]==h.Drawn-1) finals++;
                    }
                    energy.Clear();
                    for(int seat=0;seat<s.Count;seat++) {
                        Require(offers[seat]==0,"no missing receipt");
                        Require(match.Stamp(seat,s.Turn.Id,5+seat),"choose");
                    }
                }

                int actor=s.Actor;
                var kit=actor<0?null:s.Night.Kits[actor];
                int options=kit==null?0:kit.Cards(s.Night.Boss,s.Double);
                bool skipsUltimate=kit!=null && s.Double && kit.Ultimate(s.Night.Boss);
                var previous=s.Latest;
                match.Tick();
                var hit=s.Latest;
                if(hit==null || hit==previous) continue;
                energy.Add(hit,s.Charge);
                if(hit.Drawn==0) {
                    Require(TurnJournal.OriginalOffer(s,hit)==0,"no odds without a card");
                    continue;
                }
                Require(actor==hit.From && actor>=0 && hit.Order==0,"primary move");
                Require(offers[actor]==0,"one draw per seat");
                Require(options!=0,"pre-draw hand");
                offers[actor]=C.Bits(options);
                Require(TurnJournal.OriginalOffer(s,hit)==offers[actor],"live offer including the final draw");
                instant++;
                seatsChecked|=1<<seats.Length;
                bypass[actor]=skipsUltimate;
            }
            Require(guard>0,"match ended");
        }
        Require(draws[1]>0 && draws[2]>0 && draws[3]>0 && finals>0 && forms>0 && recipes>0 &&
            bypassed>0 && missing>0 && retained>0,"all hand and rejoin cases");
        Require(instant>0 && seatsChecked==28,"live draws in 2-4 seat rooms");
        Require(surges>0 && spent>0 && recovered>0,"gains, duets and retained charge");
        Console.WriteLine($"Photo meters {meters} checked, extra={surges} spent={spent} rejoined={recovered}");
        Console.WriteLine($"Live card offers {instant} checked for 2, 3 and 4 seats");
        Console.WriteLine($"Card photos: sizes={draws[1]}/{draws[2]}/{draws[3]} ultimates={finals} " +
            $"forms={forms} recipes={recipes} bypassed={bypassed} missing={missing} retained={retained}");
    }
}
