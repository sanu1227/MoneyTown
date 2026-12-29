#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckRibbons(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            int saved=feedback,visits=Notes.Shifts,casts=0,pages=0,matches=0,adjusted=0,bonus=0;
            CheckThat(RibbonEffect(-4)=="피해 4" && RibbonEffect(3)=="회복 3" &&
                RibbonEffect(0)=="체력 변화 없음","signed ribbon amounts");
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup4"); yield return end;
            Select("turnFilmRibbons"); yield return end;
            CheckThat(ribbonList && ReelPages==17 && CurrentReel.Count==68,"ribbon gallery");
            for(int item=0;item<68;item++) {
                int index=TurnSample.RibbonStart+item;
                if(item%4==0) {
                    Select("turnFilmArea"+item/4); yield return end;
                    CheckThat(district==item/4 && options[17].Id=="turnFilmPick"+index,"ribbon tabs");
                    if(item==0 || item==44 || item==60 || item==64) Shot("ribbon-list"+district);
                    pages++;
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"ribbon focus");
                Select("turnFilmPick"+index); yield return end;
                int who=sample.Employee,id=TurnSample.RibbonId(item);
                var k=Trip.Kits[who];
                int began=game.Now;
                CheckThat(game.Picking && Trip.IsRehearsal && Trip.Final && Trip.Ribbons && !Trip.Scored &&
                    sample.Ribbon && !sample.Menu && !sample.Mask && R.Id(k)==id && k.Ultimate(true) &&
                    !Trip.Tie(who).Seen && Trip.Valid(game),"sealed ribbon "+item);
                if(item==0 || item==65) {
                    Select("nightSeat"+who); yield return end;
                    Select("nightSlot11"); yield return end;
                    CheckThat(nightSeat==who && nightSlot==11 && !Trip.Tie(who).Seen,"unopened detail");
                    CheckGearLinks(10,11);
                    Shot("ribbon-card"+item);
                    Select("nightSlot10"); yield return end;
                    CheckGearLinks(10,11);
                    Shot("ribbon-ult"+item);
                    Select("nightClose"); yield return end;
                }
                feedback=item%3;
                Select(TurnButtons[index%4]);
                int guard=800;
                bool hit=false,save=item==0 || item==25 || item==58 || item>=64;
                while(!SampleFinished && --guard>0) {
                    local.Tick();
                    displayAt=Clock+115;
                    turnJournal.Observe(game);
                    var h=game.Latest;
                    if(h==null || h.At<=began || h.From!=who || !Trip.Tied(h)) continue;
                    if(h.At==game.Now) {
                        CheckThat(Trip.Valid(game) && !RibbonLanded(Trip.Tie(who)),"sealed ribbon in flight "+item);
                        if(save) {
                            yield return end;
                            CheckThat(headlineShown!=h,"flight concealed "+item);
                        }
                    }
                    if(h.At+4!=game.Now) continue;
                    yield return end;
                    var tie=Trip.Tie(who);
                    CheckThat(headlineShown==h && tie.Result==TurnSample.RibbonResult(item) && tie.Matches(h) &&
                        h.Order==0 && R.Allowed(game.Turn.Kind) && h.Tape==0 && !hit,"ribbon calculation "+item+
                        " caption="+(headlineShown==h)+" result="+tie.Result+" matches="+tie.Matches(h)+
                        " order="+h.Order+" ticket="+game.Turn.Kind+" tape="+h.Tape+" repeat="+hit+
                        " clock="+Present+" contact="+h.At);
                    CheckFaces(h);
                    if(item==66) CheckThat(tie.Route==RibbonNote.Pulled && h.Original<0 && h.To>=0 && h.Delta== -32,
                        "paid leave caught by magnet");
                    if(save) Shot("ribbon-hit"+item);
                    Select("nightSeat"+who); yield return end;
                    Select("nightSlot11"); yield return end;
                    CheckThat(nightSheet && nightSeat==who && nightSlot==11 && RibbonLanded(tie),"ribbon receipt "+item);
                    CheckGearLinks(10,11);
                    VisibleLines("실제   "+NameOf(h.To)+"   "+RibbonEffect(h.Delta)+
                        (tie.Route==0?"":"   ·   "+RibbonStops[tie.Route]));
                    VisibleLines("기본 "+RibbonEffect(h.Raw)+"   →   리본 적용 후 "+RibbonEffect(tie.Amount(k)));
                    VisibleLines(R.Events[tie.Result]+"   ·   이 결과가 나올 확률 "+R.Rates[tie.Result]);
                    if(save) Shot("ribbon-used"+item);
                    Select("nightClose"); yield return end;
                    if(R.Paired(k.Items[10],k.Items[11])) matches++;
                    if(tie.Bonus) bonus++;
                    if(h.Delta!=tie.Amount(k)) adjusted++;
                    hit=true; casts++;
                }
                yield return end;
                CheckThat(hit && guard>0 && Trip.Valid(game) && !Trip.Scored,"ribbon end "+item);
                if(save) Shot("ribbon-result"+item);
                if(item==67) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(game.Picking && sample.Ribbon && district==0 && sample.Index==TurnSample.RibbonStart,"ribbon loop");
                    index=TurnSample.RibbonStart;
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && ribbonList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to ribbon "+index);
            }
            yield return LeaveScreening(whole);
            feedback=saved;
            CheckThat(Notes.Shifts==visits && matches>=4 && bonus>0 && casts==68 && pages==17,"ribbon coverage");
            Debug.Log("FESTIVAL_RIBBON_OK pages="+pages+" scenes=68 hits="+casts+" pairs="+matches+" bonus="+bonus+" adjusted="+adjusted);
        }
    }
}
#endif
