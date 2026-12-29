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
    static void CheckHighlights()
    {
        // A single team HP bar can also receive an advance or a stage
        // adjustment. Only a plain, visible change can have a short caption.
        var t=new TurnState();
        t.Reset(2);
        t.Step=TurnStep.Picking;
        t.Number=t.Id=2;
        var frame=new Frame{Turns=new[]{t},Phase=Phase.Fight,MaxTeam=40};
        var book=new TurnJournal();
        int Read(int team,params Impact[] hits)
        {
            book.Reset();
            frame.Team=team;
            frame.Hits.Clear();
            frame.Hits.AddRange(hits);
            t.Hits[1]=hits.Length;
            book.Observe(frame);
            int pick=book.Highlight(frame);
            Require(!book.Pinned && book.Selected==-1,"a suggestion never opens the photo");
            return pick;
        }
        var ordinary=new Impact{From=1,To=-1,Delta=-3};
        var boss=new Impact{From=-1,To=1,Delta=-18};
        var zero=new Impact{From=0,To=-1,Delta=0,Double=true};
        var advance=new Impact{From=1,To=0,Delta=-9,Aid=10};
        var accident=new Impact{From=1,To=0,Delta=-8};
        var pair=new Impact{From=0,Partner=1,To=-1,Delta=-10};
        var rivalHeal=new Impact{From=0,To=-1,Delta=6};
        var help=new Impact{From=0,To=1,Delta=3};
        Require(Read(16,ordinary,boss,zero,advance)==-1,"no routine or mixed receipt");
        Require(Read(12,new Impact{From=0,To=0,Delta=-4,Double=true},
            new Impact{From=0,To=1,Partner=1,Delta=-2},
            new Impact{From=1,To=-1,Order=2,Delta=1})==-1,"routine mishaps stay in the journal");
        Require(Read(20,accident,ordinary,pair)==2,"large pair before solo mistake");
        Require(Read(15,pair,rivalHeal,help)==1,"rival heal before a routine recovery");
        Require(Read(11,pair,rivalHeal,help)==2 && book.Select(2) && book[2]==help,"photo links to exact rescue");
        Require(Read(8,help,accident,accident)==1,"stable first tie");
        Require(Read(12,accident,new Impact{From=0,To=0,Delta=-10})==1,"larger incident");
        Require(Read(30,new Impact{From=0,To=-1,Delta=-8,Double=true})==0,"large doubled hit");
        Require(Read(28,new Impact{From=0,To=-1,Delta=-8,Order=2})==0,"chain contact");
        t.Hits[1]++;
        book.Reset();
        book.Observe(frame);
        Require(book.Ready(frame) && book.Count>book.Known && book.Highlight(frame)==-1,"partial turn");
        Read(11,pair,rivalHeal,help);
        t.Id++;
        Require(book.Highlight(frame)==-1,"stale turn");
    }

    static int motionSamples,whole,singleOnReturn,fullFour,readOld;
    static void CheckPlayback(Frame frame,TurnJournal live,TurnJournal late,int index)
    {
        var hit=live[index];
        Require(live.Select(index),"include actual hit before playing");
        int count=live.PlaybackSpan(frame,out int first);
        Require(count>=1 && count<=4 && first==index-hit.Order,"starts at the right root");
        Require(first+count<=live.Known && (first+count==live.Count || live[first+count].Root!=hit.Root),
            "stop before the next actor");
        Require(live.Selected==index,"span query preserves current photo");
        if(hit.Order==0) {
            whole++;
            if(count==4) fullFour++;
        }
        int seat=live.OwnerOf(frame,index);
        Require(seat>=-1 && frame.Turn.Hits[seat+1]==count,"play a real seat with the accepted count");
        var hp=live.Health(index);
        var before=new HitBeat(live,index,frame.Count,-.01f);
        var at=new HitBeat(live,index,frame.Count,0);
        var recovered=new HitBeat(live,index,frame.Count,11);
        Require(!before.Landed && before.Team==hp.TeamBefore && before.Enemy==hp.FoeBefore &&
            before.Charge==hit.ChargeBefore && before.Hit==hit,"no early reaction in a replay");
        Require(at.Landed && at.Team==hp.TeamAfter && at.Enemy==hp.FoeAfter &&
            at.Charge==live.ChargeAfter(index) && at.Motion==0 && at.Hit==hit,"impact owns both meters");
        Require(recovered.Knock==0 && recovered.RecoilLift==0 && recovered.Team==at.Team &&
            recovered.Enemy==at.Enemy,"no HP drift during recovery");
        live.Pinned=false;
        Require(live.PlaybackSpan(frame,out _)==0,"closed photo cannot start a replay");
        if(late[index]!=null) {
            Require(late.Select(index) && late.PlaybackSpan(frame,out int known)==1 && known==index,
                "return without the lineup can replay just the known photo");
            late.Pinned=false;
            singleOnReturn++;
        } else {
            Require(!late.Select(index),"unknown photo");
            readOld++;
        }
        motionSamples++;
    }

    static int slips,withHit,baseOnly,extraOnly,bothForms;
    static void CheckGearReceipts(NightState trip)
    {
        for(int i=0;i<trip.Kits.Length;i++) {
            var k=trip.Kits[i];
            var r=new GearReceipt(trip,i);
            int owned=0,lit=0;
            for(int j=0;j<C.Slots;j++) {
                if(k.Items[j]<0) {
                    Require(GearReceipt.Played(k,j)<0,"empty slot");
                    continue;
                }
                owned++;
                bool menu=j==3 && NightRecipe.Id(k)>=0 && (k.Fired&NightRecipe.Flag)!=0;
                bool form=k.FormSlot==j && (k.Fired&NightKit.FormFlag)!=0;
                bool main=k.FiredSlot(j);
                int code=GearReceipt.Played(k,j);
                Require((code>=0)==(main || form || menu),"any fired version marks the slot");
                if(code<0) continue;
                if(menu || form) {
                    if(main) bothForms++;
                    else extraOnly++;
                } else baseOnly++;
                Require(code==(menu?NightRecipe.Start+NightRecipe.Id(k):form?C.FormBase+k.Form:k.Items[j]),
                    "correct form on the receipt");
                lit++;
            }
            Require(owned==r.Owned && r.Active==lit && lit<=owned,"count actual slots once");
            Require(lit==0?r.Slot<0 && !r.HasHit:r.Slot>=0 && GearReceipt.Played(k,r.Slot)>=0,
                "receipt selects one of the fired slots");
            if(r.HasHit) {
                var h=trip.Highlight(i,r.Column);
                Require(h.Seen && h.Source==r.Item+1 && !h.Before && h.Tape==0 && h.Combo==0 &&
                    h.Ride==0 && h.Partner==0 && h.Value==r.Amount,"matched the actual source instead of guessing");
                Require(r.Item==k.Items[r.Slot]?k.FiredSlot(r.Slot):
                    NightRecipe.Is(r.Item)?r.Slot==3 && (k.Fired&NightRecipe.Flag)!=0:
                    r.Slot==k.FormSlot && (k.Fired&NightKit.FormFlag)!=0,"matching equipment");
                withHit++;
            } else Require(r.Amount==0,"no hit numbers without a source");
            slips++;
        }
    }

    static int mixed,balanced,gainFirst,foeMixed,withAdvance;
    static void CheckSplits(Frame s,TurnJournal book)
    {
        for(int seat=-1;seat<s.Count;seat++) {
            int slot=seat+1,hits=s.Turn.Hits[slot];
            int start=book.StartOf(s,seat,hits);
            for(int side=0;side<2;side++) {
                bool enemy=side==1;
                int net=enemy?s.Turn.Foe[slot]:s.Turn.Team[slot];
                var split=book.SplitChange(start,hits,enemy,net);
                if(start<0) {
                    Require(split==default,"no invented breakdown for a missing chain");
                    continue;
                }
                int first=0,damage=0,heal=0;
                bool advance=false;
                void Track(int value) {
                    if(first==0) first=value;
                    if(value<0) damage-=value;
                    else heal+=value;
                }
                for(int i=start;i<start+hits;i++) {
                    var h=book[i];
                    if(!enemy) {
                        advance|=h.Aid>0;
                        Track(h.Aid);
                    }
                    if((h.To<0)==enemy) Track(h.Delta);
                    if(!enemy && s.Night.OnDuty && s.Turn.Level!=NightBand.Stroll &&
                        !NightBand.Guards(s.Turn.Level) && s.Night.Band.Matches(h)) Track(s.Night.Band.Change);
                }
                Require(net==heal-damage,"recorded contacts must reconcile with the room");
                if(heal==0 || damage==0) {
                    Require(split==default,"unchanged single-direction receipt");
                    continue;
                }
                Require(split==(first<0?(-damage,heal):(heal,-damage)),"sign order and exact totals");
                Require(book.SplitChange(start,hits,enemy,net+1)==default,"reject inconsistent receipt");
                mixed++;
                if(first>0) gainFirst++;
                if(net==0) balanced++;
                if(enemy) foeMixed++;
                if(advance) withAdvance++;
            }
        }
    }

    public static void Run()
    {
        CheckHighlights();
        CheckDartPhotos();
        var route=new NightRoutes(1952);
        var live=new TurnJournal();
        var late=new TurnJournal();
        var draws=new int[4];
        var energy=new Dictionary<Impact,int>();
        int meters=0,surges=0,spent=0,recovered=0,posted=0,quiet=0;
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
                    CheckSplits(s,live);
                    CheckSplits(s,late);
                    int pick=live.Highlight(s);
                    Require(late.Highlight(s)==(late.Known==live.Count?pick:-1),"same complete or silent partial turn");
                    if(pick>=0) {
                        var highlighted=live[pick];
                        Require(highlighted.From>=0 && highlighted.Aid==0 && highlighted.Delta!=0 && !live.Pinned,"actual crew incident");
                        posted++;
                    } else if(live.Count>0) quiet++;
                    Require(live.ChargeAfter(-1)==-1 && live.ChargeAfter(live.Count)==-1,"outside meter history");
                    for(int j=0;j<live.Count;j++) {
                        var h=live[j];
                        CheckPlayback(s,live,late,j);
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
            CheckGearReceipts(s.Night);
        }
        Require(draws[1]>0 && draws[2]>0 && draws[3]>0 && finals>0 && forms>0 && recipes>0 &&
            bypassed>0 && missing>0 && retained>0,"all hand and rejoin cases");
        Require(instant>0 && seatsChecked==28,"live draws in 2-4 seat rooms");
        Require(surges>0 && spent>0 && recovered>0,"gains, duets and retained charge");
        Require(motionSamples==meters && whole>0 && fullFour>0 && singleOnReturn>0 && readOld>0,
            "one through four hits, clipped history, and fresh history");
        Require(slips>300 && withHit>0 && withHit<slips && baseOnly>0 && bothForms>0,
            "ordinary activations, combinations and honest fallback");
        Console.WriteLine($"Gear receipts | seats={slips} matches={withHit} ordinary={baseOnly} combinedOnly={extraOnly} both={bothForms}");
        Console.WriteLine($"Motion photos hits={motionSamples} chains={whole} four={fullFour} " +
            $"singleOnReturn={singleOnReturn} olderThanRoom={readOld}");
        Console.WriteLine($"Photo meters {meters} checked, extra={surges} spent={spent} rejoined={recovered}");
        Console.WriteLine($"Live card offers {instant} checked for 2, 3 and 4 seats");
        Require(posted>0 && quiet>posted,"most real turns stay quiet");
        Console.WriteLine($"Split receipts: mixed={mixed} net-zero={balanced} heal-first={gainFirst} foe={foeMixed} advance={withAdvance}");
        Require(mixed>0 && balanced>0 && gainFirst>0 && foeMixed>0,"mixed health receipts covered");
        Console.WriteLine($"Last turn photos: posted={posted} quiet={quiet}");
        Console.WriteLine($"Card photos: sizes={draws[1]}/{draws[2]}/{draws[3]} ultimates={finals} " +
            $"forms={forms} recipes={recipes} bypassed={bypassed} missing={missing} retained={retained}");
    }
}
