#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Rect SimpleTarget(string id)
        {
            var button=options.Find(c=>c.Active && c.Id==id);
            CheckThat(button!=null,"missing action "+id+" at "+page+" phase "+game?.Phase+" turn "+game?.Turn?.Id+" step "+game?.Turn?.Step+" chosen "+game?.Turn?.Chosen(me));
            return button.Bounds;
        }

        void SimpleClick(string id)
        {
            var target=SimpleTarget(id);
            foreach(var other in options)
                if(other.Id!=id && other.Active) CheckThat(!other.Bounds.Overlaps(target),"shared control "+id+" and "+other.Id);
            CheckThat(ClickOption(target.center),"click "+id);
        }

        // Count real labels after the same frame has been drawn in both layouts.
        // Do not count disabled pooled graphics or infer visibility from flags.
        int VisibleLines(string required=null)
        {
            int count=0;
            Text match=null;
            foreach(var label in GetComponentsInChildren<Text>()) {
                if(!label.isActiveAndEnabled || label.color.a<.5f || label.text.Length==0) continue;
                count++;
                if(label.text==required) match=label;
            }
            if(required!=null) CheckStripLabel(match,required);
            return count;
        }

        void SimpleCards()
        {
            CheckThat(SimpleFight && !options.Exists(c=>c.Id=="turnRecord" || c.Id=="nightSheet" ||
                c.Id=="turnCut"),"no advanced controls behind the arena");
            CheckThat(options.Exists(c=>c.Id=="turnPace")==
                (SpeedControl && (game.Turn.Number>1 || soloSpeed!=0 || automatic)),"solo pace after the first hand");
            for(int i=0;i<4;i++) {
                var rect=SimpleTarget(TurnButtons[i]);
                CheckThat(rect==TicketBounds(i) && rect.y>744 && rect.yMax<=900,"card hit area "+i);
                CheckStripLabel(entryActions[i],Gestures[i]);
                CheckStripLabel(entryKeys[i],TurnKey(i));
            }
            // A parked cursor can already preview a card on the next hand.
            VisibleLines(focusMouse && raisedTurn==game.Turn.Id && (uint)raisedCard<4?
                "클릭으로 확정":"동작 하나 선택");
            VisibleLines("자세히");
        }

        void CheckSimpleShares()
        {
            var t=game.Turn;
            int team=t.TeamChange,enemy=t.FoeChange;
            for(int i=0;i<=game.Count;i++) {
                var row=options.Find(o=>o.Id==ShareIds[i]);
                CheckThat(row!=null && row.Bounds.y>60 && row.Bounds.yMax<TrayTop &&
                    !options.Exists(o=>o.Active && o.Id!=row.Id && o.Bounds.Overlaps(row.Bounds)),"one row per actor "+i);
                int start=turnJournal.StartOf(game,i-1,t.Hits[i]);
                if(start>=0) {
                    var hit=turnJournal[start];
                    int mate=turnJournal.PartnerAt(start);
                    if(mate>=0 && i>0 && hit.From==i-1)
                        VisibleLines(Shorten(HandName(i-1),4)+" + "+Shorten(HandName(mate),4));
                    if(!OnNight && t.Hits[i]==1 && hit.Delta==0 && t.Team[i]==0 && t.Foe[i]==0)
                        VisibleLines(ShareTarget(hit)+" 회복 +0  ·  체력 가득");
                }
                team+=t.Team[i];
                enemy+=t.Foe[i];
                if(t.Team[i]!=0) VisibleLines("우리 팀  "+Plus(t.Team[i]));
                if(t.Foe[i]!=0) VisibleLines("적  "+Plus(t.Foe[i]));
            }
            VisibleLines("팀   "+(game.Team-team)+" → "+game.Team);
            VisibleLines("적   "+(game.Enemy-enemy)+" → "+game.Enemy);
            VisibleLines("End   타격 목록");
        }

        IEnumerator CheckRoomBriefing(System.Action draw)
        {
            // Readers is acknowledged by the host. Hold the frame still and
            // apply only the public fields a report would give us.
            int seats=game.Count,now=game.Now;
            var post=new PendingStamp {ReadingOnly=true};
            link=post;
            var end=new WaitForEndOfFrame();
            float start=Clock;
            do { reportAt=Clock; yield return end; }
            while(openingWins<0 && Clock-start<30);
            string status=" seats="+seats+" short="+ShortPreview+" wins="+openingWins+
                " wait="+(Clock-start).ToString("F2")+" task="+pendingOdds[game.Stage]?.Status+
                " ready="+(options.Count>0?options[0].Id:"none")+" study="+studyOdds;
            CheckThat(ShortPreview && openingWins>=0 && options.Count>0 && options[0].Id=="readReady" &&
                !options.Exists(c=>c.Id=="skip") && !studyOdds && forecastLifetime!=null &&
                !forecastLifetime.IsCancellationRequested,"online preview"+status);
            Debug.Log("FESTIVAL_FRESH_PREVIEW_OK"+status);
            CheckPreviewNumbers();
            VisibleLines("Space  준비 완료  0/"+seats);
            void Sent(string op,int count) => CheckThat(post.Sent==count && post.Operation==op &&
                post.Pick==game.RoundKey && post.Run==room.Run && post.Turn==0 && game.Now==now,
                "ready command "+op+" for "+seats);

            var extend=SimpleTarget("readMore");
            SimpleClick("readMore");
            Sent(Reading.Extend,1);
            CheckThat(!Readers.Used,"no time before acknowledgement");
            room.Readers=new Reading {Reader=me+1,Remaining=Reading.Extra};
            draw();
            CheckThat(Readers.Valid(game,room.Seats) && !options.Exists(c=>c.Id=="readMore" && c.Active) &&
                ClickOption(extend.center),"single extension");
            Activate("readMore");
            Sent(Reading.Extend,1);

            SimpleClick("readReady");
            Sent(Reading.Done,2);
            CheckThat(!Readers.Ready(me),"wait for public confirmation");
            room.Readers.Confirmed=1<<me;
            draw();
            VisibleLines("Space  준비 취소  1/"+seats);
            if(seats>2) VisibleLines("동료 "+(seats-1)+"명 기다리는 중");
            room.Readers.Confirmed=(1<<seats)-2;
            if(seats==3) room.Seats[0].Name="파도랜드단장";
            string left=seats==3?"파도랜드단장":"1P 건우";
            draw();
            VisibleLines(left+" 확인 중");
            if(seats==4) Shot("simple-wait");
            room.Seats[0].Online=false;
            draw();
            VisibleLines(left+" 자리 비움");
            CheckThat(Readers.Valid(game,room.Seats),"absent guest not marked as ready");
            room.Seats[0].Online=true;
            room.Seats[0].Name="파도랜드단골";
            SimpleClick("viewDraw");
            draw();
            CheckThat(!ShortPreview && !studyOdds && Readers.Ready(me),"open details while ready");
            SimpleClick("readReady");
            Sent(Reading.Undo,3);
            room.Readers.Confirmed&=~(1<<me);
            draw();
            SimpleClick("viewDraw");
            draw();
            SimpleClick("turnGuide");
            draw();
            CheckThat(turnGuide && !options.Exists(c=>c.Id=="readReady" || c.Id=="readMore"),
                "no room choices behind rates");
            Activate("turnGuide");
            draw();
            SimpleClick("readReady");
            Sent(Reading.Done,4);
            room.Readers.Confirmed=(1<<seats)-1;
            draw();
            VisibleLines("모두 준비 완료!");
            CheckThat(Readers.Valid(game,room.Seats) && Readers.Count==seats && ShortPreview,"all ready");
            room.Readers=default;
            link=null;
        }

        Rect roomStatusBounds;

        // Run the same four-player match twice with a six-tick offset.
        // Pass a real report over the gap observed on the slow local relay.
        void CheckRoomArrival(int gap,float delay)
        {
            var a=new Match(14,0,1,2,3).WithTurns(true);
            var b=new Match(14,0,1,2,3).WithTurns(true);
            void Step(Match m) {
                if(m.State.Picking)
                    for(int i=0;i<4;i++) m.Stamp(i,m.State.Turn.Id,5+i);
                m.Tick();
            }
            Report Snapshot(Frame frame) => new Report {
                Playing=true,Self=me,Run=49,Seats=room.Seats,State=frame,
                NewRules=true,GoldRules=true,PaceRules=true,Pace=2,
                Protocol=Wire.Protocol,Code=Wire.Alphabet.Substring(0,6),Ticket=new string('x',32)
            };
            void Draw() {
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
            }
            for(int i=0;i<gap;i++) Step(b);
            game=a.State;
            var first=Snapshot(game);
            var last=Snapshot(b.State);
            room=first;
            Go(Page.Game);
            feedback=2;
            reportAt=Clock-delay;
            for(int i=0;i<8000 && b.State.Phase!=Phase.Result;i++) {
                Step(a); Step(b);
                var h=b.State.Latest;
                if(h==null || b.State.Now-h.At!=3 || h.Delta>=0) continue;
                displayAt=Clock-delay;
                float launch=FirstReportTick(last,1f/30);
                if(launch==0) continue;
                CheckThat(first.IsValid() && last.IsValid(),"both reports valid");
                CheckThat(FirstReportTick(last,.1f)==0,"avoid buffering a slow frame");
                last.Run++;
                CheckThat(FirstReportTick(last,.016f)==0,"no pose across rematches");
                last.Run--;
                reportAt=Clock-.47f;
                CheckThat(FirstReportTick(last,.016f)==0,"no pose after a long gap");
                reportAt=Clock-delay;
                resuming=true;
                CheckThat(FirstReportTick(last,.016f)==0,"don't relaunch on return");
                resuming=false;
                feedback=0;
                CheckThat(FirstReportTick(last,.016f)==0,"feedback off");
                feedback=2;
                // Keep the real latest packet. Only the first draw can
                // display the incoming attack. The following one pays it.
                room=last;
                game=last.State;
                displayAt=Clock;
                int now=game.Now;
                arrivalFlight=launch;
                Draw();
                CheckThat(Present==launch && renderBeat.Hit==h && !renderBeat.Landed &&
                    visibleTurn.Receiver< -1 && headlineShown==null && effectLabel==null &&
                    renderBeat.Team==first.State.Team && renderBeat.Enemy==first.State.Enemy,
                    "one frame of flight, no early target or health change");
                string label=gap==6?"simple-gap":"simple-gap"+Mathf.RoundToInt(delay*1000);
                Shot(label+"-launch");
                UpdateLink();
                Draw();
                CheckThat(Present==now && renderBeat.Hit==h && renderBeat.Landed && renderBeat.Motion==0 &&
                    headlineShown==h && visibleTurn.Hit(h.To) && renderBeat.Team==game.Team &&
                    renderBeat.Enemy==game.Enemy && FirstReportTick(last,.016f)==0,
                    "one hit-stop with latest health, no second launch");
                Shot(label+"-contact");
                if(gap==6) {
                    cueCounts=new int[tones.Length];
                    int cue=ImpactCue(new HitBeat(game,game.Now));
                    // Restore the very same hit one, three and six ticks late.
                    // At three ticks the old audio cutoff alone would play it.
                    foreach(int age in new[]{1,3,6}) {
                        while(game.Now-h.At<age+HitBeat.Flight) Step(b);
                        CheckThat(game.Latest==h && !game.Picking,"same strike after skipped renders");
                        Go(Page.Game);
                        displayAt=reportAt=Clock;
                        SyncReturnContact();
                        Draw();
                        CheckThat(returnedContact==h.At && cueCounts[cue]==0 && !renderBeat.LateContact &&
                            renderBeat.ContactAge==age && renderBeat.Team==game.Team && renderBeat.Enemy==game.Enemy,
                            "silent current state on rejoin at "+age);
                    }
                    Debug.Log("FESTIVAL_RETURN_MIX_OK ages=1,3,6 repeated=0");
                    // With an actual observed flight the landing should sound once.
                    Go(Page.Game);
                    displayAt=reportAt=Clock;
                    roomContact.Delay(game,launch,2,10);
                    roomContact.Delay(game,game.Now,2,11);
                    Draw();
                    CheckThat(renderBeat.LateContact && renderBeat.Motion==0 && cueCounts[cue]==1 &&
                        renderBeat.Team==game.Team && renderBeat.Enemy==game.Enemy &&
                        Present==game.Now && headlineShown==h,"one late pose and one sound on current health");
                    Shot("simple-late-landing");
                    Draw();
                    CheckThat(cueCounts[cue]==1,"no second sound for the same landing");
                    cueCounts=null;
                    Debug.Log("FESTIVAL_LATE_TOUCH_OK age=6 visible=1 rejoin=0 repeat=0");
                }
                Debug.Log("FESTIVAL_SIMPLE_FLIGHT_OK gap="+(now-first.State.Now)+
                    " age=1 draws=2 guards=6 milliseconds="+Mathf.RoundToInt(delay*1000));
                return;
            }
            CheckThat(false,"four-player late arrival sample");
        }

        // The room enters Replay on the tick it sends the winning shot.
        // Draw that packet before and after contact, including a real street.
        void CheckRoomFinisher(bool night)
        {
            void Paint() {
                reportAt=displayAt=Clock;
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
            }
            void CheckNames(bool live) {
                int marked=0;
                for(int i=0;i<game.Count;i++) {
                    string name=(i==me?"나 ":"")+(i+1)+"P "+Roster.Names[game.Players[i].Hero];
                    CheckThat(tags[i].Text==name,"duplicate name on finishing throw "+i);
                    VisibleLines(name);
                    bool lit=live && (i==renderBeat.Hit.From || i==renderBeat.Hit.Partner);
                    CheckThat(visibleTurn.Active(i)==lit,"only the live throwers are marked");
                    if(lit) marked++;
                }
                CheckThat(marked==(live?2:0),"duet nameplates and replay");
            }
            int[] crew={0,1,2,3};
            for(uint seed=1;seed<=24;seed++) {
                var sampleMatch=night?Match.ForNight(seed,crew,new NightRoutes(19).Next()).WithTurns(true,3):
                    new Match(seed,crew).WithTurns(true);
                var frame=sampleMatch.State;
                for(int i=0;i<30000 && frame.Phase!=Phase.Result;i++) {
                    if(night) sampleMatch.NextNightBeat();
                    else {
                        if(frame.Picking) for(int p=0;p<crew.Length;p++) sampleMatch.Stamp(p,frame.Turn.Id,5+p);
                        sampleMatch.Tick();
                    }
                    var hit=frame.Latest;
                    if(frame.Phase!=Phase.Replay || frame.Age!=0 || frame.Night?.Boss==true ||
                        hit==null || hit.At!=frame.Now || hit.Focus!=1 || hit.Order!=0 ||
                        hit.Partner<0 || !PinballMove(hit.Cause) || ClauseTicket.Is(frame.Turn.Stub)) continue;
                    nightMode=night;
                    game=room.State=frame;
                    room.Expedition=night;
                    room.Run++;
                    Go(Page.Game);
                    sampleMatch.Tick();
                    Paint();
                    if(night && plungerOwner==null) continue; // Some goals cover the live banner.
                    CheckThat(SimpleFinish && !renderBeat.Recap && !renderBeat.Landed && renderBeat.Finisher &&
                        visibleTurn.Actor==hit.From && visibleTurn.Receiver< -1 && headlineShown==null &&
                        plungerOwner && plungerAction && !options.Exists(c=>c.Id=="turnDetails"),
                        "last launch shows the owner alone");
                    VisibleLines("?");
                    CheckNames(true);
                    string key=night?"simple-street-last":"simple-room-last";
                    Shot(key+"-flight");
                    sampleMatch.Tick();
                    Paint();
                    CheckThat(renderBeat.Landed && renderBeat.Hit==hit && !renderBeat.Recap &&
                        visibleTurn.Actor==hit.From && visibleTurn.Receiver==hit.To && !plungerOwner &&
                        headlineShown==hit && renderBeat.Team==game.Team && renderBeat.Enemy==game.Enemy,
                        "last hit shows its recipient with the final meters");
                    CheckNames(true);
                    Shot(key+"-contact");
                    if(!night) {
                        while(frame.Phase==Phase.Replay && frame.Age<HitBeat.LiveFinish) sampleMatch.Tick();
                        Paint();
                        CheckThat(renderBeat.Recap,"rewind the same quick match");
                        CheckNames(false);
                        Shot(key+"-replay");
                    }
                    Debug.Log("FESTIVAL_ROOM_LAST_OK street="+night+" seed="+seed+" actor="+hit.From+" to="+hit.To);
                    return;
                }
            }
            CheckThat(false,"room finishing shot for "+night);
        }

        void CheckRoomReplyNames()
        {
            // Run a real four-seat turn to a counter. Change only the public
            // names and draw that same frame again, without re-rolling it.
            for(uint seed=1;seed<=20;seed++) {
                var round=new Match(seed,0,1,2,3).WithTurns(true);
                var s=round.State;
                for(int i=0;i<6000 && s.Phase!=Phase.Result;i++) {
                    if(s.Picking) for(int k=0;k<4;k++) round.Stamp(k,s.Turn.Id,5+k);
                    round.Tick();
                    var h=s.Latest;
                    if(h==null || h.Order<1 || h.Cause!=0 || h.From<0 || h.From==me ||
                        s.Phase!=Phase.Fight || s.Now!=h.At+HitBeat.Flight || s.Hits.Count<2) continue;
                    var previous=s.Hits[s.Hits.Count-2];
                    if(previous.To!=h.From || previous.Delta>=0 || previous.Aid!=0) continue;
                    var beat=new HitBeat(s,s.Now);
                    var line=new TurnReadout(s,beat);
                    if(line.Preceding(s,beat,out int cause)!=previous || cause!=0) continue;
                    game=room.State=s;
                    Go(Page.Game);
                    var friend=room.Seats[h.From];
                    string saved=friend.Name;
                    void Show(string name,string left,string right) {
                        friend.Name=name;
                        displayAt=reportAt=Clock;
                        ui.Begin();
                        PaintPage();
                        Canvas.ForceUpdateCanvases();
                        CheckStripLabel(beforeResponse,left+" "+Plus(previous.Delta));
                        CheckStripLabel(orderCaption,right);
                        CheckThat(renderBeat.Hit==h && renderBeat.Team==s.Team && renderBeat.Enemy==s.Enemy &&
                            beforeResponse.cachedTextGenerator.lineCount==1 && orderCaption.cachedTextGenerator.lineCount==1,
                            "one line for a room response");
                    }
                    Show("떡볶이원정대","떡볶이원정대","반격");
                    CheckThat(!ReceiptIdentifiesActor(previous,(h.From+1)%4,cause) && !ReceiptIdentifiesActor(previous,h.From,Technique.Echo),
                        "two different actors keep their names");
                    Shot("simple-room-name");
                    string seat=(h.From+1)+"P ";
                    Show("나",seat+"나","반격");
                    Show(saved,seat+Roster.Names[friend.Hero],"반격");
                    Shot("simple-room-duplicate");
                    Debug.Log("FESTIVAL_REPLY_NAMES_OK long=1 shared=1 alias=1");
                    return;
                }
            }
            CheckThat(false,"room name counter fixture");
        }

        IEnumerator SimpleRooms()
        {
            // Use the real room clock and stamp logic without contacting the relay.
            local=null;
            network=true;
            for(int count=2;count<=4;count++) {
                var heroes=new int[count];
                for(int i=0;i<count;i++) heroes[i]=i;
                // In the three-player room the middle seat times out, then
                // its automatic action hits the local player for eight.
                var match=new Match(count==3?41u:(uint)(1413+count),heroes).WithTurns(true);
                game=match.State;
                while(game.Phase==Phase.Draw && game.Age<Reading.Settled) match.Tick();
                var old=forecastLifetime?.Token;
                ClearOdds();
                CheckThat((!old.HasValue || old.Value.IsCancellationRequested) && nightTask==null &&
                    forecastLifetime==null && System.Array.TrueForAll(pendingOdds,job=>job==null),
                    "previous session has no outstanding forecast");
                me=count-1;
                room=new Report {Playing=true,State=game,Seats=new Seat[count],Self=me,Run=42};
                reportAt=Clock;
                for(int i=0;i<count;i++) room.Seats[i]=new Seat {Name="파도랜드단골",Online=true,Hero=i};
                Go(Page.Game);
                displayAt=Clock+90;

                void Draw() {
                    ui.Begin();
                    PaintPage();
                    Canvas.ForceUpdateCanvases();
                }
                yield return CheckRoomBriefing(Draw);
                while(game.Phase==Phase.Draw) match.Tick();
                reportAt=Clock;
                var turn=game.Turn;
                var post=new PendingStamp();
                link=post;
                Draw();
                SimpleCards();
                VisibleLines(ReadyCount(turn)+"   ·   8초");
                VisibleLines("대상과 효과는 무작위");
                for(int i=0;i<Frame.Rate*5;i++) match.Tick();
                Draw();
                VisibleLines(ReadyCount(turn)+"   ·   3초");
                if(count==4) {
                    Shot("simple-room");
                    SimpleClick("pause");
                    Draw();
                    CheckMenuTargets();
                    CheckThat(PauseCard && options.Count==4 && !SpeedControl,"no room speed change");
                    CheckStripLabel(menuClockText,"자동 선택까지  3초");
                    Shot("simple-pause-online");
                    var exit=SimpleTarget("exit");
                    SimpleClick("exit");
                    Draw();
                    CheckThat(leavingRun && !ClickOption(exit.center),"cannot leave room by double clicking");
                    SimpleClick("pause");
                    Draw();
                    CheckThat(!menu && !turn.Chosen(me),"return from leaving a room");
                }
                SimpleClick(TurnButtons[me]);
                CheckThat(Mailing(turn) && !StampTurn(5) && post.Sent==1 && post.Pick==5+me &&
                    post.Run==room.Run && post.Turn==turn.Id,"one pending stamp "+count);
                Draw();
                VisibleLines("보내는 중…");
                CheckThat(match.Stamp(me,post.Turn,post.Pick),"room accepts "+count);
                Draw();
                VisibleLines("선택 완료");
                VisibleLines(ReadyCount(turn)+"   ·   3초");
                CheckThat(turn.Ready==1 && !StampTurn(5) && post.Sent==1,"one accepted stamp "+count);
                if(count==4) Shot("simple-ready");
                bool rejoined=false,autoMark=false;
                int before=turn.Id;
                turnJournal.Observe(game);
                for(int seat=0;seat<me;seat++) {
                    if(count==3 && seat==1) continue;
                    CheckThat(match.Stamp(seat,before,5+seat),"partners stamp "+seat);
                }
                for(int i=0;i<1200 && game.Phase==Phase.Fight && (!game.Picking || game.Turn.Id==before);i++) {
                    match.Tick();
                    turnJournal.Observe(game);
                    if(turn.Step==TurnStep.Spinning && game.Now==turn.At) {
                        Draw();
                        for(int seat=0;seat<count;seat++) {
                            VisibleLines(seat==me?"나":smallName[seat]);
                            VisibleLines((turn.TimedOut&(1<<seat))!=0?"자동":Gestures[seat]);
                        }
                        Shot("banter-room"+count);
                    }
                    if(count==3 && !autoMark && turn.Step==TurnStep.Acting && turn.TimedOut==2 &&
                        new TurnReadout(game,new HitBeat(game,game.Now)).Owner==1) {
                        Draw();
                        CheckOrder(turn,1);
                        VisibleLines("자동 선택");
                        Shot("simple-timeout");
                        autoMark=true;
                    }
                    if(count==2 && !rejoined && game.Latest!=null && new HitBeat(game,game.Now).Caption) {
                        reportAt=Clock;
                        recoveredUntil=Clock+2;
                        Draw();
                        VisibleLines("다시 연결됨");
                        CheckThat(roomStatusBounds.yMin>=85 && roomStatusBounds.xMax<350,
                            "recovery clears the first portrait and team health");
                        Shot("simple-rejoined");
                        recoveredUntil=0;
                        rejoined=true;
                    }
                }
                Draw();
                CheckThat(game.Picking && pastLink,"online previous turn "+count);
                var next=game.Turn;
                VisibleLines(next.Ready+"/"+count+"   "+next.Seconds+"초");
                CheckMoment(true);
                if(count==3) {
                    CheckThat(autoMark && momentIndex>=0 && turnJournal[momentIndex].From==1 &&
                        turnJournal[momentIndex].To==me && turnJournal[momentIndex].Delta==-8,"timeout incident");
                    VisibleLines("지난 턴  ›");
                    Shot("simple-room-moment");
                }
                if(momentIndex>=0) {
                    int index=momentIndex;
                    int waited=next.Waited;
                    SimpleClick("turnMoment");
                    Draw();
                    CheckThat(PinnedReview && turnJournal.Selected==index && !turnJournal.ChainOnly &&
                        !next.Chosen(me) && post.Sent==1 && next.Waited==waited,"room photo opens exactly once without choosing");
                    CheckMoment(false);
                    CheckPlayback("simple-online-play",count==3);
                    SimpleClick("turnPhotoClose");
                    Draw();
                    CheckThat(!PinnedReview && !next.Chosen(me) && post.Sent==1 && next.Waited==waited,
                        "return without a vote");
                    if(count==3) Debug.Log("FESTIVAL_SIMPLE_TIMEOUT_OK auto=1 incident=1 extraStamps=0");
                    momentChecks++;
                }
                SimpleClick("turnPast");
                Draw();
                CheckSimpleShares();
                VisibleLines(ReadyCount(next)+"   ·   "+next.Seconds+"초");
                if(count==2) {
                    CheckThat(rejoined,"one live recovery at contact");
                    Shot("simple-past-online");
                    reportAt=Clock-2;
                    Draw();
                    VisibleLines("연결 지연");
                    CheckThat(roomStatusBounds.xMax<288 && roomStatusBounds.yMax<=82,
                        "delay marker outside review");
                    CheckSimpleShares();
                    Shot("simple-past-slow");
                    reportAt=Clock;
                    Debug.Log("FESTIVAL_SIMPLE_STATUS_OK rejoin=1 slow=1");
                }
                SimpleClick("turnPhotoClose");
                Draw();
                CheckThat(!PinnedReview && !next.Chosen(me) && post.Sent==1,"room review never votes "+count);
                if(count==3) {
                    SimpleClick("turnMoment");
                    Draw();
                    SimpleClick("turnPlay");
                    int turnId=game.Turn.Id;
                    for(int j=0;j<900 && game.Picking;j++) {
                        match.Tick();
                        turnJournal.Observe(game);
                    }
                    AdvanceTurns();
                    Draw();
                    CheckThat(!game.Picking && !PlayingPhoto && !PinnedReview && !ReviewAction("turnStill") &&
                        !ReviewAction("turnPlay") && post.Sent==1 && game.Turn.Id==turnId,
                        "expiry removes the replay and stale buttons, no extra send");
                    Debug.Log("FESTIVAL_PHOTO_EXPIRE_OK extraStamps=0");
                }
                link=null;
            }
            CheckRoomOpenings();
            CheckRoomArrival(6,.15f);
            CheckRoomArrival(8,.423f);
            CheckRoomArrival(8,.428f);
            CheckRoomReplyNames();
            CheckRoomFinisher(false);
            CheckRoomFinisher(true);
            nightMode=false;
            network=false;
            room=null;
            Go(Page.Home);
        }

        UnityEngine.UI.Text simplePictureHeading;
        HitBeat samplePlayback;
        int playbackCount,playbackContacts,playbackLongest;
        void CheckPlayback(string shot,bool takePictures)
        {
            var book=turnJournal;
            int selected=book.Selected,firstTurn=game.Turn.Id,now=game.Now;
            int team=game.Team,enemy=game.Enemy,wait=game.Turn.Waited;
            int before=book.PlaybackSpan(game,out int first);
            CheckThat(!options.Exists(o=>o.Active && o.Id=="turnRecap") &&
                SimpleTarget("turnShares").yMax<=PhotoBody.yMin &&
                SimpleTarget("turnPhotoClose").yMax<=PhotoBody.yMin &&
                SimpleTarget("turnPhoto").yMin>=PhotoBody.yMax,
                "one photo has one heading with no whole-turn tally");
            CheckThat(!pictureTitle.text.StartsWith("첫 타") && !pictureTitle.text.StartsWith("연쇄 "),
                "contact numbers belong to the header, not the move");
            CheckStripLabel(simplePictureHeading,simplePictureHeading.text);
            CheckStripLabel(pictureTitle,pictureTitle.text);
            if(book.ChainOnly) SimpleTarget("turnPhotoAll");
            bool pinned=book.Pinned,wasChain=book.ChainOnly;
            CheckThat(before>0 && SimpleFight && pinned && CanPlayPhoto,"play a previous turn");
            var oldExtra=keys[FightKeys.ExtraAttack];
            CheckThat(keys.Assign(FightKeys.ExtraAttack,KeyCode.R) && !ReviewKeys(k=>k==KeyCode.R) &&
                keys.Assign(FightKeys.ExtraAttack,oldExtra),"a custom R keeps its action");
            void FrameAt(float elapsed) {
                reelAt=Clock-elapsed;
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
            }
            SimpleClick("turnPlay");
            CheckThat(PlayingPhoto && reelFirst==first && reelSize==before && !StartPlayback(),"one chain");
            for(int i=0;i<before;i++) {
                int index=first+i;
                var hp=book.Health(index);
                float landed=i*PhotoSpan+PhotoLanding;
                FrameAt(landed-.045f);
                CheckThat(PlayingPhoto && samplePlayback.Hit==book[index] && samplePlayback.Index==index &&
                    samplePlayback.Team==hp.TeamBefore && samplePlayback.Enemy==hp.FoeBefore &&
                    !samplePlayback.Landed && reelSound<index,"still winding up "+i);
                if(i==0) {
                    CheckThat(!options.Exists(o=>o.Active && (o.Id=="turnPhotoPrev" || o.Id=="turnPhotoNext" ||
                        o.Id=="turnPlay")) && !WheelPicture(PhotoBody.center,1),"one set of review controls");
                    for(int j=0;j<4;j++) CheckThat(SimpleTarget(TurnButtons[j])==TicketBounds(j),"keep the hand");
                    if(takePictures) Shot(shot+"-start");
                }
                FrameAt(landed+.016f);
                CheckThat(samplePlayback.Landed && samplePlayback.Team==hp.TeamAfter &&
                    samplePlayback.Enemy==hp.FoeAfter && samplePlayback.Motion<.3f && reelSound==index,
                    "contact, sound and HP together "+i);
                if(takePictures) Shot(shot+"-contact"+i);
                FrameAt(landed+.171f);
                if(takePictures && i==0) Shot(shot+"-lift");
                FrameAt((i+1)*PhotoSpan-.04f);
                CheckThat(samplePlayback.Index==index && samplePlayback.RecoilLift==0 && reelSound==index,
                    "settled before following link");
                playbackContacts++;
            }
            CheckThat(ReviewKeys(k=>k==KeyCode.Escape) && !PlayingPhoto && PinnedReview &&
                book.Selected==selected && book.ChainOnly==wasChain,"back to the same photo");
            FrameAt(0);
            CheckThat(ReviewKeys(k=>k==KeyCode.R) && PlayingPhoto,"start with R");
            reelAt=Clock-reelSize*PhotoSpan-.05f;
            AdvanceTurns();
            CheckThat(!PlayingPhoto && PinnedReview && book.Selected==selected && book.ChainOnly==wasChain,
                "natural end returns to selected photo");
            FrameAt(0);
            CheckThat(game.Turn.Waited==wait && game.Turn.Id==firstTurn && game.Now==now && game.Team==team &&
                game.Enemy==enemy && !game.Turn.Chosen(me),"review never writes the room or the simulation");
            if(!network && takePictures) {
                int level=feedback;
                for(int f=0;f<=1;f++) {
                    feedback=f;
                    SimpleClick("turnPlay");
                    FrameAt(PhotoLanding+.14f);
                    CheckThat(PlayingPhoto && samplePlayback.Landed && samplePlayback.Index==first &&
                        samplePlayback.Team==book.Health(first).TeamAfter && samplePlayback.Enemy==book.Health(first).FoeAfter,
                        "same outcome with reduced effects "+f);
                    Shot(shot+"-level"+f);
                    SimpleClick("turnStill");
                    FrameAt(0);
                }
                feedback=level;
            }
            playbackCount++;
            playbackLongest=Mathf.Max(playbackLongest,before);
        }

        IEnumerator CheckHighlightPhoto()
        {
            var end=new WaitForEndOfFrame();
            nightMode=bossTrial=false;
            trialZone=-1;
            Practice(189);
            displayAt=Clock+180;
            SkipReveal();
            var turn=game.Turn;
            int first=turn.Id;
            CheckThat(StampTurn(5),"start a natural joint misfire");
            for(int i=0;i<1200 && (!game.Picking || game.Turn.Id==first);i++) {
                local.Tick();
                turnJournal.Observe(game);
            }
            yield return end;
            SimpleCards();
            CheckMoment(true);
            CheckThat(momentIndex>=0 && turnJournal[momentIndex].Blunder && turnJournal.PartnerAt(momentIndex)>=0,
                "joint misfire in the previous hand");
            int index=momentIndex;
            int now=game.Now;
            VisibleLines("Home   지난 턴");
            VisibleLines("↑");
            Shot("simple-moment");
            int speedBefore=soloSpeed;
            for(int i=1;i<=3;i++) {
                SimpleClick("turnPace"); yield return end;
                CheckThat(soloSpeed==(speedBefore+i)%3 && !turn.Chosen(me) && game.Now==now,
                    "change solo pace without using a card "+i);
            }
            SimpleClick("turnMoment");
            yield return end;
            CheckMoment(false);
            CheckThat(PinnedReview && turnJournal.Selected==index && !turnJournal.ChainOnly &&
                !turn.Chosen(me) && game.Now==now,"moment opens corresponding hit");
            CheckThat(index>0 && turnJournal[index].Order==0 &&
                simplePictureHeading.text.Contains("전체 타격") && pictureTitle.text.StartsWith("합동기 오발"),
                "a later misfire starting its own chain has no conflicting ordinal");
            Debug.Log("FESTIVAL_PHOTO_INDEX_OK number="+(index+1)+" label="+pictureTitle.text);
            Shot("simple-moment-photo");
            CheckPlayback("simple-joint-play",true);
            CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"close single incident");
            yield return end;
            SimpleCards();
            CheckMoment(true);
            var pointer=ticketPointer;
            ticketPointer=previousMouse;
            focusMouse=false;
            yield return end;
            VisibleLines("↑");
            var aid=keys[FightKeys.ExtraAttack];
            CheckThat(keys.Assign(FightKeys.ExtraAttack,KeyCode.UpArrow) &&
                !ReviewKeys(k=>k==KeyCode.UpArrow) && !PinnedReview &&
                keys.Assign(FightKeys.ExtraAttack,aid),"custom Up binding owns the key");
            Shot("simple-moment-up");
            CheckThat(ReviewKeys(k=>k==KeyCode.UpArrow),"Up from cards to the incident");
            yield return end;
            CheckThat(PinnedReview && turnJournal.Selected==index && !turn.Chosen(me) &&
                game.Now==now && !ReviewKeys(k=>k==KeyCode.UpArrow),"one keyboard jump without a pick");
            CheckThat(ReviewKeys(k=>k==KeyCode.Escape),"close highlight with keyboard");
            yield return end;
            focusMouse=true;
            CheckThat(ReviewKeys(k=>k==KeyCode.Home),"Home still opens all players");
            yield return end;
            CheckThat(!focusMouse && options[focus].Active && System.Array.IndexOf(ShareIds,options[focus].Id)>=0,
                "keyboard opens on a viewable row with no arrow press");
            VisibleLines("↑ ↓ 선택   Enter 보기");
            Shot("simple-home-focus");
            CheckThat(PinnedReview && turnJournal.Shares && ReviewKeys(k=>k==KeyCode.Escape),
                "full list always available");
            yield return end;
            CheckThat(!PinnedReview && !turn.Chosen(me) && game.Now==now,"no changes while reading");
            ticketPointer=pointer;
            Debug.Log("FESTIVAL_MOMENT_KEYS_OK shortcut=1 custom=1 all=1");
            pickingAt=Clock+120;
            automatic=true;
            yield return end;
            CheckMoment(false);
            automatic=false;
            showHands=false;
            yield return end;
            CheckMoment(false);
            showHands=true;
            yield return end;
            CheckMoment(true);
            SimpleClick("turnMoment");
            yield return end;
            SimpleClick("turnPlay");
            yield return end;
            CheckThat(PlayingPhoto && !turn.Chosen(me),"real playback holds for manual input");
            SimpleClick(TurnButtons[2]);
            CheckThat(!PlayingPhoto && turn.Chosen(me) && turn.Picks[me]==7 && !StampTurn(8) &&
                game.Now==now,"next card interrupts playback exactly once");
            Debug.Log("FESTIVAL_PHOTO_VOTE_OK selected=7 duplicate=0");
            momentChecks++;
        }

        IEnumerator CheckSimpleDraws()
        {
            int seen=0,replies=0;
            bool heckled=false;
            var end=new WaitForEndOfFrame();
            nightMode=bossTrial=false;
            trialZone=-1;
            for(uint seed=11;seed<=32 && (seen!=15 || replies!=7 || !heckled);seed++) {
                Practice(seed);
                displayAt=Clock+90;
                for(int i=0;i<5000 && game.Phase!=Phase.Result && (seen!=15 || replies!=7 || !heckled);i++) {
                    StepPractice(local);
                    turnJournal.Observe(game);
                    if(!InFight || game.Latest==null || game.Now-game.Latest.At!=HitBeat.Flight) continue;
                    var beat=new HitBeat(game,game.Now);
                    var h=beat.Hit;
                    if(!heckled && h!=null && h.Order==0 && h.From>=0 && h.To>=0 && h.From!=h.To &&
                        h.Verb==5 && h.Delta<0 && game.Turn.Step==TurnStep.Acting) {
                        yield return end;
                        VisibleLines(smallName[h.From]+"  “적만 칠게!”");
                        VisibleLines("적만 친다며?!");
                        Shot("banter-oops");
                        heckled=true;
                    }
                    if(game.Turn.Step==TurnStep.Acting && h!=null && h.Order>0 && h.From>=0 &&
                        Technique.IsSeal(h.Cause) && h.From!=new TurnReadout(game,beat).Owner) {
                        int fresh=((h.Cause==0?1:h.Delta>0?2:0) | (h.From==me?4:0)) & ~replies;
                        if(fresh!=0) {
                            yield return end;
                            CheckThat(SimpleFight && headlineShown==h && visibleTurn.Owner>=-1,
                                "follow-up during a different seat");
                            CheckOrder(game.Turn,visibleTurn.Owner);
                            if((fresh&1)!=0) {
                                Shot("simple-counter");
                                int level=feedback;
                                int tick=game.Now;
                                void Draw(int amount) {
                                    feedback=amount;
                                    ui.Begin();
                                    PaintPage();
                                    Canvas.ForceUpdateCanvases();
                                }
                                for(int amount=0;amount<3;amount++) {
                                    Draw(amount);
                                    CheckThat((counterWidth>0)==(amount==2 && h.From!=h.To) &&
                                        game.Now==tick && renderBeat.Team==game.Team && renderBeat.Enemy==game.Enemy,
                                        "counter trail follows feedback while preserving both totals");
                                    if(amount==2 && h.From!=h.To && h.To>=0)
                                        CheckThat(counterCrossing>OpponentY+40 || counterCrossing<OpponentY-212,
                                            "counter arrows clear of the central podium");
                                    CheckStripLabel(orderCaption,NextActor(h.From,h.Cause));
                                    CheckThat(beforeResponse!=null,"last result visible at all effect levels");
                                    if(amount==0) Shot("simple-counter-quiet");
                                }
                                Draw(level);
                                Debug.Log("FESTIVAL_COUNTER_CUE_OK styles=3 width="+Mathf.RoundToInt(counterWidth));
                            }
                            if((fresh&2)!=0) Shot("simple-aid");
                            if((fresh&4)!=0) Shot("simple-own-reply");
                            replies|=fresh;
                        }
                    }
                    int draw=beat.ActionColumn(game);
                    if(draw<0 || (seen&(1<<draw))!=0) continue;
                    yield return end;
                    CheckThat(SimpleFight && headlineShown==h && effectLabel==null,
                        "one headline for a basic action "+draw);
                    foreach(var line in GetComponentsInChildren<UnityEngine.UI.Text>())
                        CheckThat(!line.isActiveAndEnabled || !line.text.Contains("%"),"no second rate "+line.text);
                    Shot("simple-draw"+draw);
                    seen|=1<<draw;
                }
            }
            CheckThat(heckled,"actual friendly fire answers a boast");
            CheckThat(seen==15,"all four contact results "+seen);
            Debug.Log("FESTIVAL_SIMPLE_DRAWS_OK outcomes=4 redundant=0");
            CheckThat(replies==7,"counter, actual healing and local reaction "+replies);
            Debug.Log("FESTIVAL_SIMPLE_REPLIES_OK counter=1 heal=1 mine=1");
        }

        IEnumerator CheckPauseChoices()
        {
            var end=new WaitForEndOfFrame();
            int tick=game.Now,speed=soloSpeed;
            var turn=game.Turn;
            SimpleClick("pause");
            yield return end;
            CheckMenuTargets();
            CheckThat(PauseCard && !automatic && options.Count==5 && !MixerOpen && !StampTurn(5),"pause choices");
            Shot("simple-pause");
            SimpleClick("turnAuto");
            yield return end;
            CheckThat(automatic && autoHeld && !turn.Chosen(me),"automatic selection suspended in solo");
            SimpleClick("turnAuto");
            yield return end;
            for(int i=1;i<=3;i++) {
                SimpleClick("turnPace");
                yield return end;
                CheckThat(soloSpeed==(speed+i)%3,"speed choice "+i);
            }
            SimpleClick("settings");
            yield return end;
            CheckMenuTargets();
            CheckThat(!PauseCard && showGuide && MixerOpen && !automatic,"advanced menu");
            SimpleClick("pause");
            yield return end;
            CheckThat(!menu && game.Now==tick && !turn.Chosen(me) && soloSpeed==speed,"resume same choice");
            SimpleCards();
            Debug.Log("FESTIVAL_PAUSE_CARD_OK speed=3 settings=1 auto=2");
        }

        IEnumerator CheckReviewControls()
        {
            var end=new WaitForEndOfFrame();
            bool Press(KeyCode key) => BrowseTickets(k=>k==key);
            int id=game.Turn.Id,now=game.Now;
            CheckThat(!ViewKeys(k=>k==KeyCode.Slash),"stay on the records");
            CheckThat(Press(KeyCode.DownArrow),"browse first result");
            yield return end;
            int row=focus;
            int seat=System.Array.IndexOf(ShareIds,options[row].Id)-1;
            CheckThat(seat>=-1 && options[row].Active && !focusMouse,"highlight an available contact");
            VisibleLines("↑ ↓ 선택   Enter 보기");
            CheckThat(Press(KeyCode.DownArrow) && Press(KeyCode.UpArrow) && focus==row,"previous player");
            CheckThat(Press(KeyCode.Return),"open result");
            yield return end;
            CheckThat(turnJournal.ChainOnly && turnJournal.ChainOwner==seat &&
                turnJournal.Selected>=0 && PinnedReview,"selected chain");
            VisibleLines("Enter로 차례별");
            int first=turnJournal.Selected;
            CheckThat(Press(KeyCode.RightArrow) && Press(KeyCode.LeftArrow) && turnJournal.Selected==first,
                "move and return to first contact");
            CheckThat(ReviewKeys(k=>k==KeyCode.Home) && !turnJournal.ChainOnly && turnJournal.Selected==first,
                "Home clears the actor filter and keeps this hit");
            yield return end;
            CheckThat(ReviewKeys(k=>k==KeyCode.End) && !turnJournal.Shares && turnJournal.Selected<0,"End opens list");
            yield return end;
            CheckThat(Press(KeyCode.KeypadEnter),"keyboard back");
            yield return end;
            CheckThat(turnJournal.Shares && ReviewKeys(k=>k==KeyCode.End) && !turnJournal.Shares,
                "End also opens the list from the summary");
            yield return end;
            CheckThat(Press(KeyCode.Return),"return from list");
            yield return end;
            CheckThat(turnJournal.Shares && PinnedReview && game.Now==now && game.Turn.Id==id &&
                !game.Turn.Chosen(me),"no choice posted behind the receipt");
            focusMouse=true;
            Debug.Log("FESTIVAL_SIMPLE_NAV_OK row=1 chain=1 return=1 votes=0");
        }

        Text orderCaption,orderGesture,momentCaption;
        int momentChecks;

        void CheckMoment(bool available)
        {
            int first=available?MyCardChain():-1;
            bool preferCard=first>=0 && (receiptTip || game.Turn.Hits[me+1]>1);
            int photo=available && !preferCard?turnJournal.Highlight(game):-1;
            CheckThat(options.Exists(c=>c.Id=="turnFirstCard")== (first>=0 && photo<0),
                "receipt belongs to the manual card");
            CheckThat(options.Exists(o=>o.Active && o.Id=="turnMoment")==(photo>=0),"only one relevant incident");
            if(photo<0) return;
            CheckThat(photo==momentIndex,"matching highlighted contact");
            // The shortcut and the all-players list sit on the same screen.
            VisibleLines("사진 보기");
            CheckThat(!SimpleTarget("turnMoment").Overlaps(SimpleTarget("turnPast")),
                "the incident and the complete list have independent targets");
            CheckStripLabel(momentCaption,MomentCaption(photo));
            int saved=resultTurn;
            resultTurn--;
            CheckThat(!ReviewAction("turnMoment") && !turnJournal.Pinned,"late click cannot review a different turn");
            resultTurn=saved;
            var rect=SimpleTarget("turnMoment");
            CheckThat(rect.x>=350 && rect.xMax<=1250 && rect.yMin>=85 && rect.yMax<=150,"clear of gauges and room notice");
        }

        float counterWidth,counterCrossing,healCrossing;
        static float AtRival(FlightTrail trail)
        {
            bool right=trail.Tip.x>trail.Tail.x;
            float lo=0,hi=1;
            for(int i=0;i<14;i++) {
                float mid=(lo+hi)*.5f;
                if((trail.At(mid).x<OpponentX)==right) lo=mid; else hi=mid;
            }
            return trail.At((lo+hi)*.5f).y;
        }

        void CheckHealBends()
        {
            int checkedArcs=0;
            foreach(float size in new[]{214f,222f,318f}) {
                for(int pass=0;pass<4;pass++) {
                    bool low=pass>=2;
                    Vector2 a=low?new Vector2(324,525):new Vector2(628,440);
                    Vector2 b=low?new Vector2(1073,508):new Vector2(1268,327);
                    if((pass&1)!=0) (a,b)=(b,a);
                    var bend=HealBend(a,b,174,size,low);
                    var path=new FlightTrail(a,b,bend,1,1);
                    float y=AtRival(path);
                    CheckThat(low || size>300?y>OpponentY+90:y<OpponentY-size-55,
                        "heal clears the rival at "+y);
                    var fading=new FlightTrail(a,b,bend,.8f,.5f);
                    CheckThat(path.Tail==a && path.Tip==b &&
                        (path.At(.4f)-fading.Tail).magnitude<.01f &&
                        (path.At(.6f)-fading.At(.5f)).magnitude<.01f &&
                        (path.At(.8f)-fading.Tip).magnitude<.01f,"same curve during the fade");
                    for(int j=0;j<=16;j++) {
                        Vector2 p=path.At(j/16f);
                        CheckThat(p.y>205 && p.y<684 && p.x>=Mathf.Min(a.x,b.x) && p.x<=Mathf.Max(a.x,b.x),
                            "heal visible between gauges and ticket");
                    }
                    checkedArcs++;
                }
            }
            var original=Vector2.down*134;
            CheckThat(HealBend(new Vector2(320,321),new Vector2(564,587),134,214,false)==original,
                "a same-side pass does not detour");
            Debug.Log("FESTIVAL_HEAL_CURVES_OK arcs="+checkedArcs+" directions=2 heights=3 sameSide=1");
        }
        Text beforeResponse;
        int followed,otherSeat;
        void CheckOrder(TurnState t,int seat)
        {
            var h=renderBeat.Hit;
            if(h!=null && (!renderBeat.Landed || renderBeat.Caption) && h.At>=t.At && h.Order>0 && renderBeat.Index>0) {
                var prior=game.Hits[renderBeat.Index-1];
                CheckThat(visibleTurn.Actor==h.From && visibleTurn.Owner==seat &&
                    h.Root==prior.Root && h.Order==prior.Order+1 && orderGesture==null && effectLabel==null,
                    "follow-up keeps seat and does not inherit odds");
                bool named=ReceiptIdentifiesActor(prior,h.From,h.Cause);
                CheckStripLabel(beforeResponse,EarlierResult(prior,out _,named));
                CheckStripLabel(orderCaption,NextActor(h.From,h.Cause,named));
                // PaceClip checks this same order. Keep stills out of its
                // numbered movie frames and reserve them for the UI suite.
                if(kind=="turns" && renderBeat.Landed) {
                    if(seat!=h.From && otherSeat++==0) Shot("simple-handoff");
                    if(followed++==0) Shot("simple-follow");
                }
                return;
            }
            CheckThat(beforeResponse==null,"first hit never borrows a result from a previous turn");
            int mine=System.Array.IndexOf(t.Order,me);
            if(!automatic && (t.TimedOut&(1<<me))==0 && t.Chosen(me) &&
                mine>System.Array.IndexOf(t.Order,seat)) VisibleLines("내 선택   "+Gestures[t.Picks[me]-5]);
            string answer=TurnBanter.Retort(t,renderBeat,out int speaker);
            if(answer!=null) {
                CheckStripLabel(orderCaption,CardBoast(t,speaker));
                CheckThat(orderGesture==null,"no stray gesture next to the original boast");
                VisibleLines(answer);
                return;
            }
            string owner=seat<0?(Street?"적 무리":"상대"):seat==me?"내":smallName[seat];
            CheckStripLabel(orderCaption,owner+" 차례");
            if(seat>=0) CheckStripLabel(orderGesture,(t.TimedOut&(1<<seat))!=0?"자동 선택":Gestures[t.Picks[seat]-5]);
            else CheckThat(orderGesture==null,"opponent has no player's ticket");
        }

        IEnumerator CheckSimpleBattle()
        {
            CheckHealBends();
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            showHands=true;
            int cards=0,hits=0,histories=0,firstContacts=0,orders=0,early=0,contacts=0;
            CheckThat(!detailedBattle,"new session starts with simple layout");
            for(int scene=0;scene<3;scene++) {
                keys.Reset(scene==1);
                ControlHints();
                nightMode=scene!=0;
                trialZone=scene==1?6:-1;
                bossTrial=scene==2;
                feedback=2;
                Practice((uint)(188+scene*131));
                displayAt=Clock+180;
                for(int i=0;i<300 && game.Phase==Phase.Draw;i++) StepPractice(local);
                ticketPointer=new Vector2(640,691);
                yield return end;
                var turn=game.Turn;
                int tick=game.Now,ready=turn.Ready;
                CheckThat(game.Picking && !turn.Chosen(me),"opening pick "+scene);
                SimpleCards();
                int simple=VisibleLines(PickRule);
                VisibleLines("F2  전투 정보");
                CheckMoment(false);
                Shot("simple-pick"+scene);
                SimpleClick("turnDetails");
                yield return end;
                int full=VisibleLines("간단히");
                CheckThat(detailedBattle && full>=simple+7 && SimpleTarget(TurnButtons[0]).y==601,"full breakdown "+scene);
                SimpleTarget(OnNight?"nightSheet":"turnRecord");
                Debug.Log("FESTIVAL_SIMPLE_LABELS scene="+scene+" simple="+simple+" full="+full);
                if(scene==0) Shot("simple-full");
                SimpleClick("turnDetails");
                yield return end;
                SimpleCards();
                if(scene==0) {
                    yield return CheckPauseChoices();
                    KeyCode aid=keys[FightKeys.ExtraAttack];
                    CheckThat(keys.Assign(FightKeys.ExtraAttack,KeyCode.H) && !ViewKeys(k=>k==KeyCode.H) &&
                        keys.Assign(FightKeys.ExtraAttack,aid),"H binding wins");
                    CheckThat(ViewKeys(k=>k==KeyCode.H) && detailedBattle,"quick match H shortcut");
                    CheckThat(ViewKeys(k=>k==KeyCode.KeypadDivide) && !detailedBattle,"keypad fold");
                    yield return end;
                } else {
                    CheckThat(!ViewKeys(k=>k==KeyCode.H),"H belongs to the expedition");
                    CheckThat(ViewKeys(k=>k==KeyCode.Slash) && detailedBattle,"expand expedition");
                    CheckThat(ViewKeys(k=>k==KeyCode.Slash) && !detailedBattle,"collapse expedition");
                    yield return end;
                }
                SimpleCards();
                SimpleClick("turnGuide");
                yield return end;
                CheckThat(turnGuide && !StampTurn(5) && !CanSwitchView && !ViewKeys(k=>k==KeyCode.Slash),"safe odds page");
                Activate("turnGuide");
                yield return end;
                if(scene==1) {
                    testHoldHands=true;
                    yield return end;
                    CheckThat(revealHands && !CanSwitchView && !detailedBattle,"temporary hand");
                    testHoldHands=null;
                    yield return end;
                }
                SimpleCards();
                for(int i=0;i<4;i++) {
                    ticketPointer=SimpleTarget(TurnButtons[i]).center;
                    previewAge=CardPoseAt(i);
                    yield return end;
                    CheckThat(raisedCard==i && cast[me].Pose==StubPoses[i] && !turn.Chosen(me),"hover "+scene+"/"+i);
                    VisibleLines("클릭으로 확정");
                    CheckNoTicketBoasts();
                    VisibleLines(PickRule);
                    if(scene==0 && i==0) Shot("banter-hover");
                    cards++;
                }
                ticketPointer=new Vector2(642,808);
                previewAge=null;
                yield return end;
                CheckThat(raisedCard<0 && ClickOption(ticketPointer.Value) && turn.Ready==ready &&
                    !turn.Chosen(me) && game.Now==tick,"safe gap and no simulation on preview");
                if(scene==1) {
                    CheckThat(BrowseTickets(k=>k==KeyCode.Return) && !turn.Chosen(me) && turn.Ready==ready,
                        "Enter without focus previews before spending a turn");
                    yield return end;
                    VisibleLines("Enter로 확정");
                    VisibleLines(PickRule);
                    CheckThat(raisedCard==0 && Browsing(turn),"first keyboard card highlighted");
                    CheckThat(BrowseTickets(k=>k==KeyCode.Return) && turn.Picks[me]==5,"keyboard stamp");
                } else {
                    SimpleClick(TurnButtons[scene]);
                    CheckThat(turn.Picks[me]==5+scene,"card stamp "+scene);
                }
                CheckThat(!StampTurn(6),"no double stamp");
                // The other three employees stamp at ticks 3, 6 and 9.
                // Picking stays true while the local ticket is locked.
                int submitted=turn.Id;
                yield return end;
                VisibleLines("선택 완료");
                CheckThat(!options.Exists(c=>c.Active && System.Array.IndexOf(TurnButtons,c.Id)>=0),"locked while crew votes");
                CheckThat(orderCaption==null && orderGesture==null,"no order during choice");
                bool hit=false,shown=false,spinning=false;
                int seen=0;
                for(int tickIndex=0;tickIndex<1500 && InFight;tickIndex++) {
                    StepPractice(local);
                    turnJournal.Observe(game);
                    if(!InFight) break;
                    if(!spinning && turn.Step==TurnStep.Spinning) {
                        yield return end;
                        CheckThat(orderCaption==null && orderGesture==null,"no order before draw");
                        for(int i=0;i<game.Count;i++) VisibleLines(Gestures[turn.Picks[i]-5]);
                        if(scene==0) Shot("banter-reveal");
                        spinning=true;
                    }
                    bool normal=turn.Step==TurnStep.Showing && turn.Kind==Surprise.Normal && !GoldTicket.Applies(turn);
                    if(!shown && turn.Step==TurnStep.Showing && (normal || game.Now-turn.At>=6)) {
                        yield return end;
                        CheckThat(SimpleFight && !options.Exists(c=>System.Array.IndexOf(TurnButtons,c.Id)>=0),"cards put away");
                        if(normal) {
                            CheckOrder(turn,turn.Order[0]);
                            early++;
                        } else CheckThat(orderCaption==null,"let special reveals take the stage");
                        Shot("simple-reveal"+scene);
                        shown=true;
                    }
                    if(game.Picking && game.Turn.Id!=submitted) {
                        yield return end;
                        SimpleCards();
                        if(pastLink) {
                            CheckMoment(ShowMoment);
                            if(histories==0 && momentIndex<0 && MyCardChain()<0)
                                CheckThat(ReviewKeys(k=>k==KeyCode.UpArrow),"Up to all on quiet turns");
                            else SimpleClick("turnPast");
                            yield return end;
                            CheckThat(PinnedReview && turnJournal.Shares && !detailedBattle,"open all players");
                            CheckThat(SimpleFight && !options.Exists(c=>c.Id=="turnRecord" || c.Id=="nightSheet" ||
                                c.Id=="turnPace" || c.Id=="turnDetails" || c.Id=="turnPast"),"one review at a time");
                            for(int i=0;i<4;i++)
                                CheckThat(SimpleTarget(TurnButtons[i])==TicketBounds(i),"keep card "+i+" in place");
                            VisibleLines("다음 동작 선택");
                            CheckSimpleShares();
                            if(histories==0) {
                                // The first coin hit costs eight, then a seal gives
                                // two back. Both belong to the opponent's turn.
                                CheckThat(turn.Team[0]==-6 && turn.Hits[0]==2,"opening coin and apology");
                                VisibleLines("피해 -8");
                                VisibleLines("회복 +2");
                                Shot("simple-past");
                                yield return CheckReviewControls();
                                SimpleClick("turnRecap");
                                yield return end;
                                CheckThat(PinnedReview && !turnJournal.Shares && turnJournal.Selected<0,"full hit list");
                                SimpleClick("turnShares");
                                yield return end;
                                CheckThat(PinnedReview && turnJournal.Shares && !game.Turn.Chosen(me),"return to rows");
                            }
                            int best=0;
                            for(int j=1;j<=game.Count;j++)
                                if((best==0 || turn.Hits[j]>turn.Hits[best]) &&
                                    options.Exists(c=>c.Active && c.Id==ShareIds[j])) best=j;
                            var seat=options.Find(c=>c.Active && best>0 && c.Id==ShareIds[best]);
                            CheckThat(seat!=null,"recorded player in this turn");
                            SimpleClick(seat.Id);
                            yield return end;
                            CheckThat(PinnedReview && turnJournal.Selected>=0 && !game.Turn.Chosen(me),"review one player without choosing");
                            if(histories==0) Shot("simple-chain");
                            CheckPlayback("simple-play"+scene,true);
                            if(histories==0) {
                                int index=turnJournal.Selected,at=game.Now;
                                SimpleClick("turnPhotoAll");
                                yield return end;
                                CheckThat(turnJournal.Selected==index && !turnJournal.ChainOnly,"keep this hit when widening");
                                SimpleClick("turnPhoto");
                                yield return end;
                                CheckThat(!turnJournal.Shares && turnJournal.Selected<0 && PinnedReview,"open full list");
                                SimpleClick("turnShares");
                                yield return end;
                                CheckThat(turnJournal.Shares && !game.Turn.Chosen(me) && game.Now==at,
                                    "return to rows without voting");
                                Debug.Log("FESTIVAL_PHOTO_BAR_OK filter=1 hits=1 rows=1 submitted=0");
                            }
                            SimpleClick("turnPhotoClose");
                            yield return end;
                            CheckThat(SimpleFight && !turn.Chosen(me),"past to next pick");
                            if(histories==0) Shot("simple-next");
                            histories++;
                        }
                        break;
                    }
                    if(game.Latest==null || game.Latest.At<turn.At || turn.Step!=TurnStep.Acting ||
                        game.Now-game.Latest.At!=HitBeat.Flight || game.Latest.Cause==Technique.Overtime) continue;
                    yield return end;
                    CheckThat(SimpleFight && !options.Exists(c=>System.Array.IndexOf(TurnButtons,c.Id)>=0),"no action buttons during hit");
                    int visibleSeat=visibleTurn.Owner;
                    CheckThat(visibleSeat>=-1,"visible contact has an owner");
                    CheckOrder(turn,visibleSeat);
                    int mask=1<<(visibleSeat+1);
                    if((seen&mask)==0) {
                        seen|=mask;
                        orders++;
                        if(visibleSeat==me) Shot("simple-mine"+scene);
                    }
                    if(effectLabel!=null) {
                        VisibleLines(effectLabel);
                        CheckThat(!effectLabel.Contains("%"),"show the equipment effect only");
                    }
                    if(headlineShown!=null) {
                        contacts++;
                        if(!hit) firstContacts++;
                    }
                    if(hit) continue;
                    Shot("simple-hit"+scene);
                    hits++;
                    hit=true;
                }
                ticketPointer=null;
            }
            CheckThat(early>0 && orders>=12,"four-tick reveal and live order coverage "+early+"/"+orders);
            CheckThat(followed>0,"at least one public chain");
            Debug.Log("FESTIVAL_REPLY_OK links="+followed+" changed="+otherSeat);
            Debug.Log("FESTIVAL_ORDER_OK reveals="+early+" seats="+orders+" contacts="+contacts);
            yield return CheckHighlightPhoto();
            yield return CheckSimpleDraws();
            yield return SimpleRooms();
            CheckThat(momentChecks>0,"a highlight in a real turn");
            Debug.Log("FESTIVAL_LAST_MOMENT_OK opened="+momentChecks);
            CheckThat(playbackCount>=5 && playbackContacts>playbackCount && playbackLongest>=2,"ordinary, joint and online playback");
            Debug.Log("FESTIVAL_PHOTO_PLAY_OK chains="+playbackCount+" contacts="+playbackContacts+
                " longest="+playbackLongest+" replays="+(playbackCount*2));
            Debug.Log("FESTIVAL_SIMPLE_READERS_OK rooms=3 extensions=3 ready=6 undo=3");
            CheckThat(cards==12 && hits==3 && histories==3 && firstContacts>0,"selection, history and visible hit");
            Debug.Log("FESTIVAL_SIMPLE_OK scenes=3 rooms=3 cards="+cards+" history="+histories+" hits="+hits+" firstContacts="+firstContacts);
        }
    }
}
#endif
