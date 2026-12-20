#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using X=Sillyeok.NightTransfer;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckTransfers(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            int saved=feedback,visits=Notes.Shifts,casts=0,rare=0,contacts=0;
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup3"); yield return end;
            Select("turnFilmTransfers"); yield return end;
            CheckThat(transferList && ReelPages==1 && CurrentReel.Count==X.Count,"last train panel");
            Shot("transfer-list");
            for(int item=0;item<X.Count;item++) {
                int index=TurnSample.TransferStart+item;
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"transfer ticket");
                Select("turnFilmPick"+index); yield return end;
                int who=sample.Employee,start=game.Now;
                var k=Trip.Kits[who];
                CheckThat(game.Picking && sample.Transfer && !sample.Ribbon && Trip.Valid(game) &&
                    Trip.CanTransfer(who) && X.Denominator(k)==1 && k.Hand==2,"weapon alone "+item);
                Select("nightSeat"+who); yield return end;
                Select("nightSlot3"); yield return end;
                CheckThat(nightSeat==who && nightSlot==3 && !baseSkillView && !Trip.Transfer(who).Seen,"no outcome yet");
                if(item==1 || item==3) Shot("transfer-deck"+item);
                Select("nightTram"); yield return end;
                CheckThat(baseSkillView && game.Now==start,"inspect original skill "+item);
                if(item==1 || item==3) Shot("transfer-skill"+item);
                Select("nightTram"); yield return end;
                CheckThat(!baseSkillView && Trip.CanTransfer(who),"switch to transfers again "+item);
                Select("nightClose"); yield return end;
                feedback=item<4?item%3:2;
                Select(TurnButtons[index%4]);
                int guard=800,shown=0;
                while(!SampleFinished && --guard>0) {
                    local.Tick();
                    displayAt=Clock+115;
                    turnJournal.Observe(game);
                    var h=game.Latest;
                    if(h==null || h.At<=start) continue;
                    var a=Trip.Transfer(who);
                    if(!a.Seen || h.Root!=a.Root) continue;
                    if(h.Order>0) {
                        if(h.At==game.Now) {
                            contacts++;
                            if(X.Is(h.Source-1)) {
                                yield return end;
                                CheckThat(!a.Matches(h) && item>=X.Eject && h.Delta< -32 &&
                                    (h.To<0)==(item==X.Eject),"real ejection "+item);
                                rare++;
                                Shot("transfer-fly"+item);
                            }
                        }
                        if(X.Is(h.Source-1) && game.Now==h.At+4) { yield return end; Shot("transfer-impact"+item); }
                        continue;
                    }
                    if(h.At==game.Now) {
                        yield return end;
                        CheckThat(Trip.Valid(game) && headlineShown!=h && a.Matches(h),"no advance reveal "+item);
                    }
                    if(h.At+4!=game.Now) continue;
                    yield return end;
                    CheckThat(headlineShown==h && HasTram(h) && a.Result==item && h.From==who &&
                        !Trip.CanTransfer(who) && h.Drawn==k.Items[1]+1 && h.Tape==0,"transfer caption "+item);
                    Shot("transfer-hit"+item);
                    Select("nightSeat"+who); yield return end;
                    Select("nightSlot3"); yield return end;
                    CheckThat(nightSheet && nightSlot==3 && Trip.Transfer(who).Seen,"passenger on record "+item);
                    Shot("transfer-used"+item);
                    Select("nightClose"); yield return end;
                    shown++; casts++;
                }
                yield return end;
                CheckThat(guard>0 && shown==1 && Trip.Valid(game) && !Trip.Scored,"one transfer "+item);
                Shot("transfer-result"+item);
                if(item==X.Miss) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.TransferStart;
                    CheckThat(game.Picking && sample.Transfer && district==0 && sample.Index==index,"transfer loop");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && transferList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to passenger "+index);
            }
            if(whole) {
                Select("turnFilmTape"); yield return end;
                Select("turnFilmGroup0"); yield return end;
                Select("turnFilmRare"); yield return end;
            } else { Select("turnFilmBack"); yield return end; }
            feedback=saved;
            CheckThat(Notes.Shifts==visits && casts==6 && rare==2 && contacts>=7,"six unscored transfers");
            Debug.Log("FESTIVAL_TRANSFER_OK scenes=6 arrivals="+casts+" rare="+rare+" contacts="+contacts);
        }
    }
}
#endif
