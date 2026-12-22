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
        int staleAtResume,noLeadAtResume,lateArrival,latePresentation;
        bool arrivalResumed;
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
        void ReadRoomImpact(HitBeat beat)
        {
            if(!network || room==null || !beat.Damaging || beat.Recap || ShowingHistory ||
                game.Picking || beat.Age>16) return;
            if(strikeAt!=beat.Hit.At || strikeNumber!=beat.Index) {
                strikeAt=beat.Hit.At;
                strikeNumber=beat.Index;
                sawWindup=sawContact=false;
            }
            if(!beat.Landed) { sawWindup=true; return; }
            if(sawContact) return;
            sawContact=true;
            bool resumed=arrivalResumed && arrivalTick==strikeAt && arrivalIndex==beat.Index;
            if(beat.Age>5) {
                staleDamage++;
                if(resumed) staleAtResume++;
                else if(staleDamage<=5) Debug.Log("FESTIVAL_STALE_HIT first="+arrivalAge+" step="+arrivalStep+
                    " age="+beat.Age+" end="+beat.Finisher+" cause="+beat.Hit.Cause+" rate="+DisplayRate);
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
                    " age="+beat.Age+" last="+beat.Finisher);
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

        void RoomImpactReport()
        {
            if(roomDamage==0) return;
            Debug.Log("FESTIVAL_ROOM_IMPACTS count="+roomDamage+" accelerated="+fastDamage+
                " noLead="+noWindup+" noStop="+noStop+" fastNoStop="+fastNoStop+
                " stale="+staleDamage+" maxFirstAge="+latestContact+" raw="+rawSkip+" fixed="+restored+
                " late="+alreadyLanded+" ahead="+(noWindup-alreadyLanded)+" kept="+keptFlight+" split="+splitLaunch+
                " finishes="+finishingContacts+" noFinalLead="+lateFinishes+" splitFinish="+splitFinish+
                " oldOnReturn="+staleAtResume+" noLeadOnReturn="+noLeadAtResume+
                " arrivedLate="+lateArrival+" presentedLate="+latePresentation+" triple="+thirdLaunch);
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

        IEnumerator CheckLiveSummary()
        {
            if(game.Turn==null || !game.Picking || game.Turn.Chosen(me) || !room.PaceRules || room.Pace==0) yield break;
            bool prior=automatic;
            automatic=false;
            var end=new WaitForEndOfFrame();
            if(!OnNight && game.Turn.Number==1) {
                bool wasCoaching=coaching,wasShowing=showHands;
                coaching=showHands=true;
                yield return end;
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
                if(me==0) CheckThat(StampTurn(8),"host locks one ticket");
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
                CheckPrivateTicket(mine?3:-1);
                Shot("first-lock");
                Debug.Log("FESTIVAL_FIRST_LOCK_OK mine="+mine+" people="+game.Count);
                coaching=wasCoaching;
                showHands=wasShowing;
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
                CheckThat(hint.Contains(count==1?last+"번을 누르면":count>1?"바꿀 직원의 번호":"2번을 다시"),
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
            if(Arg("entrance")=="yes") {
                seats[0].Ready=false;
                room.Expedition=true;
                room.Shelf=3;
                room.Seats=new[]{seats[0],seats[1]};
                yield return end;
                CheckThat(options.Exists(c=>c.Id=="pick1" && c.Active) &&
                    options.Exists(c=>c.Id=="pick3" && c.Active),"two free passes");
                Shot("lobby-pair");
                Select("shiftMenu"); yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && options[focus].Id=="shiftMenu",
                    "no modern rates in old room");
                Shot("survey-old");
                Select("shiftMenu"); yield return end;
                room.NewRules=room.GoldRules=room.BonusRules=room.TandemRules=room.BandRules=room.ClauseRules=room.SignalRules=true;
                room.Pace=2;
                me=1;
                Select("shiftMenu"); yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && room.BonusRules && !room.ParadeRules,"pre-parade guest rates");
                CheckThat(System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("퍼레이드가 없는 방")),"explain different survey rules");
                Shot("survey-earlier");
                room.ParadeRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("수습반이 없는 방")),"pre-rescue guest rates");
                Shot("survey-before-rescues");
                room.RescueRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("리필이 없는 방")),"pre-drink guest rates");
                Shot("survey-before-drinks");
                room.DrinkRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("키링이 없는 방")),"pre-charm guest rates");
                Shot("survey-before-charms");
                room.CharmRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("피구가 없는 방")),"pre-dodge guest rates");
                Shot("survey-before-dodges");
                room.DodgeRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("퇴근 슛이 없는 방")),"pre-kick guest rates");
                Shot("survey-before-kicks");
                room.KickRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("야매 수리가 없는 방")),"pre-tune guest rates");
                Shot("survey-before-tunes");
                room.TuneRules=true;
                yield return end;
                CheckThat(!CanSurvey && !ShiftOwner && System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),
                    c=>c.isActiveAndEnabled && c.text.Contains("복권이 없는 방")),"pre-scratch guest rates");
                room.ScratchRules=true;
                yield return end;
                CheckThat(CanSurvey && !ShiftOwner && SurveySeats==2 && options[focus].Id=="shiftMenu" &&
                    !options.Exists(c=>c.Active && c.Id!="shiftMenu"),"guest only sees this room");
                CheckSurveyText();
                Shot("survey-pair");
                room.Seats=seats;
                yield return end;
                CheckThat(SurveySeats==4 && CurrentShift==0 && !SurveyAction("shiftParty3"),"follow roster");
                CheckSurveyText();
                Select("shiftMenu"); yield return end;
                me=0;
                room.Expedition=false;
                room.Seats=seats;
            }
            ExitRoom();
            me=oldSeat;
            selected=oldPick;
            yield return end;
            Debug.Log("FESTIVAL_LOBBY_OK masks=8 locked=1 fontMin="+smallest);
        }
    }
}
#endif
