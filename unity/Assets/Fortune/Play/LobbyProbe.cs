#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Count a presented impact once, including when several network
        // snapshots are drained before the next draw. Ignore old reports
        // after a rejoin and the deliberate slow replay of the final chain.
        int strikeAt=-1,strikeNumber=-1,roomDamage,fastDamage,noWindup,noStop,fastNoStop,staleDamage,rawSkip,restored;
        int alreadyLanded,keptFlight,splitLaunch,launchCandidates,thirdLaunch;
        int finishingContacts,lateFinishes,splitFinish;
        int arrivalTick=-1,arrivalIndex,arrivalRun,arrivalAge,arrivalStep;
        int staleAtResume,noLeadAtResume,lateArrival,latePresentation,lateHolds;
        bool arrivalResumed;
        int firstFrameMs,packetGapMs;
        bool eligibleLead;
        void TrackStrikeReport(Report report,bool resume)
        {
            var next=report.State;
            var h=next?.Latest;
            if(h==null || h.Delta>=0 || !report.Playing) return;
            if(!resume && arrivalRun==report.Run && arrivalTick==h.At && arrivalIndex==next.Hits.Count-1) return;
            arrivalRun=report.Run;
            arrivalTick=h.At;
            arrivalIndex=next.Hits.Count-1;
            arrivalResumed=resume;
            arrivalAge=next.Now-h.At;
            arrivalStep=game==null?0:next.Now-game.Now;
            firstFrameMs=Mathf.RoundToInt(Time.unscaledDeltaTime*1000);
            packetGapMs=Mathf.RoundToInt((Clock-reportAt)*1000);
            eligibleLead=arrivalAge>=HitBeat.Flight && !resume && game!=null && room!=null &&
                FirstReportTick(report,0)>0;
        }

        // Compare the old extrapolation and the new one at receipt of
        // the same packet. A discarded or late report is not a recovery.
        void CheckRoomFlight(Frame next,float shown)
        {
            var h=next.Latest;
            if(h==null || h.Delta>=0 || game.Latest?.At==h.At || game.Phase!=Phase.Fight ||
                next.Phase!=Phase.Fight || ShowingHistory || next.Now>=h.At+HitBeat.Flight) return;
            float raw=game.Now+Mathf.Clamp((Clock-displayAt)*Frame.Rate,0,ReportWindow)*DisplayRate;
            float contact=h.At+HitBeat.Flight;
            if(raw>=contact && shown<contact) keptFlight++;
        }
        bool sawWindup,sawContact;
        float latestContact;
        int firstFlights;
        void ReadRoomImpact(HitBeat beat)
        {
            if(!network || room==null || !beat.Damaging || beat.Recap || ShowingHistory ||
                game.Picking || beat.Age>16) return;
            if(strikeAt!=beat.Hit.At || strikeNumber!=beat.Index) {
                strikeAt=beat.Hit.At;
                strikeNumber=beat.Index;
                sawWindup=sawContact=false;
            }
            if(!beat.Landed) {
                if(!sawWindup && arrivalFlight>0) firstFlights++;
                sawWindup=true;
                return;
            }
            if(sawContact) return;
            sawContact=true;
            bool resumed=arrivalResumed && arrivalTick==strikeAt && arrivalIndex==beat.Index;
            if(beat.Age>5) {
                staleDamage++;
                if(beat.LateContact) lateHolds++;
                if(resumed) staleAtResume++;
                else if(staleDamage<=5) Debug.Log("FESTIVAL_STALE_HIT first="+arrivalAge+" step="+arrivalStep+
                    " age="+beat.Age+" end="+beat.Finisher+" cause="+beat.Hit.Cause+" rate="+DisplayRate+
                    " windup="+sawWindup+" held="+beat.LateContact+" frameMs="+Mathf.RoundToInt(Time.unscaledDeltaTime*1000));
                return;
            }
            roomDamage++;
            if(beat.Finisher) {
                finishingContacts++;
                if(!sawWindup) lateFinishes++;
            }
            bool fast=DisplayRate>1;
            if(fast) fastDamage++;
            if(!sawWindup) {
                noWindup++;
                if(resumed) noLeadAtResume++;
                else if(arrivalAge>=HitBeat.Flight) lateArrival++;
                else latePresentation++;
                if(noWindup<=6) Debug.Log("FESTIVAL_LEAD_MISS resumed="+resumed+
                    " first="+arrivalAge+" step="+arrivalStep+" draw="+(game.Now-strikeAt)+
                    " age="+beat.Age+" last="+beat.Finisher+" frameMs="+firstFrameMs+
                    " gapMs="+packetGapMs+" eligible="+eligibleLead);
                if(game.Now>=beat.Hit.At+HitBeat.Flight) alreadyLanded++;
            }
            if(beat.Age>beat.Freeze) {
                rawSkip++;
                if(beat.Motion==0) restored++;
            }
            if(beat.Motion>0) {
                noStop++;
                if(fast) fastNoStop++;
                if(noStop<=5) Debug.Log("FESTIVAL_CONTACT_MISS first="+arrivalAge+" step="+arrivalStep+
                    " age="+beat.Age+" contact="+beat.ContactAge+" end="+beat.Finisher+" cause="+beat.Hit.Cause+
                    " rate="+DisplayRate+" resumed="+resumed);
            }
            latestContact=Mathf.Max(latestContact,beat.Age);
        }

        int springRun=-1,springRoll=-1,roomSprings,fastSprings,roomPlungers;
        void ReadRoomSpring()
        {
            if(!network || room==null || !room.Playing || screenView!=null) return;
            CheckThat(room.Run!=springRun || game.Roll!=springRoll,"repeated spring in one room action");
            CheckThat(visibleTurn.Preparing && visibleTurn.Receiver< -1 && game.Partner<0 &&
                game.Cause==Technique.Basic && feedback==2,"spring belongs to one hidden basic move");
            springRun=room.Run;
            springRoll=game.Roll;
            roomSprings++;
            if(DisplayRate>1) fastSprings++;
        }

        int meterLinkFrames,meterFastFrames,meterFlightFrames,meterReadyFrames,meterLandFrames;
        void ReadRoomMeter(HitBeat beat,bool pairing)
        {
            if(!network || room==null || !room.Playing || screenView!=null || Replay ||
                string.IsNullOrEmpty(kind) || kind!="host" && !kind.StartsWith("guest")) return;
            if(pairing) {
                int seats=(1<<visibleTurn.Actor)|(1<<visibleTurn.Partner);
                CheckThat(linkedSeats==seats && visibleTurn.Receiver< -1 &&
                    beat.Charge==game.Capacity &&
                    (game.Turn.Step==TurnStep.Acting || game.Turn.Step==TurnStep.Landing) &&
                    shownMeterPair==DuoId(visibleTurn.Actor,visibleTurn.Partner),
                    "room pair marks precede contact");
                if(!visibleTurn.Preparing) meterFlightFrames++;
                if(DisplayRate>1) meterFastFrames++;
                meterLinkFrames++;
            } else {
                CheckThat(linkedSeats==0 && shownMeterPair<0,"retired room meter");
                if(beat.Caption && beat.Hit.Partner>=0) meterLandFrames++;
                if(game.Picking && beat.Charge==game.Capacity) meterReadyFrames++;
            }
        }

        void RoomImpactReport()
        {
            if(meterLinkFrames+meterReadyFrames+meterLandFrames>0)
                Debug.Log("FESTIVAL_ROOM_DUET_METER linked="+meterLinkFrames+" fast="+meterFastFrames+
                    " flight="+meterFlightFrames+" ready="+meterReadyFrames+" spent="+meterLandFrames);
            if(roomPlungers>0) Debug.Log("FESTIVAL_ROOM_SPRING frames="+roomPlungers+
                " cues="+roomSprings+" fast="+fastSprings);
            if(roomDamage==0) return;
            Debug.Log("FESTIVAL_ROOM_IMPACTS count="+roomDamage+" accelerated="+fastDamage+
                " noLead="+noWindup+" noStop="+noStop+" fastNoStop="+fastNoStop+
                " stale="+staleDamage+" maxFirstAge="+latestContact+" raw="+rawSkip+" fixed="+restored+
                " late="+alreadyLanded+" ahead="+(noWindup-alreadyLanded)+" kept="+keptFlight+" split="+splitLaunch+
                " finishes="+finishingContacts+" noFinalLead="+lateFinishes+" splitFinish="+splitFinish+
                " oldOnReturn="+staleAtResume+" noLeadOnReturn="+noLeadAtResume+
                " arrivedLate="+lateArrival+" presentedLate="+latePresentation+" triple="+thirdLaunch+" firstFlights="+firstFlights+" lateHolds="+lateHolds);
        }

        IEnumerator SetRoomPace()
        {
            if(!int.TryParse(Arg("pace"),out int target) || target==0) yield break;
            CheckThat(BattlePace.Valid(target) && room.PaceRules,"room speed negotiated");
            bool host=kind=="host";
            var end=new WaitForEndOfFrame();
            float deadline=Clock+15;
            if(host) {
                CheckThat(room.Pace==0,"ordinary speed by default");
                for(int i=1;i<=target;i++) {
                    Select("roomSpeed");
                    while(room.Pace!=i) {
                        yield return end;
                        CheckThat(Clock<deadline && page==Page.Lobby,"host sets pace "+i);
                    }
                }
            }
            while(room.Pace!=target) {
                yield return end;
                CheckThat(Clock<deadline && page==Page.Lobby,"receiving room pace");
            }
            yield return end;
            CheckThat(options.Exists(x=>x.Id=="roomSpeed" && x.Active==host),"speed belongs to host");
            int seen=0;
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled || label.text!=notice) continue;
                float y=-label.rectTransform.anchoredPosition.y;
                CheckThat(y>=663 && y<=724 && label.cachedTextGenerator.lineCount==1 &&
                    label.cachedTextGenerator.fontSizeUsedForBestFit>=20,"speed notice clear of buttons");
                seen++;
            }
            CheckThat(seen==1 && notice.Contains(PaceLabel(target)),"one current speed notice");
            Shot("speed");
        }

        // Disconnect after two ordinary attacks or a confirmed knockout.
        // An opening ticket can leave a side at one HP. A timeout pick
        // does not count as an acknowledged input from that seat.
        static bool ObservedRoomOpening(Frame s)
        {
            if(s==null || Array.Exists(s.Players,p=>p.Inputs<1)) return false;
            if(s.Phase==Phase.Fight) return s.BasicCount>=2;
            var h=s.Latest;
            return s.Phase==Phase.Replay && s.Stage==0 && s.Turn!=null &&
                h!=null && h.At==s.Since && h.Delta<0 &&
                (h.To<0?s.Enemy==0 && s.Team>0:s.Team==0 && s.Enemy>0);
        }

        void CheckRoomOpenings()
        {
            // Ordinary play, one-hit win, one-hit loss, and a loss to
            // the second hit. Run the win once more with a missing stamp.
            void Run(uint seed,int basic,int outcome,bool missing=false)
            {
                var round=new Match(seed,0,1,2,3).WithTurns(true);
                var s=round.State;
                int guard=1200;
                while(--guard>0 && (s.Phase==Phase.Draw || s.Phase==Phase.Fight && s.BasicCount<2)) {
                    CheckThat(!ObservedRoomOpening(s),"wait for a real first exchange");
                    if(s.Picking && s.Turn.Ready==0)
                        for(int i=0;i<(missing?3:4);i++) CheckThat(round.Stamp(i,s.Turn.Id,7),"first-turn card");
                    round.Tick();
                }
                CheckThat(guard>0 && s.BasicCount==basic && (outcome==0?s.Phase==Phase.Fight:
                    s.Phase==Phase.Replay && (outcome>0?s.Enemy==0:s.Team==0)) &&
                    ObservedRoomOpening(s)==!missing,"first room exchange "+seed+" missing="+missing);
                if(missing) CheckThat(s.Turn.TimedOut==8 && s.Players[3].Inputs==0,"timeout is not a player stamp");
            }
            Run(1,2,0);
            Run(27,1,1);
            Run(0x31415927u,1,-1);
            Run(483,2,-1);
            Run(27,1,1,true);
            Debug.Log("FESTIVAL_ROOM_OPENINGS_OK ordinary=1 win=1 loss=2 missing=1");
        }

        IEnumerator CheckLiveSummary()
        {
            if(game.Turn==null || !game.Picking || game.Turn.Chosen(me) || !room.PaceRules || room.Pace==0) yield break;
            bool prior=automatic;
            automatic=false;
            var end=new WaitForEndOfFrame();
            bool compact=SimpleFight && !OnNight && game.Turn.Number==1;
            if(!OnNight && game.Turn.Number==1) {
                bool wasCoaching=coaching,wasShowing=showHands;
                coaching=showHands=true;
                yield return end;
                // Check the default view before inspecting the optional seat
                // strip. Expanding it must never submit one of the four cards.
                if(compact) {
                    SimpleCards();
                    VisibleLines(ReadyCount(game.Turn)+"   ·   "+game.Turn.Seconds+"초");
                    Shot("simple-online");
                    Select("turnDetails");
                    yield return end;
                    CheckThat(detailedBattle && game.Picking && !game.Turn.Chosen(me),"room details without a pick");
                }
                CheckEntrySeats(game.Turn);
                CheckStripLabel(trayClock,ChoiceClock(game.Turn,me,out bool live));
                CheckThat(live,"local turn clock");
                Shot("first-pick");
                Debug.Log("FESTIVAL_FIRST_PICK_OK people="+game.Count+" ready="+game.Turn.Ready);
                coaching=wasCoaching;
                showHands=wasShowing;
            }
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && guidePage==GuidePage.Summary && game.Picking,"live odds overview");
            CheckStripLabel(summaryClock,ChoiceClock(game.Turn,me,out bool due));
            CheckThat(due,"online countdown for my turn");
            Shot("summary-live");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && game.Picking && !game.Turn.Chosen(me),"reading does not choose");
            // Leave the other tickets open until each client has drawn the
            // host's check mark. The host alone should see their chosen card.
            if(!OnNight && !internet && room.Pace==2 && Arg("full")!="yes") {
                bool wasCoaching=coaching,wasShowing=showHands;
                coaching=showHands=true;
                focusMouse=false;
                browseTurn=-1;
                if(me==0) {
                    int ready=game.Turn.Ready;
                    CheckThat(StampTurn(8),"host locks one ticket");
                    // Inspect the outgoing frame before polling the room again.
                    ui.Begin(); PaintPage();
                    CheckThat(!game.Turn.Chosen(me) && game.Turn.Ready==ready &&
                        trayTask.text=="보내는 중…" && entryKeys[3].text=="내 선택" &&
                        (readySeats&1)==0 && !StampTurn(5),"unconfirmed stamp remains private");
                    Debug.Log("FESTIVAL_FIRST_PENDING_OK host=1 confirmed=0");
                }
                float limit=Clock+4;
                do {
                    yield return end;
                    CheckThat(game.Picking && Clock<limit,"host stamp reached crew");
                } while(!game.Turn.Chosen(0));
                var turn=game.Turn;
                bool mine=me==0;
                CheckThat((readySeats&1)!=0 && turn.Chosen(me)==mine &&
                    options.FindAll(c=>c.Active && System.Array.IndexOf(TurnButtons,c.Id)>=0).Count==(mine?0:4),
                    "host locks only the host controls");
                CheckStripLabel(trayClock,mine?"동료 대기   "+turn.Seconds+"초":ChoiceClock(turn,me,out _));
                CheckStripLabel(trayTask,mine?"선택 완료":"동작 하나 선택");
                string readyText="준비  "+turn.Ready+" / "+game.Count+"명";
                CheckStripLabel(mine?trayNote:pickQueueText,readyText);
                if(!mine) CheckStripLabel(trayNote,"네 장 모두 확률은 같아");
                CheckPrivateTicket(mine?3:-1);
                CheckThat(mine?raisedCard==3:raisedCard<0 && cast[0].Pose==0,
                    "host rehearses privately before shared reveal");
                Shot("first-lock");
                Debug.Log("FESTIVAL_FIRST_LOCK_OK mine="+mine+" people="+game.Count);
                coaching=wasCoaching;
                showHands=wasShowing;
            }
            if(compact) {
                Select("turnDetails");
                yield return end;
                CheckThat(SimpleFight,"return to four cards during a live match");
                if(game.Picking && !game.Turn.Chosen(me)) SimpleCards();
                Debug.Log("FESTIVAL_LIVE_CARDS_OK players="+game.Count+" seat="+me);
            }
            automatic=prior;
            Debug.Log("FESTIVAL_LIVE_SHEET_OK night="+OnNight);
        }

        void CheckRoomPace()
        {
            int.TryParse(Arg("pace"),out int speed);
            CheckThat(room.Pace==speed && !SpeedControl && !PaceKeys(k=>k==KeyCode.Equals) &&
                !options.Exists(c=>c.Id=="turnPace" || c.Id=="roomSpeed"),"no private speed control");
            if(speed!=0) {
                CheckThat(room.PaceRules && DisplayRate==BattlePace.Rate(game,speed),"use common time");
                Debug.Log("FESTIVAL_PACE_OK pace="+speed+" owner="+(me==0)+" step="+game.Turn.Step);
            }
        }

        string InspectLobby(int offers,int ready,out int size)
        {
            string prompt=null;
            int incoming=0,punched=0;
            size=99;
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled) continue;
                var point=label.rectTransform.anchoredPosition;
                if(-point.y>=676 && -point.y<=711) {
                    prompt=label.text;
                } else if(-point.y>=589 && -point.y<=614) {
                    int hero=(int)((point.x-78)/368);
                    if(label.text=="교환 수락") incoming|=1<<hero;
                    if(label.text=="준비 완료") punched|=1<<hero;
                } else continue;
                size=Math.Min(size,label.cachedTextGenerator.fontSizeUsedForBestFit);
                CheckThat(label.cachedTextGenerator.lineCount==1 && size>=20,"one readable trade row");
            }
            CheckThat(prompt!=null && incoming==offers && punched==ready,"keyed ticket on the right character");
            return prompt;
        }

        UnityEngine.UI.Text roomCodeLabel,copyLabel,roomReadyLabel,roomPromptLabel;

        IEnumerator CheckRoomCode(Seat[] seats)
        {
            var end=new WaitForEndOfFrame();
            bool oldInternet=internet;
            internet=true;
            room.RandomLevel=room.NewRules=room.GoldRules=room.PaceRules=true;
            string key=room.Code,copied=null;
            int views=0;
            for(int n=1;n<=4;n++) {
                room.Seats=new ArraySegment<Seat>(seats,0,n).ToArray();
                room.Expedition=n%2==1;
                room.Shelf=room.Expedition?3:0;
                for(int count=0;count<=n;count++) {
                    for(int i=0;i<n;i++) seats[i].Ready=i<count;
                    yield return end;
                    var button=options.Find(c=>c.Id=="copy");
                    CheckThat(button!=null && button.Active && button.Bounds.Contains(new Vector2(93,154)) &&
                        button.Bounds.Contains(new Vector2(1074,173)) && options[0].Id=="ready" &&
                        options[focus].Id=="ready","code and copy label share one button, ready remains first");
                    CheckStripLabel(roomCodeLabel,"ABCD-2345-WXYZ");
                    CheckStripLabel(copyLabel,"Ctrl+C   복사");
                    CheckStripLabel(roomReadyLabel,"준비   "+count+" / "+n+"명");
                    CheckStripLabel(roomPromptLabel,roomPromptLabel.text);
                    CheckThat(LobbyApprovalCurrent && options.Exists(c=>c.Id=="shiftMenu")==room.Expedition,
                        "approval and mode control follow the displayed lobby");
                    if(count==0) CheckLobbyLabels(true,false);
                    string expected=n==1?"방 코드를 보내":count==n?"전원 준비":count+1==n?seats[count].Name:"모두 준비";
                    CheckThat(roomPromptLabel.text.Contains(expected) &&
                        roomPromptLabel.text.Contains("방장이 나가면 방이 닫힙니다."),"ready prompt "+n+"/"+count);
                    if(n==1 && count==0) Shot("lobby-invite");
                    if(n==4 && count==3) {
                        int active=seats[count-1].Hero;
                        float start=punchedAt[active];
                        CheckThat(start>=0 && punchedAt[seats[count].Hero]<0,"punch belongs to hero, not seat");
                        yield return end;
                        CheckThat(punchedAt[active]==start,"same report never retriggers punch");
                        Shot("lobby-punch");
                        while(Clock-start<.4f) yield return end;
                        Shot("lobby-one-left");
                    }
                    views++;
                }
            }
            string original=seats[3].Name;
            seats[3].Name=seats[0].Name;
            seats[3].Ready=false;
            yield return end;
            CheckThat(roomPromptLabel.text.StartsWith("2번 해나 준비 대기 중"),"last player by lobby card, not seat");
            Shot("lobby-paired");
            seats[3].Name=original;
            seats[3].Ready=true;
            seats[0].Ready=false;
            yield return end;
            CheckThat(punchedAt[seats[0].Hero]<0,"withdrawn stamp");
            CheckThat(ReadyPose(true,.13f,2,out float apex)==4 && Mathf.Abs(apex-14)<.01f &&
                ReadyPose(true,.2f,2,out _)==5 && ReadyPose(true,.38f,2,out float rest)==2 && rest==0 &&
                ReadyPose(true,.13f,1,out float quiet)==2 && quiet==0 &&
                ReadyPose(true,.13f,0,out float none)==2 && none==0 &&
                ReadyPose(false,.13f,2,out float idle)==0 && idle==0,"three poses with quiet alternatives");
            CheckThat(roomPromptLabel.text.StartsWith("나만 준비"),"I am the last to ready");
            Shot("lobby-just-me");
            CheckThat(CopyChord(k=>k==KeyCode.C,k=>k==KeyCode.LeftControl) &&
                CopyChord(k=>k==KeyCode.C,k=>k==KeyCode.RightControl) &&
                !CopyChord(k=>k==KeyCode.C,k=>false) && !CopyChord(k=>k==KeyCode.V,k=>true),"copy shortcut");
            CopyInvitation(text=>copied=text);
            yield return end;
            CheckStripLabel(copyLabel,"복사 완료");
            CheckThat(copied=="ABCD-2345-WXYZ" && Wire.ReadInvite(copied,out var raw) && raw==key,
                "formatted invitation round trip");
            Shot("lobby-copied");
            void Blocked()
            {
                CheckThat(!CopyChord(k=>true,k=>true),"no lobby shortcut behind overlays or with a bad code");
                CopyInvitation(_=>CheckThat(false,"copy must remain blocked"));
            }
            Activate("shiftMenu"); yield return end;
            CheckThat(!shiftOpen && !options.Exists(c=>c.Id.StartsWith("shift")),"no mode shortcut in a normal match");
            room.Expedition=room.SignalRules=room.ClauseRules=true;
            room.Shelf=3;
            yield return end;
            Select("shiftMenu"); yield return end;
            Blocked();
            Select("shiftMenu"); yield return end;
            menu=true; Blocked(); menu=false;
            room.Code="123"; Blocked();
            room.Code=key;
            internet=false;
            CheckThat(!CopyChord(k=>true,k=>true),"leave LAN shortcuts alone");
            internet=oldInternet;
            copiedCodeUntil=0;
            room.RandomLevel=room.NewRules=room.GoldRules=room.PaceRules=false;
            room.SignalRules=room.ClauseRules=false;
            foreach(var seat in seats) seat.Ready=false;
            room.Seats=seats;
            room.Expedition=false;
            room.Shelf=0;
            focus=0;
            yield return end;
            Debug.Log("FESTIVAL_ROOM_CODE_OK views="+views+" chord=2 protected=3 roundtrip=1 poses=3");
        }

        void CheckLobbyLabels(bool random,bool unscored)
        {
            bool difficulty=false,warning=false;
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled || label.color.a<.5f) continue;
                string text=label.text.Replace(" ","");
                CheckThat(!text.Contains("탈출률") && !text.Contains("승률") && !text.Contains("평균시간") &&
                    !text.Contains("예상시간") && !text.Contains("%"),"no forecasts in the lobby: "+text);
                if(text.Contains("난이도랜덤") || text.Contains("난이도고정")) {
                    CheckThat(random?text.Contains("난이도랜덤"):text.Contains("난이도고정") &&
                        text.Contains(Shift.Names[room.Level].Replace(" ","")),"room difficulty: "+text);
                    CheckStripLabel(label,label.text);
                    difficulty=true;
                }
                if(text.Contains("기록·보상없음")) {
                    CheckThat(text.StartsWith(room.Party?"방송사고":"보스규칙"),"reward warning identifies the mode");
                    CheckStripLabel(label,label.text);
                    warning=true;
                }
            }
            CheckThat(difficulty && warning==unscored,"room difficulty and reward policy before ready");
        }

        void CheckLobbyModeSheet(bool broadcast,bool waiver)
        {
            CheckThat(shiftOpen && options.Count==4 && options.Exists(c=>c.Id=="shiftRegular" && c.Active==(broadcast || waiver)) &&
                options.Exists(c=>c.Id=="shiftBroadcast" && c.Active==broadcast) &&
                options.Exists(c=>c.Id=="shiftWaiver" && c.Active==waiver) &&
                options.Exists(c=>c.Id=="shiftMenu" && c.Active),"mode permissions and no underlying buttons");
            VisibleLines("특수 규칙");
            VisibleLines("특수 규칙을 켜면 기록과 보상이 남지 않습니다.");
            if(me!=0) {
                VisibleLines("방장만 설정을 바꿀 수 있습니다.");
                CheckThat(!options.Exists(c=>c.Active && c.Id!="shiftMenu") &&
                    options[focus].Id=="shiftMenu","guest can only close the mode sheet");
                MoveChoice(1);
                CheckThat(options[focus].Id=="shiftMenu","guest focus stays on close");
            }
        }

        IEnumerator CheckLobbyModes(Seat[] seats)
        {
            var end=new WaitForEndOfFrame();
            room.Seats=new[]{seats[0],seats[1]};
            seats[0].Ready=false;
            room.Expedition=room.RandomLevel=true;
            room.Shelf=3;
            yield return end;
            CheckThat(options.Exists(c=>c.Id=="pick1" && c.Active) &&
                options.Exists(c=>c.Id=="pick3" && c.Active),"two free passes");
            // A mixed room without support for difficulty always plays on standard.
            CheckLobbyLabels(false,false);
            Shot("lobby-pair");
            Select("shiftMenu"); yield return end;
            CheckLobbyModeSheet(false,false);
            Select("shiftMenu"); yield return end;

            // The last incompatible seat leaves. Even with Level still zero,
            // the change from standard to random needs a fresh display.
            room.NewRules=room.GoldRules=room.PaceRules=true;
            CheckThat(!LobbyApprovalCurrent,"unseen random policy blocks ready");
            yield return end;
            CheckLobbyLabels(true,false);
            CheckThat(LobbyApprovalCurrent,"random policy visible");

            // A legacy host may also report a fixed non-standard level.
            room.RandomLevel=false;
            room.Level=4;
            yield return end;
            CheckLobbyLabels(false,false);
            CheckThat(LobbyApprovalCurrent,"rendered lobby accepts ready");
            room.Level=0;
            CheckThat(!LobbyApprovalCurrent,"unseen level blocks ready");
            room.RandomLevel=room.StuntRules=room.MixRules=room.SignalRules=true;
            yield return end;
            CheckLobbyLabels(true,false);
            SimpleClick("shiftMenu"); yield return end;
            CheckLobbyModeSheet(true,false);
            room.CarryRules=room.TrafficRules=room.ClauseRules=true;
            yield return end;
            CheckLobbyModeSheet(true,true);
            Shot("lobby-modes");
            Select("shiftMenu"); yield return end;

            // Network updates arrive before input. Old button presses must not
            // acknowledge a new run, a different mode, or a reversed ready state.
            me=room.Self=1;
            selected=seats[me].Hero;
            yield return end;
            foreach(var change in new Action[]{
                ()=>room.Run++, ()=>room.Pace=2, ()=>seats[me].Ready=true, ()=>seats[me].Ready=false,
                ()=>room.Party=true, ()=>room.Party=false, ()=>room.Waiver=true, ()=>room.Waiver=false
            }) {
                change();
                CheckThat(!LobbyApprovalCurrent,"unseen lobby update blocks ready");
                yield return end;
                CheckThat(LobbyApprovalCurrent,"updated lobby accepts ready after display");
                CheckLobbyLabels(true,room.Party || room.Waiver);
                if(!room.Party && !room.Waiver) continue;
                Shot(room.Party?"lobby-guest-broadcast":"lobby-guest-waiver");
                Select("shiftMenu"); yield return end;
                CheckLobbyModeSheet(false,false);
                Select("shiftMenu"); yield return end;
                CheckThat(!shiftOpen && LobbyApprovalCurrent,"guest returns to the current lobby");
            }
            Debug.Log("FESTIVAL_LOBBY_MODES_OK fixed=2 random=1 guest=2 stale=10");
        }

        IEnumerator CheckLobbyTickets()
        {
            CheckThat(page==Page.Home && room==null && link==null,"empty lobby fixture");
            var end=new WaitForEndOfFrame();
            int oldSeat=me,oldPick=selected;
            var seats=new[]{
                new Seat { Hero=2,Name="초코맛핫도그",Online=true },
                new Seat { Hero=0,Name="한밤의솜사탕",Online=true },
                new Seat { Hero=3,Name="안전벨트매줘",Online=true },
                new Seat { Hero=1,Name="아이스팝콘왕",Online=true }
            };
            room=new Report { Seats=seats,Code="ABCD2345WXYZ" };
            network=true;
            me=0;
            selected=seats[me].Hero;
            Go(Page.Lobby);
            if(Arg("entrance")=="yes") yield return CheckRoomCode(seats);
            int smallest=99;
            // The three possible requesters have hero keys 1, 4 and 2, in that seat order.
            for(int m=0;m<8;m++) {
                int incoming=0,ready=0,count=0,last=0;
                for(int i=1;i<4;i++) {
                    var p=seats[i];
                    p.Want=(m&(1<<(i-1)))!=0?3:0;
                    p.Ready=p.Want==0 && i==2;
                    if(p.Ready) ready|=1<<p.Hero;
                    if(p.Want!=0) { incoming|=1<<p.Hero; count++; last=p.Hero+1; }
                }
                seats[0].Want=m==0?2:0;
                yield return end;
                string hint=InspectLobby(incoming,ready,out int size);
                smallest=Math.Min(size,smallest);
                for(int i=1;i<4;i++) {
                    var p=seats[i];
                    string key=(p.Hero+1)+"  "+Roster.Names[p.Hero]+"("+p.Name+")";
                    CheckThat(hint.Contains(key)==(p.Want!=0),"request follows the hero, not the seat");
                }
                CheckThat(hint.Contains(count==1?last+"번으로 교환 수락":count>1?"교환할 캐릭터 번호":"2번으로 취소"),
                    "accept one, choose between several, or cancel");
                if(m==0) Shot("lobby-sent");
                if(m==1) Shot("lobby-reply");
                if(m==7) Shot("lobby-three");
            }
            foreach(var p in seats) p.Want=0;
            seats[0].Ready=true;
            yield return end;
            CheckThat(InspectLobby(0,4,out _).Contains("준비를 취소") &&
                !options.Exists(c=>c.Id.StartsWith("pick") && c.Active),"ready locks swaps");
            if(Arg("entrance")=="yes") yield return CheckLobbyModes(seats);
            ExitRoom();
            me=oldSeat;
            selected=oldPick;
            yield return end;
            Debug.Log("FESTIVAL_LOBBY_OK masks=8 locked=1 fontMin="+smallest);
        }
    }
}
#endif
