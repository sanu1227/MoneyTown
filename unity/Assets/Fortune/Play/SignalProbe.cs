#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckFirstSheet(bool signing)
        {
            var end=new WaitForEndOfFrame();
            int before=game.Now;
            Select("turnGuide"); yield return end;
            CheckThat(guidePage==GuidePage.Summary && turnGuide,"first guaranteed event");
            CheckStripLabel(summaryNote,signing?"첫 턴에는 약관이 반드시 나와":"첫 턴에는 방송이 반드시 나와");
            CheckStripLabel(summaryWin,WinGuess());
            if(Trip.Leg==0) Shot(signing?"summary-contract":Trip.Boss?"summary-broadcast-boss":"summary-broadcast");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && before==game.Now,"close before first turn");
        }

        IEnumerator CheckCoveredSchedule(bool clause)
        {
            var end=new WaitForEndOfFrame();
            int tick=game.Now;
            yield return end;
            // During the draw the shortcut lives on the F2 sheet. The
            // in-arena schedule is only present before choosing a card.
            Select("turnGuide"); yield return end;
            Select(clause?"turnClauses":"turnSignals"); yield return end;
            CheckThat(turnGuide && WaitingForFace,"guide during the draw");
            if(clause) CheckThat(RevealLabels("서명 완료")==Trip.Leg,"do not sign the new clause early");
            else CheckThat(RevealLabels("방송 끝")==NightCatalog.Bits(Trip.StreetShows)+NightCatalog.Bits(Trip.BossShows)-1,
                "do not mark the current programme finished early");
            if(Trip.Leg==0 && Trip.Boss) Shot(clause?"covered-contract":"covered-show");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && game.Now==tick,"schedule keeps the paused turn");
        }

        IEnumerator CheckWaiver()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; feedback=2; selected=2;
            Select("nightHome"); yield return end;
            CheckThat(!WaiverOn && !ShowEnabled && ShowSetting,"ordinary tour");
            Select("shiftMenu"); yield return end;
            Select("shiftBroadcast"); yield return end;
            Select("shiftWaiver"); yield return end;
            CheckThat(WaiverOn && !ShowEnabled && shiftOpen,"one programme");
            Shot("contractMenu");
            Select("shiftMenu"); yield return end;
            Shot("waiverHome");
            Activate("shiftWaiver"); yield return end;
            CheckThat(!WaiverOn && !ShowEnabled,"waiver off");
            Activate("shiftWaiver"); yield return end;
            Select("nightSolo"); yield return end;
            CheckThat(WaiverOn && !ShowEnabled,"waiver in draft");
            Select("start"); yield return end;
            CheckThat(OnNight && Trip.Waiver && HasClauses && !Signing && !Trip.Scored,"waiver started");
            int played=0,hand=0,guard=92000,key=-1;
            while(game.Phase!=Phase.Result && --guard>0) {
                if(game.Phase==Phase.Draw && Trip.Key!=key) {
                    key=Trip.Key;
                    yield return end;
                    int limit=600;
                    while(prediction.Battles==0 && --limit>0) yield return end;
                    CheckThat(limit>0 && prediction.Battles>0 && Trip.Valid(game),"estimate "+key);
                    CheckThat(!Scheduled && Signing==Trip.Boss && Unread==6-Trip.Leg,"pending signatures");
                    if(Trip.Boss) {
                        Shot("bossOdds"+Trip.Leg);
                        yield return CheckFirstSheet(true);
                        Select("turnClauses"); yield return end;
                        CheckThat(turnGuide && clauseGuide,"check fine print");
                        Shot("bossTerms"+Trip.Leg);
                        Select("turnGuide"); yield return end;
                    }
                }
                if(game.Picking && game.Turn.Id!=hand) {
                    hand=game.Turn.Id;
                    if(Signing && Trip.Leg==5) {
                        yield return end;
                        CheckThat(Unread==1 && NextClause().EndsWith("확정"),"last draw guaranteed");
                        Shot("lastContract");
                        Select("turnClauses"); yield return end;
                        Select("turnClauses"); yield return end;
                        CheckThat(turnGuide && !clauseGuide,"ordinary odds from contract");
                        Select("turnGuide"); yield return end;
                    }
                }
                if(game.Turn.Step==TurnStep.Showing && Trip.Boss && game.Turn.Number==1 && game.Now==game.Turn.At)
                    yield return CheckCoveredSchedule(true);
                if(game.Turn.Step==TurnStep.Showing && Trip.Boss && game.Turn.Number==1 &&
                    game.Now-game.Turn.At==95) {
                    CheckThat(Trip.Valid(game) && game.Turn.Kind==Surprise.Clause &&
                        (played&(1<<(game.Turn.Stub-ClauseTicket.First)))==0,"new contract");
                    played|=1<<(game.Turn.Stub-ClauseTicket.First);
                    CheckThat(played==Trip.Signed && Unread==5-Trip.Leg,"no repetitions");
                    yield return end;
                    Shot("bossContract"+Trip.Leg);
                }
                if(Replay && Trip.Boss && game.Age==6) { yield return end; CheckThat(nightPaid==0,"no saving"); }
                StepPractice(local);
            }
            yield return end;
            CheckThat(guard>0 && Trip.Valid(game) && played==ClauseTicket.All && Trip.Signed==played &&
                Trip.PaidClauses==0 && Stamps.Clauses==0 && Notes.Shifts==0 && !journal.Settle(game,me),"complete waiver");
            Shot("waiverEnd");
            Select("turnGuide"); yield return end;
            Select("turnClauses"); yield return end;
            Shot("completedAgreements");
            Select("turnGuide"); yield return end;
            Select("turnCut"); yield return end;
            CheckThat(ComicOpen && comic.Length==4,"waiver comic");
            comicAt=Clock-4; yield return end;
            Shot("waiverComic");
            Select("turnCutBack"); yield return end;
            Select("again"); yield return end;
            CheckThat(Trip.Waiver && Trip.Signed==0 && Notes.Shifts==0 && !Trip.Party,"fresh waiver");
            Debug.Log("FESTIVAL_WAIVER_OK signs=6 recording=0 hands="+hand);
        }

        IEnumerator CheckBroadcasts()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            feedback=2; selected=1;
            Select("nightHome"); yield return end;
            CheckThat(!specialShow && ShowSetting && !ShowEnabled,"regular by default");
            Select("shiftMenu"); yield return end;
            Select("shiftBroadcast"); yield return end;
            CheckThat(ShowEnabled && shiftOpen,"change adventure programme");
            Shot("shift");
            Select("shiftMenu"); yield return end;
            Shot("ticket");
            Activate("shiftBroadcast"); yield return end;
            CheckThat(!ShowEnabled,"turn off");
            Activate("shiftBroadcast"); yield return end;
            Select("nightSolo"); yield return end;
            CheckThat(ShowEnabled,"show in draft");
            Select("start"); yield return end;
            CheckThat(OnNight && Trip.Party && HasSignals && Scheduled && !Trip.Scored,"show started");
            int observed=0,hand=0,guard=78000,at=-1,speakers=0;
            while(game.Phase!=Phase.Result && --guard>0) {
                if(game.Phase==Phase.Draw && at!=Trip.Key) {
                    at=Trip.Key;
                    yield return end;
                    int left=360;
                    while(prediction.Battles==0 && --left>0) yield return end;
                    CheckThat(left>0 && prediction.Battles>0 && Trip.Valid(game),"estimate "+at);
                    if(Trip.ShowSlot && (Trip.Leg==0 || Trip.Leg==5)) {
                        CheckThat(Scheduled && RemainingShows==6-Trip.Leg,"remaining "+at);
                        Shot("intro"+at);
                        yield return CheckFirstSheet(false);
                        Select("turnSignals"); yield return end;
                        CheckThat(signalGuide && turnGuide,"schedule");
                        Shot("list"+at);
                        Select("turnGuide"); yield return end;
                    }
                }
                if(game.Picking && game.Turn.Id!=hand) {
                    hand=game.Turn.Id;
                    if(Scheduled && at==0) {
                        yield return end;
                        Shot("ready");
                        Select("turnSignals"); yield return end;
                        Select("turnSignals"); yield return end;
                        CheckThat(turnGuide && !signalGuide,"regular odds from special");
                        Select("turnGuide"); yield return end;
                    }
                }
                var hit=game.Latest;
                if(game.Phase==Phase.Fight && game.Turn.Kind==Surprise.Signal && hit!=null &&
                    hit.Order==0 && hit.At==game.Now) {
                    turnJournal.Observe(game);
                    string title=TurnTable.Name(game,game.Turn.Stub);
                    CheckThat((DetailMove(hit)==title)==(hit.From>=0),"broadcast only rewrites employee cards");
                    speakers|=hit.From>=0?1:2;
                }
                if(game.Turn.Step==TurnStep.Showing && game.Now==game.Turn.At && Trip.ShowSlot && game.Turn.Number==1) {
                    CheckThat(game.Turn.Kind==Surprise.Signal && Trip.Valid(game),"scheduled show");
                    observed++;
                    yield return CheckCoveredSchedule(false);
                }
                if(Replay && game.Age==6 && Trip.Boss) { yield return end; CheckThat(nightPaid==0,"no saving"); }
                StepPractice(local);
            }
            yield return end;
            CheckThat(guard>0 && Trip.Valid(game) && Trip.StreetShows==63 && Trip.BossShows==63 && observed==12 &&
                Notes.Shifts==0 && !journal.Settle(game,me),"complete show");
            Shot("end");
            Select("turnGuide"); yield return end;
            Select("turnSignals"); yield return end;
            Shot("complete");
            Select("turnGuide"); yield return end;
            CheckThat(game.Turn.CutCount>0,"show mistakes");
            Select("turnCut"); yield return end;
            comicAt=Clock-4; yield return end;
            Shot("comic");
            Select("turnCutBack"); yield return end;
            Select("again"); yield return end;
            CheckThat(Trip.Party && Trip.StreetShows==0 && Notes.Shifts==0,"fresh special");
            CheckThat(speakers==3,"both sides of a broadcast "+speakers);
            Debug.Log("FESTIVAL_BROADCAST_OK street=6 boss=6 recording=0 hands="+hand);
        }
    }
}
#endif
