#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using static Sillyeok.Board;
using M=Sillyeok.MaskTicket;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int maskSheet;
        void CostumeProof()
        {
            ui.NextGroup();
            ui.Box(0,0,1600,900,Indigo);
            for(int i=0;i<15;i++) {
                int id=i+15*(maskSheet-1);
                float x=160+320*(i%5), y=239+297*(i/5);
                ui.Oval(x,y,203,28,Ink);
                WearCostume(ui,i%4,M.First+id*5,x,y,221,false,0,White,false);
                ui.Words(id+"    "+M.Title(id),x-148,y+2,296,51,25,Milk);
            }
        }

        IEnumerator CheckMasks(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            int saved=feedback,seen=0,acted=0,shots=0,wrong=0;
            int original=Notes.Shifts;
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup1"); yield return end;
            Select("turnFilmMasks"); yield return end;
            CheckThat(ReelPages==30 && CurrentReel.Count==150 && CurrentReel.PerPage==5 &&
                tones[RevealCue+(int)Surprise.Mask].length>2 && MaskBoasts.Length==M.Suits,"mask shelf");
            for(int sheet=1;sheet<=2;sheet++) {
                maskSheet=sheet; yield return end;
                Shot("mask-parade"+sheet);
            }
            maskSheet=0; yield return end;
            for(int item=0;item<M.Count;item++) {
                int index=TurnSample.MaskStart+item;
                if(item%25==0) { Select("turnFilmRegion"+item/25); yield return end; }
                if(item%5==0) {
                    Select("turnFilmArea"+item/5); yield return end;
                    CheckThat(maskList && district==item/5 && options[11].Id=="turnFilmPick"+index,"wardrobe page");
                    if(item%25==0 || item==145) Shot("mask-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"wardrobe focus "+item);
                Select("turnFilmPick"+index); yield return end;
                CheckThat(sample.Mask && !sample.Menu && game.Picking && !Trip.Scored && Trip.Masks &&
                    Trip.IsRehearsal && Trip.Valid(game) && game.Turn.Stub==0,"unopened costume "+item);
                int began=game.Now,guard=750;
                var t=game.Turn;
                feedback=item==5?0:item==6?1:2;
                if(item==0 || item==149) {
                    Select("turnGuide"); yield return end;
                    CheckThat(turnGuide && guidePage==GuidePage.Summary,"summary table");
                    Select("turnBase"); yield return end;
                    CheckThat(guidePage==GuidePage.Main && game.Now==began,"base table");
                    Shot("mask-table"+item);
                    Select("turnMasks"); yield return end;
                    Select("turnMaskZone"+item/25); yield return end;
                    Select("turnMaskArea"+item/5); yield return end;
                    CheckThat(guidePage==GuidePage.Mask && maskPage==item/5 && game.Now==began,"unopened preview");
                    Shot("mask-guide"+item);
                    Select("turnGuide"); yield return end;
                }
                Select(TurnButtons[index%4]);
                bool capture=item<7 || item==17 || item==28 || item==31 || item==50 || item==89 || item==117 || item>=147;
                bool struck=false;
                while(!SampleFinished && --guard>0) {
                    local.Tick();
                    displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(t.Step==TurnStep.Showing && game.Now-t.At==18) {
                        CheckThat(t.Kind==Surprise.Mask && t.Stub==M.First+item && t.Star==sample.Employee &&
                            t.Position==-1 && t.SeenMask(t.Stub) && Trip.Valid(game),"costume seal "+item);
                        seen++;
                        yield return end;
                        CheckEventCaption("이번 턴만 적용",M.Modes[M.Fit(t.Stub)]+"   "+M.Rates[M.Fit(t.Stub)]);
                        if(capture) Shot("mask-show"+item);
                    }
                    if(!struck && t.Step==TurnStep.Acting && t.Position==0 && game.Now-t.At==3) {
                        CheckThat(game.Actor==t.Star && t.Order[game.Count]==-1,"lead actor "+item);
                        yield return end;
                        if(capture) Shot("mask-field"+item);
                    }
                    var h=game.Latest;
                    if(struck || h==null || h.At<=began || h.At!=game.Now) continue;
                    CheckThat(h.Order==0 && h.From==sample.Employee && h.Original==M.Target(t) &&
                        h.Focus==1 && Trip.Valid(game),"opening contact "+item);
                    acted++;
                    if(h.Blunder) wrong++;
                    struck=true;
                    yield return end;
                }
                yield return end;
                CheckThat(guard>0 && struck && Trip.Valid(game) && !Trip.Scored && t.CutCount==1 &&
                    t.Cuts[0].Joke==Gag.Mask && t.Cuts[0].From==sample.Employee,"costume strip "+item);
                if(item==117) CheckThat(MaskReason(t,t.Cuts[0])=="남은 체력 2","short finish reason");
                if(capture) {
                    Shot("mask-result"+item);
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"costume comic "+item);
                    comicAt=Clock-3; yield return end;
                    Shot("mask-comic"+item);
                    shots++;
                    Select("turnCutBack"); yield return end;
                }
                if(item==M.Count-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(game.Picking && sample.Mask && district==0 && sample.Index==TurnSample.MaskStart,"costume wrap");
                    index=TurnSample.MaskStart;
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && maskList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "return to fitting "+item);
            }
            if(whole) {
                Select("turnFilmVisitors"); yield return end;
                Select("turnFilmGroup0"); yield return end;
                Select("turnFilmRare"); yield return end;
            } else { Select("turnFilmBack"); yield return end; }
            feedback=saved;
            CheckThat(Notes.Shifts==original && page==(whole?Page.Cinema:Page.Home) && seen==M.Count && acted==M.Count && shots>10 && wrong>=25,
                "costume coverage "+seen+" / "+acted+" / "+wrong);
            Debug.Log("FESTIVAL_MASK_OK pages=6 suits=30 scenes="+seen+" hits="+acted+" strips="+shots+" blunders="+wrong);
        }
    }
}
#endif
