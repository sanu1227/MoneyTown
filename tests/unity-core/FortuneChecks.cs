using System;
using System.Collections.Generic;
using Sillyeok;

static class FortuneChecks
{
    static void Must(bool ok,string name)
    {
        if(!ok) throw new Exception("Fortune invariant failed: "+name);
    }

    static void BadRoster(int[] heroes)
    {
        try { new Match(42,heroes); }
        catch(ArgumentException) { return; }
        throw new Exception("invalid roster accepted");
    }

    static void PierLights()
    {
        var f=new Match(9,0,1,2,3).State;
        f.Phase=Phase.Fight;
        var h=new Impact {From=0,To=-1,At=20,Root=1,Delta=-2};
        f.Hits.Add(h);
        PierCue At(float t,int feedback=2) => new PierCue(f.Stage,feedback,t,new HitBeat(f,t));

        foreach(int to in new[]{-1,2}) foreach(int delta in new[]{-2,0,2}) {
            h.To=to;
            h.Delta=delta;
            var flight=At(21.99f);
            Must(!flight.Inward && !flight.Pair && flight.Power==0 && flight.Lamp(.5f)==0,"no early lamps");
            Must(!At(23,0).Visible && !At(32,1).Visible,"disabled or settled lights");
            var start=At(23);
            var end=At(28.4f);
            var quiet=At(23,1);
            if(delta==0) {
                Must(start.Power==0 && !quiet.Visible,"capped healing stays quiet");
                continue;
            }
            bool inward=to==2?delta<0:delta>0;
            float first=inward?1:0;
            Must(start.Inward==inward && start.Lamp(first)>start.Lamp(1-first) &&
                 end.Lamp(first)<end.Lamp(1-first),"both rails follow public outcome");
            Must(!quiet.Full && quiet.Visible && quiet.Power<start.Power &&
                 quiet.Lamp(first)>At(28.4f,1).Lamp(first),"stationary reduced light");
        }
        h.To=-1; h.Delta=-6; h.Partner=3; h.Cause=Technique.Duet;
        Must(!At(21).Pair && At(25).Pair && At(25).Lamp(0)>.4f,"duet follows contact");
        f.Phase=Phase.Replay;
        f.Since=20; f.Enemy=0;
        var live=At(26);
        var hold=At(f.Since+HitBeat.LiveFinish+HitBeat.Inspect(0,1)*(Frame.ReplayTicks-HitBeat.LiveFinish));
        Must(Math.Abs(live.Tick-hold.Tick)<.001f && Math.Abs(live.Lamp(.5f)-hold.Lamp(.5f))<.001f,
             "rewind lamps to the same pose");
        for(float t=f.Since;t<f.Since+Frame.ReplayTicks;t+=.25f) {
            var view=At(t);
            for(int j=0;j<=20;j++) {
                var light=view.Lamp(j*.05f);
                Must(light>=0 && light<=1,"bounded lamp");
            }
        }
    }

    static void RoomFlightTiming()
    {
        var s=new Match(21,0,1,2,3).WithTurns(true).State;
        s.Phase=Phase.Fight;
        s.Turn.Step=TurnStep.Acting;
        s.Team=77;
        var hit=new Impact {From=1,To=2,Delta=-3,Root=1};
        int skipped=0,checks=0;
        foreach(float rate in new[]{1f,1.5f,2f}) for(int until=1;until<=5;until++) {
            int launch=40+until;
            hit.At=launch;
            float previous=0;
            for(int i=0;i<=36;i++) {
                s.Now=40;
                s.PhaseTicks=20;
                s.TargetAt=s.PhaseTicks+until;
                float elapsed=i/16f;
                float lead=RoomContact.Ahead(s,elapsed,rate);
                Must(lead>=previous && lead<=elapsed*rate,"no backward or faster flight");
                if(rate==1 || elapsed*rate<=until+1) Must(lead==elapsed*rate,"preserve regular interpolation");
                if(elapsed*rate>=until+HitBeat.Flight) skipped++;
                previous=lead;
                float presented=s.Now+lead;
                // A report can include either the launch tick or the following
                // tick. For a later packet, respect its result immediately.
                for(int late=0;late<=3;late++) {
                    s.Now=launch+late;
                    s.TargetAt=s.PhaseTicks+10-late;
                    s.Hits.Add(hit);
                    float first=Math.Max(s.Now,presented);
                    var shown=new HitBeat(s,first);
                    Must(shown.Landed==(late>=2) && shown.Team==(late>=2?77:80),"show the flight until contact");
                    Must(RoomContact.Ahead(s,elapsed,rate)==elapsed*rate,"do not hold a known strike");
                    s.Hits.Clear();
                    checks++;
                }
            }
        }
        Must(skipped>0,"reproduce early contact");
        s.TargetAt=s.PhaseTicks+1;
        s.Turn.Step=TurnStep.Spinning;
        Must(RoomContact.Ahead(s,2.25f,2)==4.5f,"spinner time unchanged");
        s.Turn.Step=TurnStep.Acting;
        s.Phase=Phase.Replay;
        Must(RoomContact.Ahead(s,2.25f,2)==4.5f,"replay time unchanged");
        s.Phase=Phase.Fight;
        s.Turn.Online=false;
        Must(RoomContact.Ahead(s,2.25f,2)==4.5f,"solo time unchanged");
        Console.WriteLine("Flight time | "+checks+" report positions, "+skipped+" premature contacts caught");
    }

    static void LastFlightTiming()
    {
        int quick=0,street=0,boss=0,pairs=0,crew=0,rivals=0;
        void Check(Frame frame)
        {
            var h=frame.Latest;
            if(h==null || h.Focus!=1 || h.Order!=0 || h.At!=frame.Now ||
                (h.Cause!=Technique.Basic && h.Cause!=Technique.Duet) ||
                ClauseTicket.Is(frame.Turn.Stub)) return;
            var takeoff=new HitBeat(frame,h.At);
            var landing=new HitBeat(frame,h.At+HitBeat.Flight);
            var first=TurnReadout.Live(frame,takeoff);
            var last=TurnReadout.Live(frame,landing);
            Must(takeoff.Finisher && !takeoff.Recap && !takeoff.Landed && !takeoff.Caption &&
                first.Actor==h.From && first.Receiver< -1 && first.Partner==h.Partner &&
                first.Owner==h.From && !first.Preparing,"last launch retains its actual issuer");
            Must(landing.Caption && last.Actor==first.Actor && last.Receiver==h.To &&
                last.Owner==first.Owner && last.Partner==first.Partner &&
                landing.Team==frame.Team && landing.Enemy==frame.Enemy,
                "finishing contact resolves exactly once");
            first.Totals(out int team,out int enemy,out int count);
            last.Totals(out int teamAfter,out int enemyAfter,out int after);
            Must(after==count+1 && teamAfter-team==HitBeat.TeamDelta(frame,h) &&
                enemyAfter-enemy==(h.To<0?h.Delta:0),"last hit is private during flight");
            if(frame.Night==null) quick++;
            else if(frame.Night.Boss) boss++;
            else street++;
            if(h.Partner>=0) pairs++;
            if(h.From<0) rivals++; else crew++;
        }
        for(int count=2;count<=4;count++) {
            int[] heroes=new int[count];
            for(int i=0;i<count;i++) heroes[i]=i;
            for(uint seed=1;seed<=16;seed++) {
                var game=new Match(seed,heroes).WithTurns(true);
                var s=game.State;
                for(int i=0;i<30000 && s.Phase!=Phase.Result;i++) {
                    if(s.Picking) for(int p=0;p<count;p++)
                        Must(game.Stamp(p,s.Turn.Id,p+5),"last throw draw");
                    game.Tick();
                    if(s.Phase==Phase.Replay && s.Age==0) Check(s);
                }
                var trip=Match.ForNight(seed,heroes,new NightRoutes(19).Next()).WithTurns(true,3);
                s=trip.State;
                for(int i=0;i<8000 && s.Phase!=Phase.Result;i++) {
                    trip.NextNightBeat();
                    if(s.Phase==Phase.Replay) Check(s);
                }
            }
        }
        Must(quick>0 && street>0 && boss>0 && pairs>0 && crew>0 && rivals>0,"last shot coverage");
        Console.WriteLine($"Last flight | quick={quick} street={street} boss={boss} pair={pairs} staff={crew} rival={rivals}");
    }

    static void FirstFlightTiming()
    {
        // Two actual rooms run the same inputs six or eight steps apart. They are
        // independent matches, not two references to a mutable snapshot.
        static void Step(Match match)
        {
            var s=match.State;
            if(s.Picking)
                for(int i=0;i<s.Count;i++)
                    Must(match.Stamp(i,s.Turn.Id,5+i),"late-flight stamp");
            match.Tick();
        }
        for(int gap=6;gap<=8;gap+=2) TestGap(gap);
        void TestGap(int gap)
        {
            int cases=0,found=0,actors=0,ages=0,chains=0,foes=0;
            foreach(var heroes in new[]{new[]{0,1},new[]{0,1,2},new[]{0,1,2,3}}) {
                for(uint seed=11;seed<=14;seed++) {
                    var a=new Match(seed,heroes).WithTurns(true);
                    var b=new Match(seed,heroes).WithTurns(true);
                    for(int i=0;i<gap;i++) Step(b);
                    var before=a.State;
                    var next=b.State;
                    for(int step=0;step<24000 && next.Phase!=Phase.Result;step++) {
                        Step(a); Step(b);
                        float shown=before.Now+RoomContact.Ahead(before,1.5f,2);
                        float tick=RoomContact.FirstFlight(before,next,shown,gap==6?.15f:.428f);
                        cases++;
                        if(tick==0) continue;
                        var h=next.Latest;
                        var lead=new HitBeat(next,tick);
                        var contact=new HitBeat(next,next.Now);
                        var readout=new TurnReadout(next,lead);
                        Must(tick>=shown && tick<next.Now && !lead.Landed && !lead.Receipt && !lead.Caption &&
                            readout.Receiver< -1 && readout.Actor==h.From && lead.FlightProgress>0,
                            "late flight never rewinds the previous view or exposes the target");
                        Must(lead.Team==before.Team && lead.Enemy==before.Enemy && lead.Charge==before.Charge &&
                            contact.Landed && contact.Hit==h && contact.Team==next.Team && contact.Enemy==next.Enemy &&
                            h.Delta<0 && contact.Age<=1 && before.Turn.Id==next.Turn.Id,
                            "fresh damage keeps both public states");
                        Must(RoomContact.FirstFlight(next,next,tick)==0 &&
                            RoomContact.FirstFlight(before,next,h.At+HitBeat.Flight)==0,
                            "already seen impact cannot relaunch");
                        found++;
                        actors|=1<<next.Count;
                        ages|=1<<(next.Now-h.At);
                        if(h.Order>0) chains++;
                        if(h.From<0) foes++;
                    }
                }
            }
            Must(found>100 && actors==28 && ages==12 && chains>0 && foes>0,
                "two to four players, both arrival ticks, opponent and chain "+found+"/"+actors+"/"+ages);
            Console.WriteLine($"First flight | {found} of {cases} pairs, {chains} chains, {foes} opponents, 2-4 players, gap={gap}");
        }
        // Same combat clocks, but wrong turn, late state, healing, replay,
        // or mismatched health. None may hold back newer information.
        var old=new Match(19,0,1,2,3).WithTurns(true).State;
        var now=new Match(19,0,1,2,3).WithTurns(true).State;
        old.Phase=now.Phase=Phase.Fight;
        old.Turn.Step=now.Turn.Step=TurnStep.Acting;
        old.Now=30; now.Now=36;
        var hit=new Impact {At=33,From=old.Actor,To=1,Root=old.Roll,Cause=old.Cause,Delta=-2,
            Order=old.Streak,Partner=old.Partner,ChargeBefore=old.Charge};
        now.Hits.Add(hit);
        now.Team=old.Team-2;
        float Lead() => RoomContact.FirstFlight(old,now,33);
        Must(Lead()==34,"short gap");
        old.Turn.Id++;
        Must(Lead()==0,"another turn");
        old.Turn.Id--;
        old.Turn.Online=false;
        Must(Lead()==0,"solo");
        old.Turn.Online=true;
        now.Team++;
        Must(Lead()==0,"other health change");
        now.Team--;
        hit.Delta=2; now.Team=old.Team+2;
        Must(Lead()==0,"heal");
        hit.Delta=-2; now.Team=old.Team-2;
        now.Now++;
        Must(Lead()==0,"old damage");
        now.Now-=3;
        Must(Lead()==0,"real flight available");
        now.Now+=2;
        now.Phase=Phase.Replay;
        Must(Lead()==0,"finish untouched");
        now.Phase=Phase.Fight;
        old.Now=28;
        old.TargetAt=old.PhaseTicks+5;
        float Extended(float age=.423f) => RoomContact.FirstFlight(old,now,31,age);
        Must(Extended()==34 && Extended(.428f)==34 && Extended(.45f)==34,"bridge one known windup");
        Must(Extended(.451f)==0 && Extended(-.05f)==0 && Extended(float.NaN)==0,"stale or reversed clock");
        old.Now--;
        Must(Extended()==0,"over eight steps");
        old.Now++;
        old.Verb=8;
        Must(Extended()==0,"wrong gesture");
        old.Verb=0;
        old.Spotlight=true;
        Must(Extended()==0,"different windup");
        old.Spotlight=false;
        now.Hits.Insert(0,new Impact { At=17, Root=32, Order=2, From=1, To=0, Delta=0 });
        Must(Extended()==0,"do not skip a zero-net event");
        old.Hits.Add(new Impact { At=17, Root=32, Order=2, From=1, To=0, Delta=0 });
        Must(Extended()==34,"the same previous hit is still present");
        old.Hits[0].To=1;
        Must(Extended()==0,"previous event is different");
    }

    static void LinkTiming()
    {
        int contacts=0,change=0,lead=0,weapons=0,groups=0,openings=0,lastSeat=0;
        for(int count=2;count<=4;count++) for(uint seed=11;seed<=18;seed++) {
            var roster=new int[count];
            for(int i=0;i<count;i++) roster[i]=i;
            var match=new Match(seed,roster).WithTurns(true);
            var s=match.State;
            for(int j=0;j<24000 && s.Phase!=Phase.Result;j++) {
                if(s.Picking) for(int i=0;i<count;i++)
                    Must(match.Stamp(i,s.Turn.Id,5+i),"follow-up stamp");
                match.Tick();
                if(s.Phase!=Phase.Fight || s.Latest==null) continue;
                var hit=s.Latest;
                var b=new HitBeat(s,s.Now);
                var read=TurnReadout.Live(s,b);
                var earlier=read.Preceding(s,b,out int cause);
                if(earlier!=null) {
                    bool landing=s.Turn.Step==TurnStep.Landing && s.Turn.At==hit.At &&
                        read.Position==s.Turn.Order.Length-1 && !read.Preparing;
                    Must((earlier.At>=s.Turn.At || landing) && read.Position>=0 && earlier.At<=s.Now-HitBeat.Flight &&
                        (read.Preparing? earlier==hit && cause==s.Cause && s.Streak==earlier.Order+1 :
                            earlier.Root==hit.Root && earlier.Order+1==hit.Order && cause==hit.Cause),
                        "only the previous landed beat of the same turn and chain");
                    if(read.Preparing) lead++;
                }
                if(hit.At!=s.Now || hit.Cause==Technique.Overtime || s.Turn.Position<0) continue;
                if(hit.Order==0) {
                    Must(earlier==null,"a new root needs no extra message");
                    openings++;
                    continue;
                }
                int previous=s.Hits.Count-2;
                Must(previous>=0 && earlier==s.Hits[previous] && read.Receiver== -2 &&
                    read.Actor==hit.From && cause==hit.Cause,"previous action through the incoming arc");
                var contact=new HitBeat(s,s.Now+HitBeat.Flight);
                var landed=TurnReadout.Live(s,contact);
                Must(landed.Preceding(s,contact,out int at)==earlier && at==cause && landed.Hit(hit.To) &&
                    landed.Owner==read.Owner,"one line across contact, no switches or early target");
                var copy=earlier;
                s.Hits[previous]=new Impact { Root=hit.Root+1,Order=copy.Order,At=copy.At };
                Must(landed.Preceding(s,contact,out _)==null,"no link across different rolls");
                s.Hits[previous]=new Impact { Root=hit.Root,Order=copy.Order-1,At=copy.At };
                Must(landed.Preceding(s,contact,out _)==null,"no link over a gap");
                s.Hits[previous]=copy;
                contacts++;
                if(read.Actor!=read.Owner) change++;
                if(hit.Cause==0) weapons++;
                if(s.Turn.Step==TurnStep.Landing) lastSeat++;
                groups|=1<<count;
            }
        }
        Must(lead>0 && lastSeat>0 && contacts>50 && openings>contacts && change>0 && weapons>0 && groups==28,
            "see different actors, counterattacks, windup and contact at each room size");
        Console.WriteLine($"Linked hits | contacts={contacts} changed={change} counters={weapons} lastSeat={lastSeat} windupTicks={lead} roots={openings}");
    }

    static void RoomImpactTiming()
    {
        var s=new Match(9,0,1,2,3).WithTurns(true).State;
        s.Phase=Phase.Fight;
        s.Turn.Step=TurnStep.Acting;
        s.Team=72;
        var h=new Impact {From=0,To=1,Delta=-2,At=24,Root=2};
        float landing=h.At+HitBeat.Flight;
        var empty=new RoomContact();
        Must(empty.Delay(s,landing+2,2)==0,"no empty room pose");
        s.Hits.Add(h);
        foreach(int damage in new[]{2,4}) {
            h.Delta=-damage;
            foreach(float rate in new[]{1f,1.5f,2f})
            foreach(float first in new[]{0f,.25f,.5f,1.25f,2f,2.25f,2.5f,3f,3.375f,3.5f,4f,4.25f,4.5f,4.75f,5f,5.25f}) {
                bool hold=first>=.5f && first<=(rate==1?2.25f:rate==1.5f?3.375f:5f);
                var clock=new RoomContact();
                Must(clock.Delay(s,landing-.25f,rate)==0,"flight unchanged");
                float previous=-1,pose=-1;
                for(float age=first;age<=9;age+=.0625f) {
                    float now=landing+age;
                    var raw=new HitBeat(s,now);
                    float delay=clock.Delay(s,now,rate);
                    var shown=new HitBeat(s,now,delay);
                    Must(raw.Age==shown.Age && raw.VisibleCount==shown.VisibleCount &&
                        raw.Team==shown.Team && raw.Enemy==shown.Enemy && raw.Charge==shown.Charge &&
                        raw.Landed==shown.Landed && raw.Receipt==shown.Receipt && raw.Caption==shown.Caption,
                        "contact timing keeps the same public result");
                    Must(delay>=0 && delay<=4 && shown.ContactAge>=previous && shown.PoseTick(now)>=pose,
                        "contact and actor pose advance without rewinding");
                    if(age>first) Must(shown.ContactAge-previous<=3*.0625f,"bounded pose catch-up");
                    previous=shown.ContactAge;
                    pose=shown.PoseTick(now);
                    if(age==first && hold) {
                        Must(shown.Motion==0 && shown.ContactPush==1 && shown.Knock==0 && pose==landing,
                            "first frame makes contact "+first+" at "+rate);
                        if(first<=4) Must(shown.Shock==1 && shown.Kick==1,"full impulse on a timely hit");
                        else Must(shown.ContactAge==first-4 && shown.Shock>.79f,"late pose stays within four ticks");
                    }
                    if(!hold || age>=RoomContact.CatchUp)
                        Must(delay==0 && raw.Motion==shown.Motion && raw.PoseTick(now)==pose,"no stale hit");
                }
            }
        }

        var room=new RoomContact();
        Must(room.Delay(s,landing+1,2)==1,"hold first room contact");
        h=new Impact {From=0,To=1,Delta=-2,At=24,Root=2};
        s.Hits[0]=h;
        Must(room.Delay(s,landing+2,2)==1,"replacement snapshot keeps first contact");
        h.At+=12;
        landing+=12;
        Must(room.Delay(s,landing+2,2)==2,"next timestamp in a bounded history");
        s.Turn.Step=TurnStep.Picking;
        Must(room.Delay(s,landing+2,2)==0,"never replay during a pick");
        s.Turn.Step=TurnStep.Acting;
        s.Phase=Phase.Replay;
        Must(room.Delay(s,landing+2,2)==0,"leave the winning blow alone");
        s.Phase=Phase.Fight;
        h.Delta=1;
        Must(room.Delay(s,landing+2,2)==0,"no extra delay for heals");
        h.Delta=0;
        Must(room.Delay(s,landing+2,2)==0,"no extra delay for a miss");
        h.Delta=-2;
        h.Cause=Technique.Overtime;
        Must(room.Delay(s,landing+2,2)==0,"no overtime replay");
        h.Cause=default;
        s.Turn.Online=false;
        Must(room.Delay(s,landing+2,2)==0,"solo unchanged");
    }

    static void LateRoomLandings()
    {
        int saved=0,ignored=0;
        var s=new Match(9,0,1,2,3).WithTurns(true).State;
        s.Phase=Phase.Fight;
        s.Turn.Step=TurnStep.Acting;
        s.Team=72;
        Impact Hit(int to=1,int delta=-2) => new Impact {From=0,To=to,Delta=delta,At=24,Root=2,Verb=6};
        s.Hits.Add(Hit());
        float touch=24+HitBeat.Flight;
        for(int offset=-2;offset<=8;offset++) {
            s.Now=(int)touch+offset;
            Must(RoomContact.AlreadyLanded(s)==(offset>0?24:-1),"return keeps future flight and current impact");
        }
        s.Phase=Phase.Replay;
        Must(RoomContact.AlreadyLanded(s)<0 && RoomContact.AlreadyLanded(null)<0,"independent replay audio");
        s.Phase=Phase.Fight;
        // Even when the entire first contact frame is lost, the previous
        // render must show the same projectile. Packets are separate objects.
        foreach(int power in new[]{2,8})
        foreach(float speed in new[]{1,1.5f,2})
        foreach(int next in new[]{-1,23,24,25})
        for(int f=1;f<=20;f++) {
            s.Hits[0]=Hit(1,-power);
            var clock=new RoomContact();
            Must(clock.Delay(s,touch-1,speed,23)==0,"always show a fresh flight");
            s.Hits[0]=Hit(1,-power);
            float first=5+f/16f;
            bool restore=first<=6 && speed==2 && next==24;
            float last=-1,pose=-1;
            for(float age=first;age<=9;age+=1f/16) {
                float tick=touch+age,delay=clock.Delay(s,tick,speed,next);
                var raw=new HitBeat(s,tick);
                var shown=new HitBeat(s,tick,delay);
                Must(shown.VisibleCount==raw.VisibleCount && shown.Age==raw.Age &&
                    shown.Team==raw.Team && shown.Enemy==raw.Enemy && shown.Charge==raw.Charge &&
                    shown.Receipt==raw.Receipt && shown.Caption==raw.Caption,"only the late pose moves");
                Must(shown.ContactAge>=last && (last<0 || shown.ContactAge-last<=3.501f/16) &&
                    shown.PoseTick(tick)>=pose,"bounded late release");
                last=shown.ContactAge;
                pose=shown.PoseTick(tick);
                Must(shown.LateContact==(restore && age==first),"only one extra impact cue");
                if(restore && age==first) Must(shown.Motion==0 && shown.ContactPush==1 &&
                    pose==touch && shown.Knock==0,"first landing after a visible flight");
                if(!restore || age>=RoomContact.CatchUp) Must(delay==0,"no hold after deadline");
            }
            if(restore) saved++; else ignored++;
        }
        void Rejected(Impact other,bool newStage=false) {
            var clock=new RoomContact();
            s.Hits[0]=Hit();
            clock.Delay(s,touch-1,2,8);
            s.Hits[0]=other;
            if(newStage) s.Stage++;
            Must(clock.Delay(s,touch+6,2,9)==0,"do not attach a different contact");
            if(newStage) s.Stage--;
        }
        Rejected(Hit(2));
        Rejected(Hit(1,-3));
        Rejected(Hit(),true);
        Must(new RoomContact().Delay(s,touch+6,2,9)==0,"a late first packet has no observed windup");
        Must(saved==32 && ignored==448,"at most one tick of extra room tolerance");
        Console.WriteLine($"Late contacts | {saved} kept, {ignored} unchanged, skipped draws and reconnect silent");
    }

    static void FastContactTiming()
    {
        var s=new Match(77,0,1,2,3).WithTurns(false).State;
        s.Phase=Phase.Fight;
        s.Turn.Step=TurnStep.Acting;
        var h=new Impact { From=0,To=1,At=24,Root=2 };
        s.Hits.Add(h);
        s.Team=76;
        const int offsets=120;
        int samples=0,missed=0;
        float start=h.At+HitBeat.Flight;
        // Sweep every phase of a render frame. At 30 Hz, 2x used to hide
        // an entire ordinary contact in 30 of the 120 timing offsets.
        foreach(int fps in new[]{24,30,60,120})
        foreach(float speed in new[]{1,1.5f,2})
        foreach(int damage in new[]{2,4}) {
            h.Delta=-damage;
            float dt=Frame.Rate*speed/fps;
            int rawMiss=0,held=0;
            for(int step=0;step<offsets;step++) {
                float first=(step+.5f)*dt/offsets;
                var motion=new ContactPace();
                Must(motion.Delay(s,start-.1f,speed)==0,"no pose before impact");
                bool rawHeld=false,seen=false;
                float prior=-1,pose=-1;
                for(float age=first;age<10;age+=dt) {
                    float time=start+age;
                    var raw=new HitBeat(s,time);
                    float pause=motion.Delay(s,time,speed);
                    var view=new HitBeat(s,time,pause);
                    Must(view.Age==raw.Age && view.Receipt==raw.Receipt && view.Team==raw.Team &&
                        view.Enemy==raw.Enemy && view.Charge==raw.Charge && view.VisibleCount==raw.VisibleCount &&
                        view.Landed==raw.Landed && view.Caption==raw.Caption,"pace leaves the outcome clock alone");
                    Must(view.ContactAge>=prior && view.PoseTick(time)>=pose &&
                        pause>=0 && pause<=1.8f,"monotone quick recoil");
                    if(age>=8 || speed==1) Must(pause==0,"no remaining hold or change to normal speed");
                    prior=view.ContactAge; pose=view.PoseTick(time);
                    if(raw.ContactAge<raw.Freeze) rawHeld=true;
                    if(view.ContactAge<view.Freeze) { held++; seen=true; }
                }
                Must(seen,"visible ordinary and heavy pose at every render offset");
                if(!rawHeld) rawMiss++;
                samples++;
            }
            double meanMs=1000.0*held/(offsets*fps);
            Must(Math.Abs(meanMs-(damage==2?50:90))<.2,"constant average contact exposure");
            if(speed==2 && damage==2 && fps==30) Must(rawMiss==30,"reproduce skipped ordinary hits");
            missed+=rawMiss;
        }
        var pace=new ContactPace();
        h.Delta=-2;
        Must(pace.Delay(s,start+1,2)==.5f && pace.Delay(s,start+2,1)==1,"speed switch keeps the current contact");
        h.At+=12; start+=12;
        Must(pace.Delay(s,start+1,1)==0 && pace.Delay(s,start+2,2)==0,"new strike takes the selected speed");
        h.At+=12; start+=12;
        Must(pace.Delay(s,start+3,2)==0,"late report does not replay a pose");
        foreach(int delta in new[]{0,2}) {
            h.Delta=delta;
            Must(new ContactPace().Delay(s,start+1,2)==0,"no delay on block or recovery");
        }
        h.Delta=-2;
        s.Turn.Online=true;
        foreach(float speed in new[]{1.5f,2})
        foreach(float first in new[]{.125f,.625f,1.5f,2.25f,3,4.25f,5}) {
            var reports=new RoomContact();
            var quick=new ContactPace();
            float previous=-1;
            for(float age=first;age<=9;age+=.0625f) {
                float time=start+age;
                float delay=Math.Max(reports.Delay(s,time,speed),quick.Delay(s,time,speed));
                var view=new HitBeat(s,time,delay);
                Must(view.ContactAge>=previous && delay<=4 && (age<8 || delay==0),"room and speed holds never stack");
                previous=view.ContactAge;
            }
        }
        s.Phase=Phase.Replay;
        Must(new ContactPace().Delay(s,start+1,2)==0,"leave the final replay alone");
        Console.WriteLine("Paced contact | "+samples+" render offsets, skipped "+missed+" -> 0, holds 50/90 ms");
    }

    static void RecoilTiming()
    {
        var s=new Match(11,0,1,2,3).WithTurns(true).State;
        s.Phase=Phase.Fight;
        s.Turn.Step=TurnStep.Acting;
        var h=new Impact {From=0,To=1,Delta=-6,At=450,Root=3};
        s.Hits.Add(h);
        // Compare every visible snapshot against an independent clock that
        // actually skips the odd slowdown steps, including its last one.
        int cases=0;
        foreach(int interval in new[]{10,11,12,13,15,18,32})
        for(int offset=0;offset<=23;offset++) {
            s.SlowAt=h.At-offset;
            bool Paused(int tick) => tick-s.SlowAt<22 && ((tick-s.SlowAt)&1)!=0;
            int next=h.At;
            for(int steps=0;steps<interval;) if(!Paused(++next)) steps++;
            s.PhaseTicks=37;
            s.TargetAt=s.PhaseTicks+interval;
            for(s.Now=h.At;s.Now<next;s.Now++) {
                var hit=new HitBeat(s,next);
                Must(hit.QuickReturn==(next-h.At<12) && hit.RecoilLift==0 && hit.Knock==0 &&
                    hit.Settle==0 && hit.Thrust==0,"settle before a new launch");
                if(!Paused(s.Now+1)) s.PhaseTicks++;
                cases++;
            }
        }
        s.SlowAt=-999;
        s.Now=h.At;
        foreach(int interval in new[]{10,11,12,15}) {
            s.PhaseTicks=44;
            s.TargetAt=44+interval;
            foreach(float delay in new[]{0f,1f,2.25f,4f}) {
                var clock=new RoomContact();
                float end=interval-HitBeat.Flight;
                float previous=1;
                for(float t=delay;t<=end;t+=.0625f) {
                    float now=s.Now+HitBeat.Flight+t;
                    var b=new HitBeat(s,now,clock.Delay(s,now,2));
                    if(b.Motion>=2.25f) {
                        Must(b.Knock<=previous && b.Knock>=0,"braking never moves backward");
                        previous=b.Knock;
                    }
                    Must(b.Settle>=0 && b.Settle<=1 && (b.Settle==0 || b.RecoilLift==0),"feet down before brake");
                    if(t==end) Must(b.Knock==0 && b.Settle==0,"catch up at 2x");
                    cases++;
                }
            }
            var peak=new HitBeat(s,h.At+HitBeat.Flight+1.8f+2.25f);
            Must(peak.Knock>.9999f && peak.RecoilLift>.99f && peak.Freeze==1.8f,"same impulse");
        }
        s.TargetAt=54;
        s.Turn.Step=TurnStep.Picking;
        Must(!new HitBeat(s,s.Now+6).QuickReturn,"no pending action at a pick");
        s.Turn.Step=TurnStep.Acting;
        s.Phase=Phase.Replay;
        Must(!new HitBeat(s,s.Now+6).QuickReturn,"regular finisher and replay");
        s.Phase=Phase.Fight;
        h.Delta=-2;
        Must(!new HitBeat(s,s.Now+6).QuickReturn,"regular light recoil");
        Console.WriteLine("Short recoil checks | "+cases+" samples");
    }

    static void CheckMeterTiming()
    {
        int samples=0,kinds=0;
        foreach(uint seed in new uint[]{1,3,5}) {
            var p=new PracticeRound(seed,0,new NightRoutes(seed+2217).Next(),31,true,(int)(seed%6));
            var s=p.State;
            int limit=50000;
            while(s.Phase!=Phase.Result && --limit>0) {
                if(s.Picking) p.Stamp(s.Turn.Id,5+s.Turn.Number%4);
                int team=s.Team,foe=s.Enemy;
                p.Tick();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || s.Phase!=Phase.Fight || s.Between) continue;
                var flight=new HitBeat(s,s.Now+1);
                var hit=new HitBeat(s,s.Now+2);
                int net=s.Team-team;
                Must(flight.Team==team && flight.MeterChange(s,false)==0 && flight.MeterChange(s,true)==0 &&
                    flight.MeterTrail(net)==0,"meter only moves on contact");
                Must(hit.Team==s.Team && hit.MeterChange(s,false)==net && hit.MeterTrail(net)==(net==0?0:1),
                    "team bar includes advance recovery and band");
                if(s.Night.Boss)
                    Must(flight.Enemy==foe && hit.Enemy==s.Enemy && hit.MeterChange(s,true)==s.Enemy-foe,"boss bar");
                samples++;
                if(net!=(h.To<0?0:h.Delta))
                    kinds|=1<<(h.Aid>0?net==0?0:net<0?1:2:net<0?3:4);
            }
            Must(limit>0,"meter run complete");
        }
        Must(kinds==31,"advance recovery, cancellation and both armband results");
        Console.WriteLine("Health trail | "+samples+" impacts, all 5 combined effects");
    }

    static void RecapTiming()
    {
        var s=new Match(9,0,1,2,3).State;
        s.Phase=Phase.Replay;
        s.Since=420;
        s.Hits.Add(new Impact { Root=7, At=15 });
        int checks=0;
        for(int n=1;n<=12;n++) {
            s.Hits.Add(new Impact { Root=8, Order=n-1, At=24+n*12 });
            foreach(float duration in new[]{Frame.ReplayTicks-HitBeat.LiveFinish,
                (n==1?2.3f:1.35f*n)*Frame.Rate, n==1?50f:32f*n}) {
                float origin=s.Since+HitBeat.LiveFinish;
                HitBeat At(float elapsed) => new HitBeat(s,origin+elapsed*(Frame.ReplayTicks-HitBeat.LiveFinish)/duration);
                Must(At(-1).UntilRecapHit(s.Hits.Count,duration)==0,"no cue during live finish");
                int seen=0;
                for(float time=0;time<duration;time+=.25f) {
                    var b=At(time);
                    float wait=b.UntilRecapHit(s.Hits.Count,duration);
                    if(b.Landed) {
                        Must(wait==0,"no replay windup after contact");
                        continue;
                    }
                    var before=At(time+wait-.01f);
                    var after=At(time+wait+.01f);
                    Must(wait>0 && b.Start==1 && before.Index==b.Index && after.Index==b.Index &&
                        !before.Landed && after.Landed,"replay lead follows chain length and clock");
                    seen|=1<<(b.Index-1);
                    checks++;
                }
                Must(seen==(1<<n)-1,"every replay link covered");
            }
        }
        Console.WriteLine($"Replay clock | {checks} windup frames, 1-12 hits, finish, solo and screening");
    }

    static void HitTiming()
    {
        RecapTiming();
        RoomFlightTiming();
        FirstFlightTiming();
        LastFlightTiming();
        LinkTiming();
        RoomImpactTiming();
        LateRoomLandings();
        FastContactTiming();
        RecoilTiming();
        CheckMeterTiming();
        var s=new Match(9,0,1,2,3).State;
        s.Phase=Phase.Fight;
        s.Team=78;
        var h=new Impact {From=0,To=1,Delta=-2,At=24,Root=2};
        s.Hits.Add(h);
        var launch=new HitBeat(s,24);
        var contact=new HitBeat(s,26);
        Must(launch.Team==80 && !launch.Landed && launch.Thrust==0 && !launch.Receipt && !launch.Burst,"windup");
        Must(contact.Receipt && !contact.Burst && contact.HealingTrail==0,"ordinary damage feedback");
        Must(contact.Team==78 && contact.Landed && !contact.Heavy && contact.Freeze==1,"normal contact");
        Must(contact.Knock==0 && new HitBeat(s,27).Knock==0 && new HitBeat(s,28).Knock>0,"held contact");
        var rest=new HitBeat(s,40);
        Must(rest.Shock==0 && rest.Knock==0 && rest.Thrust==0 && rest.BarTrail==0 && !rest.Receipt,"settle");
        // A moving platform must not slide the contact out from under an
        // attack. At 20 Hz both light and heavy contact keep the same point.
        foreach(int amount in new[]{1,2,4,8,16,99}) {
            h.Delta=-amount;
            float before=0;
            for(int frame=0;frame<=260;frame++) {
                float elapsed=frame*.05f-2;
                var beat=new HitBeat(s,26+elapsed);
                float pose=beat.PoseTick(26+elapsed);
                Must(pose+.0001f>=before && pose<=26+elapsed+.0001f,"monotone attack clock");
                before=pose;
                if(elapsed>=0 && elapsed<=beat.Freeze) Must(Math.Abs(26-pose)<.001f &&
                    beat.Knock==0 && beat.RecoilLift==0 && beat.ContactPush==1,"contact pin");
                Must(beat.Knock>=0 && beat.Knock<=1 && beat.RecoilLift>=0 && beat.RecoilLift<=1 &&
                    beat.Settle>=0 && beat.Settle<=1 && Math.Abs(beat.Kick)<=1.001f,"bounded recoil");
                if(elapsed<0) Must(beat.ContactPush==0 && beat.Kick==0,"quiet approach");
                if(beat.Motion>beat.Footfall) Must(beat.RecoilLift==0,"no floating feet");
                if(elapsed>=11) Must(pose==26+elapsed && beat.Settle==0 && beat.Knock==0 && beat.Kick==0,"rest");
            }
            var load=new HitBeat(s,25);
            Must(load.FlightProgress>.25f && load.FlightProgress<.4f && new HitBeat(s,26).FlightProgress==1,"accelerate into contact");
        }
        h.Delta=-4;
        s.Team=76;
        Must(new HitBeat(s,26).Freeze==1.8f,"heavy hold");
        h.Delta=2;
        s.Team=78;
        var heal=new HitBeat(s,26);
        Must(heal.Freeze==0 && heal.Shock==0 && heal.BarTrail==0 && heal.Team==78 && heal.PoseTick(28)==28 && heal.Kick==0 && heal.Settle==0,"heal without hit");
        Must(heal.HealingTrail==1 && !heal.Burst && heal.Receipt && new HitBeat(s,25).HealingTrail==0 &&
            new HitBeat(s,34).HealingTrail==0,"healing appears only on contact");
        h.Delta=0;
        Must(!new HitBeat(s,26).Receipt && new HitBeat(s,26).HealingTrail==0,"full HP gets no added health");
        h.Delta=2;
        s.Phase=Phase.Replay;
        s.Hits.Add(new Impact {From=1,To=-1,Delta=-3,At=34,Root=2,Order=1});
        s.Hits.Add(new Impact {From=2,To=3,Delta=-4,At=44,Root=2,Order=2});
        s.Hits.Add(new Impact {From=3,To=-1,Delta=-1,At=54,Root=2,Order=3});
        s.Since=54;
        s.Enemy=0;
        s.Team=74;
        var finish=new HitBeat(s,56);
        Must(finish.Finisher && finish.Heavy && finish.Freeze==2.4f && !finish.Recap && finish.Enemy==0,"show winning blow first");
        Must(finish.Burst && !new HitBeat(s,55).Burst,"decisive blow never exposed ahead of contact");
        Must(finish.Thrown && finish.Air==0 && finish.Slide==0 && finish.Slam==0,"contact before lift");
        float launchTick=56+finish.Freeze;
        float floor=launchTick+HitBeat.ToFloor;
        var apex=new HitBeat(s,launchTick+HitBeat.ToFloor*.5f);
        var ground=new HitBeat(s,floor+.001f);
        var hop=new HitBeat(s,floor+.5f*HitBeat.ToFloor*HitBeat.Restitution);
        Must(apex.Air>.999f && apex.Slam==0 && ground.Air<.001f && ground.Slam>.999f,"first landing");
        Must(Math.Abs(hop.Air-HitBeat.Restitution*HitBeat.Restitution)<.001f,"rebound height");
        float previous=0;
        for(int n=0;n<120;n++) {
            var f=new HitBeat(s,56+n*.1f);
            Must(f.Thrown && f.Air>=0 && f.Air<=1 && f.Slide>=previous && f.Slide<=1,"forward flight path");
            previous=f.Slide;
        }
        Must(previous>.999f && new HitBeat(s,67.99f).Air==0 && !contact.Thrown && !heal.Thrown,"grounded before recap");
        for(int index=0;index<4;index++) {
            float t=s.Since+HitBeat.LiveFinish+HitBeat.Inspect(index,4)*(Frame.ReplayTicks-HitBeat.LiveFinish);
            var paused=new HitBeat(s,t);
            Must(paused.Index==index && paused.Recap && paused.Receipt && Math.Abs(paused.Age-4)<.001f,"inspect each contact");
            Must(paused.Burst==(index>=2),"strong chain focus");
        }
        int shown=0;
        for(float t=68;t<122;t+=.25f) {
            var replay=new HitBeat(s,t);
            Must(replay.Recap && replay.Index>=0 && replay.Index<4,"valid replay");
            if(!replay.Landed) continue;
            shown|=1<<replay.Index;
            Must(replay.Team==(replay.Index<2?78:74) && replay.Enemy==(replay.Index==0?4:replay.Index==3?0:1),"replay gauges");
        }
        Must(shown==15 && s.Team==74 && s.Enemy==0 && s.Hits.Count==4,"recap is read only");
        Console.WriteLine("Hit timing passed | travel, normal, heavy, healing, finisher, 4-link replay and recovery");
    }

    static void FriendStrip()
    {
        var s=new Match(4,0,1,2,3).State;
        var empty=new HitBeat(s,0);
        Must(empty.VisibleCount==0 && empty.LatestBy(s,0)==null,"no speculative opening results");
        s.Phase=Phase.Fight;
        var duet=new Impact {At=7,From=0,Partner=3,To=2,Delta=-6,Cause=Technique.Duet};
        var second=new Impact {At=16,From=3,To=-1,Delta=0};
        s.Hits.Add(duet);
        var before=new HitBeat(s,8.99f);
        Must(before.VisibleCount==0 && before.LatestBy(s,0)==null && before.LatestBy(s,3)==null,"pending duet hidden");
        s.Hits.Add(second);
        var pending=new HitBeat(s,17.9f);
        Must(pending.VisibleCount==1 && pending.LatestBy(s,0)==duet && pending.LatestBy(s,3)==duet &&
            pending.LatestBy(s,2)==null,"one pair result, no early overwrite");
        var next=new HitBeat(s,18);
        Must(next.VisibleCount==2 && next.LatestBy(s,3)==second && next.LatestBy(s,0)==duet,
            "show capped heal, keep other player's result");
        for(int i=0;i<10;i++) s.Hits.Add(new Impact {At=24+8*i,From=-1,To=i%4,Delta=-1});
        var previous=new HitBeat(s,s.Latest.At);
        Must(previous.VisibleCount==11 && previous.LatestBy(s,0)==duet,"oldest public hit survives windup");
        var advanced=new HitBeat(s,s.Latest.At+2);
        Must(advanced.LatestBy(s,0)==null && advanced.LatestBy(s,3)==second,"bounded public history");
        s.Hits.RemoveAt(0);
        s.Hits.Add(new Impact {At=110,From=0,To=-1,Delta=2});
        var resync=new HitBeat(s,110);
        Must(resync.LatestBy(s,0)==null && resync.LatestBy(s,3)==second,"same result after queue shifts");
        s.Hits.Clear();
        Must(new HitBeat(s,120).VisibleCount==0,"no actions from previous stage");
    }

    static void CourtMovement()
    {
        // Hold the same movement key with all players. No hand-picked destinations.
        int minX=1600,maxX=0,minY=900,maxY=0,back=0,front=0,crossed=0,steps=0,stuck=0;
        for(uint seed=1;seed<=80;seed++) {
            var game=new Match(seed,0,1,2,3);
            var s=game.State;
            while(s.Phase!=Phase.Result) {
                game.Tick();
                if(s.Phase!=Phase.Fight || s.Age%7!=0) continue;
                for(int seat=0;seat<s.Count;seat++) {
                    var p=s.Players[seat];
                    int x=p.X,y=p.Y;
                    if(!game.Press(seat,1)) continue;
                    Must(p.StartX==x && p.StartY==y,"continuous step");
                    Must(Ring.Contains(p.X,p.Y,s.Stage),"outside the ropes");
                    int dx=p.X-x,dy=p.Y-y;
                    Must(dx*dx+dy*dy<=205*205,"step length");
                    if(dx==0 && dy==0) stuck++;
                    steps++;
                    foreach(var other in s.Players) if(other!=p) {
                        int sx=other.X-p.X,sy=other.Y-p.Y;
                        Must(sx*sx+sy*sy>=148*148,"readable landing positions");
                    }
                    minX=Math.Min(minX,p.X);
                    maxX=Math.Max(maxX,p.X);
                    minY=Math.Min(minY,p.Y);
                    maxY=Math.Max(maxY,p.Y);
                    if((x<Ring.Center)!=(p.X<Ring.Center)) {
                        crossed|=1<<seat;
                        if(p.Y<400) back|=1<<s.Stage;
                        if(p.Y>600) front|=1<<s.Stage;
                    }
                }
            }
        }
        Must(crossed==15 && back==7 && front==7,"open lanes around all three rivals");
        Must(maxX-minX>=1300 && maxY-minY>=455 && stuck==0,"open floor even near crowded corners");
        Console.WriteLine($"Ring checks passed | {steps} steps | {stuck} blocked | X {minX}..{maxX} Y {minY}..{maxY} | foreground and rear routes");
    }

    static void ChorusChecks()
    {
        var source=new Match(7,2,0,3,1);
        var s=source.State;
        Must(!source.React(0,1) && Chorus.Read(s,1,0).Count==0,"no cheer before fight");
        while(s.Phase==Phase.Draw) source.Tick();
        int first=s.Now;
        Must(source.React(0,3) && source.React(3,1),"different cheers");
        for(int i=0;i<6;i++) source.Tick();
        Must(source.React(2,3) && source.React(1,1),"two simultaneous pairs");
        var praise=Chorus.Read(s,3,s.Now);
        var laugh=Chorus.Read(s,1,s.Now);
        Must(praise.Members==5 && praise.Count==2 && praise.Started==first+6 && praise.Leader==0,"praise seats");
        Must(laugh.Members==10 && laugh.Count==2 && laugh.Started==first+6 && laugh.Leader==1,"laugh seats");
        Must(Chorus.Read(s,3,first+5.99f).Count==1 && Chorus.Read(s,3,first+27.99f).Count==2 &&
            Chorus.Read(s,3,first+28).Members==4 && Chorus.Read(s,3,first+34).Count==0,"fractional cheer boundaries");
        Must(Chorus.Read(s,0,s.Now).Count==0 && Chorus.Read(s,5,s.Now).Count==0,"no invalid group");
        s.Phase=Phase.Replay;
        Must(Chorus.Read(s,3,s.Now).Count==0,"no live cheers in replay");

        int calls=0,answers=0,hits=0,positions=0,bySeat=0;
        for(uint seed=1;seed<=160;seed++) {
            int human=(int)(seed%4);
            var plain=new PracticeRound(seed,human);
            var chat=new PracticeRound(seed,human);
            var a=plain.State;
            var b=chat.State;
            int due=-1;
            while(a.Phase!=Phase.Result) {
                plain.Tick();
                chat.Tick();
                Must(a.Team==b.Team && a.Enemy==b.Enemy && a.Now==b.Now && a.Phase==b.Phase && a.Actor==b.Actor &&
                    a.TargetAt==b.TargetAt && a.Roll==b.Roll && a.Charge==b.Charge && a.Stage==b.Stage,"cheers preserve draws");
                if(a.Latest!=null && a.Latest.At==a.Now) {
                    var h=a.Latest;
                    var j=b.Latest;
                    Must(j!=null && h.At==j.At && h.From==j.From && h.To==j.To && h.Partner==j.Partner &&
                        h.Cause==j.Cause && h.Delta==j.Delta && h.Order==j.Order,"cheers preserve impacts");
                    hits++;
                }
                for(int i=0;i<a.Count;i++) {
                    var p=a.Players[i];
                    var q=b.Players[i];
                    Must(p.Inputs==q.Inputs && p.MoveAt==q.MoveAt && p.X==q.X && p.Y==q.Y && p.Seals==q.Seals,
                        "cheers preserve companion paths and growth");
                    if(p.MoveAt==a.Now) positions++;
                }
                if(b.Phase!=Phase.Fight) { due=-1; continue; }
                var self=b.Players[human];
                if(b.Age%36==0) {
                    int cue=1+(b.Age/36+human)%4;
                    Must(chat.React(cue) && !chat.React(cue==1?3:1) && self.Cheer==cue,"accept one human cheer");
                    if(cue==1 || cue==3) { calls++; due=b.Now+11; }
                }
                if(b.Now==due) {
                    var group=Chorus.Read(b,self.Cheer,b.Now);
                    if(group.Count>=2) {
                        Must((group.Members&(1<<human))!=0,"answer includes actual user");
                        answers++;
                        bySeat|=1<<human;
                    }
                }
            }
            Must(a.Won==b.Won && a.Prize==b.Prize && a.Star==b.Star,"cheers preserve result");
        }
        Must(calls>1000 && answers*10>=calls*9 && bySeat==15 && positions>1000,"companions join every player");
        Console.WriteLine($"Chorus checks passed | {answers}/{calls} answers | {positions} moves | {hits} matched contacts");
    }

    static void PracticeFriends()
    {
        int moves=0,reactions=0,cues=0,pairs=0;
        for(uint seed=1;seed<=160;seed++) {
            int human=(int)seed%4;
            var plain=new Match(seed,0,1,2,3);
            var solo=new PracticeRound(seed,human);
            var a=plain.State;
            var b=solo.State;
            while(a.Phase!=Phase.Result) {
                plain.Tick();
                solo.Tick();
                Must(a.Team==b.Team && a.Enemy==b.Enemy && a.Phase==b.Phase && a.Roll==b.Roll &&
                    a.Actor==b.Actor && a.TargetAt==b.TargetAt && a.Stage==b.Stage && a.Best==b.Best,"companion timing");
                var h=b.Latest;
                if(h!=null && h.At==b.Now)
                    Must(h.To==a.Latest.To && h.From==a.Latest.From && h.Delta==a.Latest.Delta,"companion impact");
                for(int i=0;i<4;i++) {
                    var p=b.Players[i];
                    if(i==human) {
                        Must(p.Inputs==0 && p.Cheer==0,"never move or talk as the human");
                        continue;
                    }
                    if(p.MoveAt==b.Now) Must(Ring.Contains(p.X,p.Y,b.Stage),"friend in bounds");
                    if(p.Cheer==0 || p.CheerAt!=b.Now) continue;
                    Must(b.Phase==Phase.Fight && h!=null && b.Now-h.At>=HitBeat.Flight && b.Now-h.At<10,"reaction before next hit");
                    if(p.Cheer==2) Must(h.From==i && (h.To<0?h.Delta>0:h.Delta<0),"apology by culprit only");
                    if(p.Cheer==4) Must(h.To==i && h.Delta<0,"protest by victim only");
                    reactions++;
                    cues|=1<<p.Cheer;
                    for(int j=0;j<4;j++) {
                        var other=b.Players[j];
                        if(p.Cheer==2 && other.Cheer==4 && p.CheerAt-other.CheerAt==4) pairs++;
                    }
                }
            }
            Must(a.Prize==b.Prize && a.Star==b.Star && a.Won==b.Won && a.Now==b.Now,"unchanged final result");
            for(int i=0;i<4;i++) {
                moves+=b.Players[i].Inputs;
                Must(Keepsakes.Earned(a,i)==Keepsakes.Earned(b,i),"same stickers");
            }
            int frozen=b.Now;
            solo.Tick();
            Must(b.Now==frozen,"practice stops at results");
        }
        Must(moves>0 && reactions>0 && cues==30 && pairs>0,"active friends and all responses");
        Console.WriteLine($"Practice checks passed | 160 paired runs | {moves} moves, {reactions} reactions, {pairs} exchanges");
    }

    static void QueuedDuet(int[] roster,bool walking)
    {
        // Find a duet directly after an opponent. Both players act just
        // before the preview and neither can have spent the gesture yet.
        for(uint seed=1;seed<=16;seed++) {
            var match=new Match(seed,roster);
            var s=match.State;
            while(s.Phase!=Phase.Result) {
                bool waiting=s.Phase==Phase.Fight && s.Actor<0 && s.PhaseTicks+1==s.TargetAt;
                if(waiting)
                    for(int i=0;i<s.Count;i++) match.Press(i,walking?1:7+i%2);
                match.Tick();
                if(!waiting || s.Phase!=Phase.Fight || s.Cause!=Technique.Duet) continue;
                int partner=s.Partner;
                int assist=walking?0:7+partner%2;
                Must(s.Verb==(walking?1:7+s.Actor%2) && s.PartnerVerb==assist,"both queued gestures start the duet");
                do { match.Tick(); } while(s.Phase==Phase.Fight && s.Cause==Technique.Duet);
                Must(s.Latest.PartnerVerb==assist,"queued assist survives contact");
                while(s.Phase==Phase.Fight) {
                    if(s.Actor==partner && Technique.IsBasic(s.Cause)) {
                        Must(s.Verb==(walking?1:0),"assist spends a gesture, never a step");
                        return;
                    }
                    match.Tick();
                }
                break;
            }
        }
        Must(false,"duet followed by the partner's own draw");
    }

    static void PairedGestures()
    {
        for(int count=2;count<=4;count++) {
            int[] roster=new int[count];
            for(int i=0;i<count;i++) roster[i]=i;
            QueuedDuet(roster,false);
            QueuedDuet(roster,true);
            var control=new Match(8,roster);
            var duo=new Match(8,roster);
            var s=duo.State;
            void Advance(int ticks) {
                for(int i=0;i<ticks;i++) { control.Tick(); duo.Tick(); }
            }
            while(s.Cause!=Technique.Duet && s.Phase!=Phase.Result) Advance(1);
            Must(s.Phase==Phase.Fight && s.Actor!=s.Partner,"duet appears");
            int lead=s.Actor,partner=s.Partner;
            Advance(8);
            Must(duo.Press(lead,5) && duo.Press(partner,6),"choose both gestures");
            Advance(7);
            Must(duo.Press(lead,7) && duo.Press(partner,8),"override deliberate gestures");
            Advance(7);
            Must(duo.Press(lead,1) && duo.Press(partner,4),"keep moving");
            Must(s.Verb==7 && s.PartnerVerb==8,"walking never erases the two finishes");
            while(s.Cause==Technique.Duet && s.Phase==Phase.Fight) Advance(1);
            var h=s.Latest;
            Must(h.Cause==Technique.Duet && h.Verb==7 && h.PartnerVerb==8 && h.From==lead && h.Partner==partner,
                "capture the two gestures for playback");
            Must(h.At==control.State.Latest.At && h.Delta==control.State.Latest.Delta && h.To==control.State.Latest.To,
                "gestures never change targets, damage or timing");
            Must(s.Phase!=Phase.Fight || s.PartnerVerb==0,"no stale assist on the next draw");
        }
        Console.WriteLine("Duet gestures passed | both commands survive held movement without changing the roll");
    }

    static void CheckBingo()
    {
        var card=new BingoStamp[9];
        // Check all possible boards, including both diagonals and a simultaneous stamp.
        for(int mask=0;mask<512;mask++) {
            for(int i=0;i<9;i++) card[i].At=(mask&(1<<i))!=0?24:0;
            var before=new BingoView(card,23);
            var onHit=new BingoView(card,24);
            int count=0,complete=0;
            void Check(int a,int b,int c)
            {
                int line=(1<<a)|(1<<b)|(1<<c);
                if((line&mask)==line) { count++; complete|=line; }
            }
            for(int i=0;i<3;i++) { Check(3*i,3*i+1,3*i+2); Check(i,i+3,i+6); }
            Check(0,4,8);
            Check(2,4,6);
            Must(before.Marked==0 && before.Total==0 && onHit.Marked==mask &&
                onHit.Total==count && onHit.NewLines==count && onHit.Complete==complete,"bingo visible on contact");
            for(int i=0;i<9;i++) {
                int saved=card[i].At;
                card[i].At=27;
                Must(count+onHit.Gain(i)==new BingoView(card).Total,"only missing squares can finish a line");
                card[i].At=saved;
            }
        }
        card[4].At=27;
        var last=new BingoView(card);
        Must(last.LastMask==16 && last.NewLines==4 && last.Total==8,"one square closes four lines");
        var s=new Match(73,0,1).State;
        s.Bingo=card;
        for(int i=0;i<9;i++) card[i]=new BingoStamp {Kind=i};
        var heal=new Impact {From=0,To=-1,Delta=0,At=30,Double=true};
        Bingo.Record(s,heal);
        Must(new BingoView(card).Marked==0,"no credit for healing full health");
        heal.At=60;
        heal.Delta=3;
        Bingo.Record(s,heal);
        heal.At=90;
        Bingo.Record(s,heal);
        Must(card[Bingo.Doctor].At==60 && card[Bingo.Double].At==60 &&
            new BingoView(card).LastMask==((1<<Bingo.Doctor)|(1<<Bingo.Double)),"same first incident kept");
        var pair=new Impact {From=-1,To=0,At=100,Delta=-2,Cause=Technique.Drum};
        var echo=new Impact {From=-1,To=1,At=113,Delta=-2,Cause=Technique.Echo,Order=1};
        s.Hits.Add(pair);
        s.Hits.Add(echo);
        Bingo.Record(s,echo);
        Must(card[Bingo.Drums].At==0,"two different drum victims");
        echo.To=0;
        Bingo.Record(s,echo);
        Must(card[Bingo.Drums].At==113,"same drum victim");
        Console.WriteLine("Bingo passed | 512 boards, first witness, two beats and simultaneous lines");
    }

    // Read the announced heal flag before the game advances the queue.
    // A capped heal still came from a healing face on the original die.
    static void CheckContactOdds()
    {
        int columns=0,rules=0,visible=0,capped=0,pairs=0,changed=0;
        for(uint seed=1;seed<=96;seed++) {
            var practice=new PracticeRound(seed,(int)seed%4,turns:true,level:(int)seed%Shift.Count);
            var s=practice.State;
            int remaining=25000;
            while(s.Phase!=Phase.Result && --remaining>0) {
                if(s.Picking) practice.Stamp(s.Turn.Id,5+s.Turn.Number%4);
                bool healing=s.Healing;
                var prior=s.Latest;
                practice.Tick();
                var h=s.Latest;
                if(h==null || h==prior) continue;
                float at=h.At+HitBeat.Flight;
                int Column(float time) => new HitBeat(s,time).ActionColumn(s);
                Must(Column(at-.05f)<0 && Column(at+HitBeat.CaptionTicks)<0,"draw stays inside impact caption");
                int column=Column(at);
                if(s.Phase!=Phase.Fight || h.Order!=0 || h.From<0 ||
                    (h.Cause!=Technique.Basic && h.Cause!=Technique.Duet) ||
                    s.Turn.Kind!=Surprise.Normal || s.Turn.Gilded!=0) {
                    Must(column<0,"no team percentage for a special, enemy, replay or chain");
                    if(s.Turn.Kind!=Surprise.Normal) changed++;
                    continue;
                }
                int expected=healing?(h.To<0?3:2):(h.To<0?0:1);
                Must(column==expected && Column(at+4)==expected,"opening odds column at contact");
                columns|=1<<column;
                rules|=1<<s.Rule;
                visible++;
                if(h.Delta==0) { Must(healing,"zero primary is a capped heal"); capped++; }
                if(h.Partner>=0) pairs++;
            }
            Must(remaining>0,"quick odds sample completed");
        }
        Must(columns==15 && rules==(1<<Roster.Rules.Length)-1 && capped>0 && pairs>0 && changed>0,
             "all quick tables, duets, capped heals and changed draws "+columns+"/"+rules);
        Console.WriteLine($"Draw labels: {visible} contacts, {capped} full health, {pairs} duets, {changed} event contacts skipped");
    }

    static void CheckOpeningOdds()
    {
        using var active=new System.Threading.CancellationTokenSource();
        var aborted=new System.Threading.CancellationToken(canceled:true);
        void ExpectCancel(Action work) {
            try { work(); }
            catch(OperationCanceledException ex) when(ex.CancellationToken==aborted) { return; }
            throw new Exception("A superseded forecast must not return a partial estimate");
        }
        var deal=Match.ForNight(1416u,new[]{0,1,2},new NightRoutes(1432).Next()).WithTurns(true,3).State;
        var night=new Match.NightOdds(deal);
        ExpectCancel(()=>night.Simulate(aborted));
        var sample=night.Simulate(24,4);
        Must(sample.Equals(night.Simulate(active.Token,24,4)) && deal.Age==0 && deal.Hits.Count==0,
            "a fresh expedition returns the same estimate after cancellation");
        var opening=new Match(81,0,1,2).WithTurns(true).State;
        ExpectCancel(()=>new Match.RoundOdds(opening).Simulate(aborted));
        Must(opening.Age==0 && opening.Hits.Count==0,"no partial match published");
        Console.WriteLine("Forecast lifecycle | cancelled quick and expedition, same fresh sample");
        void Reject(Frame frame)
        {
            try { new Match.RoundOdds(frame); }
            catch(ArgumentException) { return; }
            throw new Exception("invalid opening forecast accepted");
        }
        Reject(null);
        Reject(new Frame());
        var invalid=new Match(37,0,1).State;
        invalid.Charge=invalid.Capacity+1;
        Reject(invalid);
        invalid.Charge=0;
        invalid.Team=0;
        Reject(invalid);
        invalid.Team=invalid.MaxTeam;
        invalid.Enemy--;
        Reject(invalid);
        invalid.Enemy=invalid.MaxEnemy;
        invalid.Phase=Phase.Fight;
        Reject(invalid);

        for(int rule=0;rule<Roster.Rules.Length;rule++) {
            var odds=ActionOdds.ForTeam(rule);
            var counts=new int[4];
            for(int face=1;face<=ActionOdds.Faces;face++) {
                int index=odds.Heals(face)?(odds.OwnSide(face)?2:3):(odds.OwnSide(face)?1:0);
                counts[index]++;
            }
            int[] weights={odds.Attack,odds.Misfire,odds.Heal,odds.Gift};
            int[] percent=rule==MarketRule.Knot?new[]{40,40,10,10}:
                rule==MarketRule.Tonic?new[]{50,10,20,20}:new[]{60,20,10,10};
            for(int i=0;i<4;i++) Must(counts[i]==weights[i] && ActionOdds.Percent(counts[i])==percent[i],
                "ten faces for each public rule");
        }
        Must(!MarketRule.Allowed(1,MarketRule.Knot) && !MarketRule.Allowed(2,MarketRule.Tonic),
            "opening variants cannot carry into the next round");
        Must(ActionOdds.SelfHitPercent(0)==50 && ActionOdds.SelfHitPercent(1)==25 &&
            ActionOdds.SelfHitPercent(2)==25,"rival target chances");
        Must(Match.RoundOdds.Estimate(0)=="<0.1%" && Match.RoundOdds.Estimate(Match.RoundOdds.Trials)==">99.9%" &&
            Match.RoundOdds.Estimate(Match.RoundOdds.Trials/2)=="50%" && Match.RoundOdds.Estimate(3599)=="87.9%",
            "show the sample percentage without guaranteed predictions");

        // A published estimate must depend only on the revealed round, not on the
        // hidden ticket, the future stream or the moment at which a client received it.
        var live=new Match(8,0,1,2,3);
        var control=new Match(8,0,1,2,3);
        var published=new Match.RoundOdds.Forecast[3];
        int stages=0;
        while(live.State.Phase!=Phase.Result) {
            var a=live.State;
            var b=control.State;
            if(a.Phase==Phase.Draw && a.Age==0) {
                var forecast=new Match.RoundOdds(a);
                var prediction=forecast.Simulate();
                published[a.Stage]=prediction;
                int wins=prediction.Wins;
                Must(wins>=0 && wins<=Match.RoundOdds.Trials && a.Hits.Count==0 && a.Age==0,"clean opening");
                Must(prediction.Titles>0 && (a.Stage==2?prediction.Titles==wins:prediction.Titles<wins),
                    "title requires winning every remaining match");
                var copy=new Match.RoundOdds(b).Simulate(active.Token);
                Must(copy.Equals(prediction) && prediction.Stage==a.Stage && prediction.Rule==a.Rule,"independent opening samples agree");
                int all=0;
                for(int place=0;place<4;place++) {
                    int count=prediction.FinishCount(place);
                    Must(count>=0 && (place>=a.Stage || count==0),"only possible finishing stages");
                    all+=count;
                }
                Must(all==Match.RoundOdds.Trials && prediction.FinishCount(a.Stage)+wins==all &&
                    prediction.FinishCount(3)==prediction.Titles &&
                    prediction.FinishCount(2)+prediction.Titles==prediction.Finalists,"complete elimination distribution");
                foreach(int rolls in new[]{prediction.Attacks,prediction.Misfires,prediction.Saves,
                    prediction.Gifts,prediction.Duets,prediction.Doubles})
                    Must((uint)rolls<=all,"at most one occurrence per simulated match");
                if(a.Rule!=MarketRule.Payback)
                    Must(prediction.PaidDamage==0 && prediction.PaidHeal==0 && prediction.PaidBoth==0,
                        "later rounds never leak into first-round return counts");
                var source=a.Players[0];
                int held=source.Seals;
                source.Seals=63;
                bool blocked=false;
                try { new Match.RoundOdds(a); } catch(ArgumentException) { blocked=true; }
                source.Seals=held;
                Must(blocked,"a malformed full deck cannot block future draws");
                stages++;
                if(a.Stage==2) {
                    var other=new Match(975,3,2,1,0).State;
                    other.Stage=a.Stage; other.Rule=a.Rule; other.Team=a.Team; other.Charge=a.Charge;
                    other.Enemy=other.MaxEnemy=a.MaxEnemy; other.Now=37;
                    for(int seat=0;seat<a.Count;seat++) {
                        other.Players[seat].Seals=a.Players[seat].Seals;
                        other.Players[seat].LastSeal=a.Players[seat].LastSeal;
                    }
                    var captured=new Match.RoundOdds(other);
                    other.Team=1;
                    Must(captured.CountWins()==wins,"same opening on another client, immutable snapshot");
                    Must(new Match.RoundOdds(other).CountWins()<wins,"carried health matters");
                    other.Team=a.Team;
                    other.Charge=a.Charge==0?a.Capacity:0;
                    Must(new Match.RoundOdds(other).CountWins()!=wins,"carried charge matters");
                    other.Charge=a.Charge;
                    other.Rule=a.Rule==3?4:3;
                    Must(new Match.RoundOdds(other).CountWins()!=wins,"active rule matters");
                    other.Rule=a.Rule;
                    foreach(var player in other.Players) { player.Seals=7; player.LastSeal=2; }
                    Must(new Match.RoundOdds(other).CountWins()!=wins,"existing seal combinations matter");
                }
            }
            live.Tick();
            control.Tick();
            Must(a.Stage==b.Stage && a.Phase==b.Phase && a.Now==b.Now && a.Team==b.Team && a.Enemy==b.Enemy &&
                a.Cause==b.Cause && a.Double==b.Double && a.Charge==b.Charge && a.Latest?.To==b.Latest?.To,
                "forecast cannot consume a live draw");
        }
        Must(stages==3 && live.State.Won==control.State.Won,"all three round previews");
        for(int i=0;i<3;i++) {
            var recovered=RoundStart.Estimate(live.State,i).Simulate();
            Must(recovered.Equals(published[i]),
                "all missed draws reconstructed after the final contact");
        }
        var last=live.State.Starts[2];
        int original=last.Stamps[0];
        last.Stamps[0]=live.State.Starts[0].Stamps[0];
        Must(!RoundStart.Valid(live.State),"repeated opening seal");
        last.Stamps[0]=original;
        last.Team=0;
        Must(!RoundStart.Valid(live.State),"round began with no health");
        Must(RoundStart.Valid(control.State),"history belongs to this run only");
        Console.WriteLine("Opening odds passed | face counts, rival odds, public inputs, detached forecast, live result");
    }

    static void CheckReceipts(Frame s,List<(int stage,Impact h,bool heal)> draws)
    {
        Must(RoundReceipt.Available(s) && RoundReceipt.Valid(s) && RoundReceipt.Read(s,-1,0)==null &&
            RoundReceipt.Read(s,s.Stage+1,0)==null && RoundReceipt.Read(s,0,s.Count)==null,"receipts at results");
        for(int stage=0;stage<=s.Stage;stage++) for(int who=-1;who<s.Count;who++) {
            int[] hits=new int[s.Count+1],heals=new int[s.Count+1],damage=new int[s.Count+1],saved=new int[s.Count+1];
            int total=0,duos=0,assists=0,full=0,doubles=0,miss=0,aid=0;
            foreach(var draw in draws) {
                if(draw.stage!=stage) continue;
                var h=draw.h;
                if(h.Partner>=0 && (who<0 || h.Partner==who)) assists++;
                if(who>=0 && h.From!=who) continue;
                total++;
                if(h.Cause==Technique.Duet) duos++;
                if(h.Double) doubles++;
                int to=h.To<0?s.Count:h.To;
                if(draw.heal) {
                    if(h.To>=0) aid++;
                    heals[to]++;
                    saved[to]+=h.Delta;
                    if(h.Delta==0) full++;
                } else {
                    if(h.To>=0) miss++;
                    hits[to]++;
                    damage[to]-=h.Delta;
                }
            }
            var actual=RoundReceipt.Read(s,stage,who);
            Must(actual.Rolls==total && actual.Misfires==miss && actual.Saves==aid && actual.Duets==duos &&
                actual.Assists==assists && actual.Doubles==doubles && actual.FullHealth==full,"four-way draw receipt");
            for(int i=0;i<=s.Count;i++) Must(actual.Hits[i]==hits[i] && actual.Heals[i]==heals[i] &&
                actual.Damage[i]==damage[i] && actual.Restored[i]==saved[i],"receipt matches every target");
        }
    }

    static void CheckFinish()
    {
        int lengths=0,misses=0,different=0,total=0;
        for(int count=2;count<=4;count++) {
            var cast=new int[count];
            for(int seat=0;seat<count;seat++) cast[seat]=(seat+1)%4;
            for(uint seed=1;seed<=96;seed++) {
                var match=new Match(seed*81203u,cast).WithTurns();
                var s=match.State;
                Must(Moment.Finish(s)==null,"no ending before play");
                int remaining=25000;
                while(s.Phase!=Phase.Result && --remaining>0) {
                    if(s.Picking) for(int i=0;i<count;i++) match.Stamp(i,s.Turn.Id,5+(i+s.Turn.Number)%4);
                    else if(s.Phase==Phase.Fight && s.Now%5==0) match.Press(s.Now%count,1+s.Now%4);
                    match.Tick();
                }
                var scene=Moment.Finish(s);
                Must(remaining>0 && scene!=null && scene.Hits.Count==s.Latest.Order+1 &&
                    scene.Hits[scene.Hits.Count-1]==s.Latest && scene.Team==s.Team && scene.Enemy==s.Enemy &&
                    scene.Feet.Count==2*count*scene.Hits.Count,"same final chain as live replay");
                var view=scene.View(s.Players);
                for(int i=0;i<scene.Hits.Count;i++) {
                    scene.Place(view,i);
                    var h=scene.Hits[i];
                    Must(h.Root==s.Latest.Root && h.Order==i,"no earlier turn in final replay");
                    for(int seat=0;seat<count;seat++)
                        Must(view.Players[seat].X==s.Players[seat].X && view.Players[seat].Y==s.Players[seat].Y &&
                            view.Players[seat]!=s.Players[seat],"independent view at final positions");
                    float t=view.Since+HitBeat.LiveFinish+(Frame.ReplayTicks-HitBeat.LiveFinish)*HitBeat.Inspect(i,scene.Hits.Count);
                    var b=new HitBeat(view,t);
                    Must(b.Hit==h && b.Landed && b.Finisher==(i==scene.Hits.Count-1),"scrub to ending contact");
                }
                var older=scene.Hits[0];
                if(s.Latest.Cause==Technique.Overtime) {
                    int actual=Moment.Verdict(s,s.Latest);
                    Must(older==s.Latest && (actual==Moment.Timeout || BlackTicket.Ends(actual)),
                        "timeout or immediate ticket");
                    Must(Roster.Describe(older,s).StartsWith(Roster.RulingName(actual)) &&
                        Moment.Verdict(s,new Impact {Cause=Technique.Overtime,At=older.At-1,Root=older.Root})==0,
                        "no verdict leaking into another turn");
                }
                if(s.Moments[s.Stage].Headline.At!=s.Latest.At) different++;
                if(s.Latest.Blunder) misses++;
                lengths|=1<<(scene.Hits.Count-1);
                total++;
            }
        }
        Must(lengths==15 && different>0 && misses>0,"finishes include chains, mistakes and different highlights");
        Console.WriteLine($"Final replay: {total} games, {different} distinct, {misses} mistakes, lengths={lengths}");
    }

    static void BanterCues()
    {
        var f=new Match(9,0,1,2,3).WithTurns(true).State;
        f.Phase=Phase.Fight;
        var t=f.Turn;
        t.Step=TurnStep.Acting;
        t.Picks[1]=5;
        var h=new Impact {From=0,To=1,At=20,Root=1,Delta=-2};
        f.Hits.Add(h);
        string Read(int verb,float time=22) {
            h.Verb=t.Picks[0]=verb;
            return TurnBanter.Retort(t,new HitBeat(f,time),out _);
        }
        Must(Read(5,21.99f)==null && Read(5)=="적만 친다며?!" && Read(5,35)==null,"quip on contact only");
        Must(Read(6)==null && Read(7)=="그게 치료야?!" && Read(8)=="왜 우리한테?!","four gestures");
        h.To=0;
        Must(Read(5)=="내가 적이었나?" && Read(6)=="다 피한다며?!","self hit and missed dodge");
        h.To=-1; h.Delta=2;
        Must(Read(7)=="적을 살렸잖아!" && Read(8)=="한 방에 회복!","wrong-side healing");
        h.Delta=-1;
        Must(Read(8)=="딱 1 깎았어!" && Read(5)==null,"one point and normal attack");
        h.From=-1; h.To=1; t.Picks[1]=6;
        Must(TurnBanter.Retort(t,new HitBeat(f,22),out int speaker)=="다 피한다며?!" && speaker==1,"victim's boast");
        t.TimedOut=2;
        Must(Read(5)==null,"no boast on timeout");
        t.Picks[1]=7; h.From=0; t.TimedOut=1;
        Must(Read(5)==null,"no blame for a timed-out attacker");
        t.TimedOut=0; h.Order=1;
        Must(Read(5)==null,"not a counter");
        h.Order=0; t.At=21;
        Must(Read(5)==null,"not another turn");
        t.At=0; h.Delta=0;
        Must(Read(5)==null,"no hit through a shield");
        h.Delta=-2; t.Step=TurnStep.Picking;
        Must(Read(5)==null,"no choices disclosed early");
        t.Step=TurnStep.Acting; t.Expanded=false;
        Must(Read(5)==null,"older rooms stay quiet");
        Console.WriteLine("Banter cues passed | four gestures, actual speaker, impact timing, timeout, chains and legacy rooms");
    }

    public static void Run()
    {
        BanterCues();
        CheckBingo();
        CheckFinish();
        CheckOpeningOdds();
        CheckContactOdds();
        DrawPhotoChecks.Run();
        HitTiming();
        PierLights();
        FriendStrip();
        PairedGestures();
        CourtMovement();
        PracticeFriends();
        ChorusChecks();
        PaybackChecks.Run();
        ChainNoteChecks.Examples();
        int explained=0,filmNotes=0,liveQuips=0,filmQuips=0;
        var linesHeard=new HashSet<string>();
        BadRoster(null);
        BadRoster(new[]{0});
        BadRoster(new[]{0,0});
        BadRoster(new[]{0,4});
        BadRoster(new[]{0,1,2,3,4});
        int seenRules=0,seenTraits=0,longest=0,miracles=0,friendly=0,contacts=0,films=0,frontPages=0,cutKinds=0;
        var openingFaces=new int[Roster.Rules.Length,3,4];
        int receipts=0,fullHealth=0;
        int[] prizes=new int[Roster.Awards.Length];
        int[] stickers=new int[Keepsakes.Count];
        Must(Keepsakes.Earned(null,0)==0 && Keepsakes.Total(1<<Keepsakes.Count)==0,"invalid keepsake data");
        const int runs=1000;
        for(int n=2;n<=4;n++) {
            int wins=0,time=0,inactive=0,doubled=0,backfires=0,heals=0;
            int gotLine=0,fullCard=0,seenBingo=0;
            int firstSeals=0,firstGuests=0;
            int twins=0,twinKinds=0,gifts=0,giftTypes=0;
            int[] actors=new int[n];
            int duets=0,duetMiss=0,duetHeal=0,coinSides=0,drums=0,swaps=0,bites=0,turnarounds=0,openers=0;
            for(uint seed=1;seed<=runs;seed++) {
                for(int i=0;i<n;i++) actors[i]=((int)seed+i)%4;
                var idle=new Match(seed,actors);
                Array.Reverse(actors);
                var frantic=new Match(seed,actors);
                Frame a=idle.State,b=frantic.State;
                var draws=new List<(int stage,Impact h,bool heal)>();
                Must(Bingo.Valid(a) && new BingoView(a.Bingo).Marked==0 && a.Incidents==null &&
                    Bingo.Replay(a,0,out _)==null,"fresh card");
                var dealt=(BingoStamp[])a.Bingo.Clone();
                Must(Keepsakes.Earned(a,0)==0,"no early stickers");
                int[] events=new int[n];
                Must(a.Team==n*20 && a.Enemy==n*7 && a.Phase==Phase.Draw,"start");
                int zones=0;
                foreach(var p in a.Players) zones|=1<<((p.X>800?2:0)+(p.Y>600?0:1));
                Must((zones&5)==5 && (n!=4 || zones==15),"both sides occupied");
                int lastStage=-1,oldHp=a.Team,oldEnemy=0,used=0,root=0;
                int stageRolls=0;
                int charge=0,basics=0;
                bool injured=false,owed=false;
                bool usedTwin=false;
                int nextTwin=-1,nextGift=-1;
                bool spent=false,promisedHeal=false,promisedDouble=false;
                int[] prior=new int[n];
                Impact last=null;
                var trace=new Dictionary<int,(Impact Hit,int HP,int Enemy,int[] Feet,BoothLine Reply)>();
                while(a.Phase!=Phase.Result) {
                    Must(a.Now<3*(Frame.Limit+Frame.IntroTicks+Frame.ReplayTicks+160),"bounded round");
                    Must(a.Phase==b.Phase && a.Team==b.Team && a.Enemy==b.Enemy && a.Stage==b.Stage &&
                        a.Actor==b.Actor && a.TargetAt==b.TargetAt && a.Favorite==b.Favorite && a.Roll==b.Roll &&
                        a.Charge==b.Charge && a.Partner==b.Partner && a.Cause==b.Cause &&
                        a.Cue==b.Cue,"input/timing independence");
                    if(a.Phase==Phase.Fight && a.Cause==Technique.Duet)
                        Must(a.Charge==n+1 && a.Actor>=0 && a.Partner>=0 && a.Actor!=a.Partner,"two friends wind up together");
                    if(lastStage!=a.Stage) {
                        spent=false;
                        stageRolls=0;
                        Must(a.Phase==Phase.Draw && a.Team==oldHp && a.Stage==lastStage+1 && a.Hits.Count==0,"health carry");
                        lastStage=a.Stage;
                        seenRules |= 1<<a.Rule;
                        oldEnemy=n*new[]{7,8,12}[lastStage];
                        Must(a.Enemy==oldEnemy && a.MaxEnemy==a.Enemy,"enemy reset");
                        for(int i=0;i<n;i++) {
                            var player=a.Players[i];
                            int bit=1<<player.LastSeal;
                            Must((prior[i]&bit)==0 && (prior[i]|bit)==player.Seals && player.Seals==b.Players[i].Seals,"seals unique + permanent");
                            prior[i]=player.Seals;
                        }
                    }
                    var h=a.Latest;
                    if(h!=null && h!=last) {
                        Must(a.Receipts==null && b.Receipts==null,"no private counters during a live match");
                        if(ChainNoteChecks.Read(a.Hits,a.Hits.Count-1)) explained++;
                        int observed=RoundReceipt.Flags(h,promisedHeal);
                        if(h.Order!=0 || h.From<0) Must(observed==0,"never forecast seals or rival moves as team draws");
                        if(h.Order==0 && h.From>=0) {
                            Must(h.Cause==Technique.Basic || h.Cause==Technique.Duet,"only team basic actions count");
                            int face=h.To>=0?(promisedHeal?4:2):(promisedHeal?8:1);
                            Must(observed==face+(h.Cause==Technique.Duet?16:0)+(h.Double?32:0),
                                "forecast flags match team action and modifiers");
                            draws.Add((a.Stage,h,promisedHeal));
                            receipts++;
                            if(promisedHeal && h.Delta==0) fullHealth++;
                        }
                        var prev=last;
                        last=h;
                        if(a.Stage==0 && (h.Cause==Technique.Basic || h.Cause==Technique.Duet)) {
                            int group=h.From<0?2:h.Cause==Technique.Duet?1:0;
                            bool own=(h.From<0)==(h.To<0);
                            int outcome=promisedHeal?(own?2:3):(own?1:0);
                            openingFaces[a.Rule,group,outcome]++;
                        }
                        Must(h.Cue==b.Latest.Cue && (h.Cue==SealCue.Guest)==owed,"opening seal only after first damage");
                        if(owed) {
                            int gap=h.At-prev.At;
                            Must(a.Stage==0 && h.Order==1 && h.Root==prev.Root && h.From==prev.To &&
                                 h.Cause==a.Players[h.From].LastSeal && gap>=18 && gap<=29,"opening response owner and timing");
                            firstSeals|=1<<h.Cause;
                            firstGuests++;
                        }
                        owed=!injured && a.Stage==0 && h.To>=0 && h.Delta<0 && a.Team>0;
                        if(owed) {
                            injured=true;
                            Must(a.Actor==h.To && a.Streak==1 && a.Cause==a.Players[h.To].LastSeal &&
                                a.TargetAt-a.PhaseTicks==18,"announce the victim's assigned seal");
                        }
                        Must((a.Cue==SealCue.Guest)==owed,"opening cannot repeat");
                        Must((h.Cue==SealCue.Twin)==(nextTwin>=0),"only the first non-lethal duet triggers twin seals");
                        if(nextTwin>=0) {
                            var lead=a.Hits[a.Hits.Count-1-h.Order];
                            Must(a.Stage==1 && a.Rule==MarketRule.Twin && h.From==nextTwin && h.Order>=1 && h.Order<=2 &&
                                h.Cause==a.Players[nextTwin].LastSeal && h.At-prev.At>=18 && lead.Root==h.Root &&
                                lead.Cause==Technique.Duet,"both new seals fire in duet order");
                            nextTwin=h.Order==1 && a.Phase==Phase.Fight?lead.Partner:-1;
                            twinKinds|=1<<h.Cause;
                            if(h.Order==2) twins++;
                        }
                        if(!usedTwin && a.Rule==MarketRule.Twin && h.Cause==Technique.Duet && a.Phase==Phase.Fight) {
                            usedTwin=true;
                            nextTwin=h.From;
                        }
                        Must((a.Cue==SealCue.Twin)==(nextTwin>=0) && (nextTwin<0 ||
                            a.Actor==nextTwin && a.Cause==a.Players[nextTwin].LastSeal),"next twin seal is announced");
                        Must((h.Cause==Technique.Pouch)==(nextGift>=0),"every surviving pouch duet gets one gift");
                        if(nextGift>=0) {
                            int hp=h.To<0?oldEnemy:oldHp,maximum=h.To<0?a.MaxEnemy:a.MaxTeam;
                            int cap=h.Delta<0?hp:maximum-hp;
                            Must(h.From==nextGift && a.Rule==MarketRule.Pouch && prev.Cause==Technique.Duet &&
                                prev.Root==h.Root && h.At-prev.At>=18 && h.Order==1 && !h.Double && !promisedHeal &&
                                Math.Abs(h.Delta)==Math.Min(cap,Technique.PouchValue),"partner throws a sealed gift");
                            giftTypes|=1<<((h.Delta<0?0:2)+(h.To<0?0:1));
                            gifts++;
                            nextGift=-1;
                        }
                        if(h.Cause==Technique.Duet && a.Rule==MarketRule.Pouch && a.Phase==Phase.Fight) {
                            nextGift=h.Partner;
                            Must(a.Cause==Technique.Pouch && a.Actor==nextGift && !a.Healing && !a.Spotlight &&
                                a.Partner==-1 && a.TargetAt-a.PhaseTicks==18,"neutral pouch countdown");
                        }
                        if(h.Cause==5 && prev?.Cause==Technique.Pouch) {
                            var source=h.From==prev.From?prev:a.Hits[a.Hits.Count-3];
                            Must(source.From==h.From && source.To==h.To && source.To>=0 && source.Delta<0,
                                "apology reaches the friend that actor injured");
                        }
                        var feet=new int[n*2];
                        for(int i=0;i<n;i++) { feet[2*i]=b.Players[i].X; feet[2*i+1]=b.Players[i].Y; }
                        var coming=new HitBeat(b,b.Now+HitBeat.Flight-.01f);
                        var delivered=new HitBeat(b,b.Now+HitBeat.Flight);
                        var reply=BoothLine.Read(b,delivered);
                        Must(BoothLine.Read(b,coming).Text==null && (reply.Text!=null)==b.Latest.Blunder,
                            "quips require an actual landed mistake");
                        if(reply.Text!=null) {
                            Must((reply.Speaker==b.Latest.From || reply.Speaker==b.Latest.To) &&
                                reply.Text.Length>0 && reply.Text.Length<=18,"short line from a participant");
                            linesHeard.Add(reply.Text);
                            liveQuips++;
                        }
                        trace.Add(b.Now,(b.Latest,b.Team,b.Enemy,feet,reply));
                        if(Technique.IsBasic(h.Cause)) { stageRolls++; basics++; }
                        Must(a.BasicCount==basics && h.ChargeBefore==charge && b.Latest.ChargeBefore==charge,"only primary actions spend a turn");
                        Must(h.Partner==b.Latest.Partner && a.Capacity==n+1,"same partner and capacity");
                        if(h.Cause==Technique.Duet) {
                            Must(charge==n+1 && !h.Double && h.Order==0 && h.Focus==1,"full charge and separate ticket");
                            Must(h.From>=0 && h.Partner>=0 && h.Partner<n && h.Partner!=h.From,"two different players");
                            int pair=Duo.Find(a.Players[h.From].Hero,a.Players[h.Partner].Hero);
                            Must((uint)pair<Duo.Count && pair==Duo.Find(a.Players[h.Partner].Hero,a.Players[h.From].Hero)
                                && Duo.Call(pair).Contains(Duo.Name(pair)),"stable duet identity");
                            int cap=h.To<0?a.MaxEnemy-oldEnemy:a.MaxTeam-oldHp;
                            if(h.Delta<0) cap=h.To<0?oldEnemy:oldHp;
                            int unit=h.Delta>=0 && a.Rule==1?2:1;
                            int amount=Math.Abs(h.Delta);
                            Must(amount==Math.Min(4*unit,cap) || amount==Math.Min(6*unit,cap),"duet contribution and clamp");
                            charge=0;
                            duets++;
                            if(h.Blunder) duetMiss++;
                            if(h.Delta>0) duetHeal++;
                        } else {
                            Must(h.Partner==-1,"no stray partner");
                            if(h.Cause==Technique.Basic && h.From>=0) {
                                Must(h.Double || charge<n+1,"next available teammate must spend charge");
                                charge=Math.Min(n+1,charge+(h.Blunder?2:1));
                            }
                        }
                        Must(a.Charge==charge,"only regular team draws charge the meter");
                        if(h.Cause==Technique.Coin) {
                            Must(a.Stage==0 && h.From<0 && h.Delta==-Math.Min(h.To<0?oldEnemy:oldHp,h.To<0?n:n*2),"two coin faces");
                            coinSides|=h.To<0?1:2;
                        }
                        if(h.Cause==Technique.Drum || h.Cause==Technique.Echo)
                            Must(a.Stage==1 && h.From<0 && h.Delta==-Math.Min(h.To<0?oldEnemy:oldHp,n),"drum weight");
                        if(h.Cause==Technique.Bite)
                            Must(a.Stage==2 && h.From<0 && h.Delta==-Math.Min(h.To<0?oldEnemy:oldHp,n+1),"petal cost");
                        if(h.Cause==Technique.Opener) {
                            Must(a.Rule==4 && h.From<0 && !h.Double && h.Order==0,"separate opener"); openers++;
                        }
                        if(h.Cause==Technique.Drum || h.Cause==Technique.Bite) {
                            if(a.Phase==Phase.Fight) Must(a.Cause==(h.Cause==Technique.Drum?Technique.Echo:Technique.Bloom)
                                && a.Streak==1 && a.Roll==h.Root && a.TargetAt-a.PhaseTicks==13,"announce the second beat");
                            else Must(a.Enemy==0 || a.Team==0,"lethal first beat cancels follow-up");
                        }
                        if(h.Cause==Technique.Echo || h.Cause==Technique.Bloom) {
                            Must(h.From<0 && h.Order==1 && prev.Root==h.Root && h.At-prev.At>=13,"linked bonus");
                            if(h.Cause==Technique.Echo) {
                                Must(prev.Cause==Technique.Drum,"drum pair"); drums++;
                                if(prev.To!=h.To) swaps++;
                            } else {
                                Must(prev.Cause==Technique.Bite && (prev.To<0)!=(h.To<0),"opposite side gets the flowers");
                                Must(h.Delta==Math.Min(-prev.Delta,h.To<0?a.MaxEnemy-oldEnemy:a.MaxTeam-oldHp),"transfer exact injury");
                                bites++;
                                if(h.To>=0 && h.Delta>0) turnarounds++;
                            }
                        }
                        Must(h.Double==b.Latest.Double && h.Double==promisedDouble &&
                            (h.Cause==Technique.Pouch || (h.Delta>=0)==promisedHeal),"announced ticket");
                        if(h.Double) {
                            Must(!spent && h.Cause==-1 && h.Order==0 && h.Focus==1 && stageRolls>=3 && stageRolls<=7,"one double per stage");
                            spent=true;
                            doubled++;
                            if(h.Blunder) backfires++;
                            if(promisedHeal) heals++;
                            int max=(h.From<0?4*n:8)*(a.Rule==1 && promisedHeal?2:1);
                            Must(Math.Abs(h.Delta)<=max,"no stacked opener");
                        }
                        if(stageRolls>=7) Must(spent,"ticket was not lost");
                        Must(h.From==b.Latest.From && h.To==b.Latest.To && h.Delta==b.Latest.Delta && h.Cause==b.Latest.Cause,"hit identity");
                        Must(h.Order>=0 && h.Order<=3 && a.Hits.Count<=12,"chain limit");
                        if(h.Root!=root) { root=h.Root; used=0; Must(h.Order==0,"first effect"); }
                        if(h.Cause>=0 && h.Cause<6) {
                            int key=1<<(h.From*6+h.Cause);
                            Must(a.Players[h.From].Has(h.Cause) && (used&key)==0,"only own seal once");
                            used|=key;
                            seenTraits|=1<<h.Cause;
                        }
                        if(h.Cause==6) inactive++;
                        if((Technique.IsBasic(h.Cause) || h.Cause==Technique.Echo) && a.Rule==2 && h.To>=0)
                            Must(h.To==a.Favorite,"popular");
                        var before=new HitBeat(a,h.At+HitBeat.Flight-.05f);
                        var landed=new HitBeat(a,h.At+HitBeat.Flight);
                        Must(!before.Landed && before.Team==oldHp && before.Enemy==oldEnemy,"no early health change");
                        Must(before.Charge==h.ChargeBefore && landed.Charge==a.Charge,"charge changes on contact");
                        Must(landed.Landed && landed.Team==a.Team && landed.Enemy==a.Enemy,"health at contact");
                        Must((landed.Shock>0)==(h.Delta<0) && (landed.Freeze>0)==(h.Delta<0),"impact only on damage");
                        contacts++;
                        if(h.To>=0) oldHp+=h.Delta; else oldEnemy+=h.Delta;
                        if(h.From>=0 && h.To==-1 && h.Delta>0) miracles++;
                        if(h.From>=0 && h.Cause!=6) {
                            if(a.Stage==2 && h.To<0 && h.Delta>0) events[h.From]|=16;
                            if(h.Double && ((h.To>=0 && h.Delta<0) || (h.To<0 && h.Delta>0))) events[h.From]|=32;
                        }
                        if(h.From>=0 && h.To>=0 && h.From!=h.To && h.Delta<0) friendly++;
                        Must(oldHp==a.Team && oldEnemy==a.Enemy,"actual clamped impact");
                        Must(a.Team>=0 && a.Team<=a.MaxTeam && a.Enemy>=0 && a.Enemy<=a.MaxEnemy,"clamp");
                        if(a.Team==0 || a.Enemy==0) Must(a.Phase==Phase.Replay,"immediate stop");
                    }
                    if(a.Phase==Phase.Replay) Must(a.Latest==last && oldHp==a.Team && oldEnemy==a.Enemy,"no replay damage");
                    int seat=a.Now%n;
                    if(a.Phase==Phase.Fight && a.Age%Frame.CheerTicks==0) {
                        Must(frantic.React(seat,1+a.Now%4) && !frantic.React(seat,2),"reactions on separate cooldown");
                        Must(!frantic.React(-1,2) && !frantic.React(seat,5),"reject invalid reaction");
                    }
                    promisedHeal=a.Healing;
                    promisedDouble=a.Double;
                    Must(a.Healing==b.Healing && a.Double==b.Double,"same forecast");
                    if(frantic.Press(seat,1+a.Now%8)) {
                        var moving=b.Players[seat];
                        Must(Ring.Contains(moving.X,moving.Y,b.Stage),"safe arena bounds");
                        int dx=moving.X-moving.StartX,dy=moving.Y-moving.StartY;
                        Must(dx*dx+dy*dy<=210*210,"no teleport");
                        Must(!frantic.Press(seat,5),"shared cooldown");
                    }
                    Must(!idle.Press(-1,1) && !idle.Press(n,2) && !idle.Press(0,99),"reject invalid input");
                    idle.Tick();
                    frantic.Tick();
                }
                Must(!owed && nextTwin<0 && nextGift<0 && a.Cue==SealCue.None,"no interrupted market effects");
                Must(a.Won==b.Won && a.Won==(a.Stage==2 && a.Enemy==0) && (a.Won || a.Team==0),"team result");
                CheckReceipts(a,draws);
                CheckReceipts(b,draws);
                Must(Bingo.Valid(a) && Bingo.Valid(b),"final bingo card");
                var seenFilms=new HashSet<Moment>();
                Must(Bingo.Replay(b,-1,out _)==null && Bingo.Replay(b,Bingo.Count,out _)==null,"outside card");
                for(int i=0;i<dealt.Length;i++) {
                    var stamp=a.Bingo[i];
                    Must(stamp.Kind==dealt[i].Kind && stamp.Equals(b.Bingo[i]),"same card despite gestures and hero order");
                    var clip=Bingo.Replay(b,i,out int at);
                    if(stamp.At==0) {
                        Must(clip==null && at==-1,"empty square has no replay");
                        continue;
                    }
                    seenBingo|=1<<stamp.Kind;
                    var eventHit=trace[stamp.At].Hit;
                    Must(clip!=null && clip.Stage==stamp.Stage && clip.Hits[at]==eventHit,"revisit exact stamp");
                    if(!b.Moments.Contains(clip)) seenFilms.Add(clip);
                    Must(eventHit.From==stamp.From && eventHit.Partner==stamp.Partner &&
                         eventHit.To==stamp.To && eventHit.Delta==stamp.Delta,"stamp belongs to actual impact");
                }
                Must(seenFilms.Count==b.Incidents.Length && seenFilms.Count<=Bingo.Count,"no duplicate or unused incident");
                int lines=new BingoView(a.Bingo).Total;
                if(lines>0) gotLine++;
                if(lines==8) fullCard++;
                int stop=a.Now;
                int procs=0;
                foreach(var p in a.Players) procs+=p.Triggers;
                int expectedProcs=0;
                foreach(var t in trace.Values) if(Technique.IsSeal(t.Hit.Cause)) expectedProcs++;
                Must(procs==expectedProcs,"special moves never inflate seal awards");
                idle.Tick();
                Must(stop==a.Now && !idle.Press(0,1),"frozen result");
                Must(frantic.State.Players[0].Inputs>0,"controls worked");
                Must(Keepsakes.Earned(a,-1)==0 && Keepsakes.Earned(a,n)==0,"invalid seat");
                for(int seat=0;seat<n;seat++) {
                    int got=Keepsakes.Earned(a,seat);
                    Must(got==Keepsakes.Earned(b,seat) && (got&48)==events[seat],"stickers follow real events and seat");
                    Must((got&7)==(a.Won?7:(1<<a.Stage)-1),"cleared arenas only");
                    Must(((got&128)!=0)==(a.Won && a.Team<=a.MaxTeam/10),"narrow win");
                    for(int k=0;k<stickers.Length;k++) if((got&(1<<k))!=0) stickers[k]++;
                }
                int who;
                Must(a.Award(out who).Length>0 && who>=0 && who<n,"real award");
                Must(a.Star==b.Star && a.Prize==b.Prize && b.Moments.Count==b.Stage+1,"reel count and award independence");
                if(a.Prize>=0) {
                    prizes[a.Prize]++;
                    int score=a.Players[who].Stat(a.Prize);
                    Must(score>0 && Array.TrueForAll(a.Players,p=>p.Stat(a.Prize)<=score),"real category leader");
                }
                var scenes=new List<Moment>(b.Moments);
                scenes.AddRange(b.Incidents);
                foreach(var m in scenes) {
                    var view=m.View(b.Players);
                    Must(m.Hits.Count>=1 && m.Hits.Count<=4 && view.Stage==m.Stage,"complete replay");
                    if(!seenFilms.Contains(m)) {
                        Must(m.Headline.At==a.Moments[m.Stage].Headline.At,"one matching highlight per arena");
                        films++;
                    }
                    for(int i=0;i<m.Hits.Count;i++) {
                        var original=trace[m.Hits[i].At];
                        float tick=view.Since+HitBeat.LiveFinish+(Frame.ReplayTicks-HitBeat.LiveFinish)*(i+.44f)/m.Hits.Count;
                        var beat=new HitBeat(view,tick);
                        Must(beat.Recap && beat.Landed && beat.Hit==original.Hit && beat.Index==i &&
                            beat.Team==original.HP && beat.Enemy==original.Enemy,"recorded contact and gauges");
                        var cut=new NewsCut(view,i);
                        if(ChainNoteChecks.Read(view.Hits,i)) filmNotes++;
                        var line=BoothLine.Read(view,beat);
                        Must(line.Speaker==original.Reply.Speaker && line.Text==original.Reply.Text,
                            "a replay keeps the speaker and quip independent of later hits");
                        if(line.Text!=null) filmQuips++;
                        var impact=original.Hit;
                        int pool=impact.To<0?original.Enemy:original.HP;
                        Must(cut.After==pool && cut.Before==pool-impact.Delta && cut.Delta==impact.Delta &&
                            cut.Before>0 && cut.After>=0 && cut.Last==(pool==0),"front page health for selected contact");
                        Must(cut.Number==i+1 && cut.Count==n && cut.Stage==m.Stage && cut.Rule==m.Rule &&
                            cut.Cause==impact.Cause && cut.Stamp==impact.Cue && cut.Double==impact.Double &&
                            cut.Source==(impact.From<0?-1:b.Players[impact.From].Hero) &&
                            cut.Target==(impact.To<0?-1:b.Players[impact.To].Hero) &&
                            cut.Partner==(impact.Partner<0?-1:b.Players[impact.Partner].Hero),"front page anonymous cast");
                        if(cut.Partner>=0) Must(cut.CauseName==Duo.Call(Duo.Find(cut.Source,cut.Partner)),
                            "same technique on the printed clip");
                        Must(cut.CauseName.Length>0 && cut.Headline.Length>0 && cut.Comment.Length>0 &&
                            cut.Recipient==Roster.Actor(impact.To,view) &&
                            cut.Change==Roster.Change(impact),"printed action and caption");
                        if(cut.Self && cut.Healed) Must(cut.Headline.StartsWith(cut.Recipient+","),
                            "self-healing headline credits actual recipient");
                        frontPages++;
                        cutKinds|=1<<(1+cut.Cause);
                        m.Place(view,i);
                        for(int j=0;j<n;j++) Must(view.Players[j]!=b.Players[j] && view.Players[j].X==original.Feet[2*j] &&
                            view.Players[j].Y==original.Feet[2*j+1],"original landing, independent view");
                    }
                }
                if(a.Won) wins++;
                longest=Math.Max(longest,a.Best);
                time+=a.Now;
            }
            Console.WriteLine($"{n}P x {runs} matched seed pairs | wins {wins} | mean {time/(double)runs/Frame.Rate:F1}s | overtime {inactive}");
            Must(duets>duetMiss && duetMiss>0 && duetHeal>0 && coinSides==3 && drums>swaps && swaps>0 &&
                bites>turnarounds && turnarounds>0 && openers>0,"all combat variations");
            Console.WriteLine($"Duets {duets} | blunders {duetMiss} | healing {duetHeal} | drums {drums} | petal transfers {bites} | lucky reversals {turnarounds}");
            Must(backfires>0 && heals>0 && doubled>heals,"mixed double outcomes");
            Console.WriteLine($"Double tickets {doubled} | mishaps {backfires} | healing draws {heals}");
            Must(gotLine>0 && gotLine<runs && seenBingo==(1<<Bingo.Names.Length)-1,"all events and both card outcomes");
            Console.WriteLine($"Bingo {n}p | one or more lines {gotLine} | filled card {fullCard}");
            Must(firstSeals==63 && firstGuests>0 && firstGuests<runs,"all six opening seals and clean sweeps");
            Console.WriteLine($"First customer {n}p | {firstGuests} immediate seals | {runs-firstGuests} untouched");
            Must(twins>0 && twinKinds==63 && gifts>0 && giftTypes==15,"both new rules cover every outcome");
            Console.WriteLine($"Market {n}p | {twins} complete twin stamps | {gifts} partner pouches");
            Must(wins>0 && wins<runs,"reachable outcomes");
        }
        foreach(int rule in new[]{MarketRule.First,MarketRule.Knot,MarketRule.Tonic}) {
            for(int group=0;group<3;group++) {
                var odds=group==2?ActionOdds.Standard:ActionOdds.ForTeam(rule);
                int[] weights={odds.Attack,odds.Misfire,odds.Heal,odds.Gift};
                int total=0;
                for(int k=0;k<4;k++) total+=openingFaces[rule,group,k];
                Must(total>=1000,"exercise the rule in ordinary, team and rival draws");
                for(int k=0;k<4;k++) {
                    double p=weights[k]/(double)ActionOdds.Faces;
                    double deviation=Math.Abs(openingFaces[rule,group,k]-total*p);
                    Must(deviation<=5*Math.Sqrt(total*p*(1-p)),"actual outcomes follow the right side's table");
                }
            }
        }
        Must(Array.TrueForAll(prizes,p=>p>0),"all five awards reachable");
        Must(Array.TrueForAll(stickers,p=>p>0) && Keepsakes.Total(-1)==9,"all nine keepsakes reachable");
        Console.WriteLine($"Collected across 9000 seats {string.Join("/",stickers)}");
        Must(cutKinds==(1<<(Technique.Payback+2))-1,"all public techniques appear in the press");
        Must(liveQuips>0 && filmQuips>0 && linesHeard.Count>=40,"varied misfire reactions in both views");
        Console.WriteLine($"Booth lines passed | {liveQuips} live | {filmQuips} replay | {linesHeard.Count} quips");
        Must(explained>0 && filmNotes>0,"live and replay chain coverage");
        Console.WriteLine($"Chain notes passed | {explained} live and {filmNotes} replay links");
        Console.WriteLine($"Press checks passed | {frontPages} printed contacts | {Technique.Payback+2} causes");
        Console.WriteLine($"Recorded highlights {films} | awards {string.Join("/",prizes)}");
        Must(seenRules==(1<<Roster.Rules.Length)-1 && seenTraits==63 && longest==4 && miracles>0 && friendly>0,"all content reachable");
        Must(receipts>0 && fullHealth>0,"zero gain heals still count");
        Console.WriteLine($"Receipts passed | {receipts} team draws | {fullHealth} full health heals");
        Console.WriteLine($"Fortune checks passed | 6 seals | {Roster.Rules.Length} rules | longest {longest} | boss heals {miracles} | friendly fire {friendly} | contacts {contacts}");
    }
}
