#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckBroadcasts()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            feedback=2; selected=1;
            Select("nightHome"); yield return end;
            CheckThat(!specialShow && ShowSetting && !ShowEnabled,"regular by default");
            Select("shiftMenu"); yield return end;
            Select("shiftBroadcast"); yield return end;
            CheckThat(ShowEnabled && shiftOpen,"change show from difficulty");
            Shot("shift");
            Select("shiftMenu"); yield return end;
            Shot("ticket");
            Select("shiftBroadcast"); yield return end;
            CheckThat(!ShowEnabled,"turn off");
            Select("shiftBroadcast"); yield return end;
            Select("nightSolo"); yield return end;
            CheckThat(ShowEnabled,"show in draft");
            Select("start"); yield return end;
            CheckThat(OnNight && Trip.Party && HasSignals && Scheduled && !Trip.Scored,"show started");
            int observed=0,hand=0,guard=78000,at=-1;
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
                if(game.Turn.Step==TurnStep.Showing && game.Now==game.Turn.At && Trip.ShowSlot && game.Turn.Number==1) {
                    CheckThat(game.Turn.Kind==Surprise.Signal && Trip.Valid(game),"scheduled show");
                    observed++;
                    yield return end;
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
            Debug.Log("FESTIVAL_BROADCAST_OK street=6 boss=6 recording=0 hands="+hand);
        }
    }
}
#endif
