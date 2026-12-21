#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using T=Sillyeok.NightTune;
using S=Sillyeok.TurnSample;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int repairHelper,repairMoment;

        IEnumerator CheckTunes(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual repair stepping");
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[T.Outcomes];
            CheckArcSounds("repair",FirstTuneCue,calls.Length);
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup4"); yield return end;
            Select("turnFilmTunes"); yield return end;
            CheckThat(tuneList && ReelPages==43 && CurrentReel.Count==344,"all repair shelves");
            if(!whole) {
                Select("turnFilmArea7"); yield return end;
                foreach(int group in new[]{1,2,3,4,0}) {
                    Select("turnFilmBench"+group); yield return end;
                    CheckThat(district==ShelfStart(group)+7 &&
                        options[CurrentReel.Focus(S.TuneStart+8*district)].Id=="turnFilmPick"+(S.TuneStart+8*district),
                        "same hats on service shelf "+group);
                }
            }
            int previews=0,hits=0,receipts=0,devices=0,finishers=0;
            int length=whole?S.Showcase:S.TuneTotal;
            bool[] models=new bool[T.Count];
            for(int item=0;item<length;item++) {
                int index=S.TuneStart+item;
                if(item%8==0) {
                    int section=ShelfOf(item/8);
                    if(ShelfOf(district)!=section) {
                        Select("turnFilmBench"+section); yield return end;
                        CheckThat(ShelfOf(district)==section,"switched service section");
                    }
                    Select("turnFilmArea"+item/8); yield return end;
                    if(!whole && (item==0 || item>=64 && item<88 || item>=88 && (item-88)%64==0))
                        Shot("tune-shelf"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"repair focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg,tech=S.TuneMate(item);
                CheckThat(sample.Tune && !sample.Kick && !sample.Dodge && Trip.HasTune && Trip.Valid(game) &&
                    Trip.Boss && Trip.TuneLog.Length==0 && !Trip.Scored &&
                    T.Id(Trip.Machine,Trip.Kits[seat],Trip.Kits[tech])==S.TuneId(item),"repair opening "+item);
                if(item==0) {
                    Trip.Tunes=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !tunePanel && !OpenTune(leg).Seen &&
                        !options.Exists(c=>c.Id=="nightTune"),"older repair");
                    Select("nightClose"); yield return end;
                    Trip.Tunes=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"repair shortcut");
                yield return end;
                CheckThat(ReadingNight && tunePanel && !kickPanel && !charmPanel && nightTab==6 && nightSeat==seat &&
                    Technician==tech && game.Now==start && !OpenTune(leg).Seen && tuneLeg==-1,"no early repair "+item);
                if(!whole && (item==0 || item==32 || item==86)) Shot("tune-plan"+item);
                if(item==0) {
                    CheckThat(ReadSheetKeys(k=>k==KeyCode.RightBracket,k=>false),"change repair tech");
                    yield return end;
                    CheckThat(Technician!=tech && Technician!=nightSeat,"different technician");
                    Select("nightTech"+tech); yield return end;
                    CheckThat(Technician==tech && game.Now==start,"return technician");
                    Select("nightTune"); yield return end;
                    CheckThat(!tunePanel && !charmPanel && !kickPanel && nightTab==6,"service to gear");
                    Select("nightKeyring"); yield return end;
                    CheckThat(charmPanel && !tunePanel && ReadSheetKeys(k=>k==KeyCode.F,k=>false),"keyring to repair");
                    yield return end;
                    CheckThat(tunePanel && !charmPanel && !drinkPanel && !dodgePanel && !kickPanel,"repair panel only");
                }
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                tuneHot=tuneDone=tuneBox=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Tuning(game) && game.TargetAt-game.PhaseTicks==6) {
                        yield return end;
                        if(tuneHot!=game.Latest.At) Shot("tune-missed"+item);
                        CheckThat(tuneHot==game.Latest.At && Trip.TuneLog.Length==0 && game.Actor==seat &&
                            game.Latest.Partner==tech && !game.Healing && Trip.Valid(game),"repair preview "+item);
                        if(!whole && (item==0 || item==84 || item==87)) Shot("tune-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.TuneAt(leg);
                    if(!a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenTune(leg).Seen && BeforeLanding && DamageLabel(game.Latest)==T.Title &&
                            new HitBeat(game,game.Now).LatestBy(game,tech)!=game.Latest &&
                            tuneDone!=a.At && cueCounts[FirstTuneCue+a.Result]==calls[a.Result],"sealed repair "+item);
                    }
                    if(game.Now==a.At+2 && !whole && item>=80 && item<88) { yield return end; Shot("tune-fly"+item); }
                    if(!whole && game.Now==a.At+8 && item>=85 && item<88) { yield return end; Shot("tune-parcel"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(tuneDone!=a.At) Shot("tune-hidden"+item);
                    if(Replay) {
                        CheckThat(repairHelper==tech && repairMoment==a.At,"finishing repair credit "+item);
                        finishers++;
                    } else CheckThat(visibleTurn.Active(seat) && visibleTurn.Active(tech) && visibleTurn.Partner==tech &&
                        chainLength==2 && chainIcons==1 && chainPartners[1]==game.Players[tech].Hero,"live repair pair "+item);
                    CheckThat(saw && !hit && tuneDone==a.At && a.Owner==seat && a.Mate==tech &&
                        a.Id==S.TuneId(item) && a.Result==S.TuneFace(item) && a.Raw==S.TuneForce(item) &&
                        game.Latest.Partner<0 && new HitBeat(game,game.Now).LatestBy(game,tech)==game.Latest &&
                        OpenTune(leg).Matches(game.Latest) && DamageLabel(game.Latest)==TuneName(a) &&
                        Trip.Valid(game),"repair hit "+item+" screen="+tuneDone+" at="+a.At+" phase="+game.Phase);
                    if(a.Result>=T.Warranty) {
                        if(tuneBox!=a.At) Shot("tune-no-parcel"+item);
                        CheckThat(tuneBox==a.At,"repair label "+item);
                    }
                    calls[a.Result]++;
                    yield return end;
                    CheckThat(cueCounts[FirstTuneCue+a.Result]==calls[a.Result],"single repair sound "+item);
                    hit=true; hits++; devices|=1<<Trip.Machine; models[a.Id]=true;
                    if(!whole && (item>=80 && item<88 || item==0 || item==70 || item==343)) Shot("tune-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.TuneLog.Length==1 && !Trip.Scored,"one repair "+item);
                if(!whole && (item==0 || item>=80 && item<88)) Shot("tune-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(tunePanel && nightSeat==seat && Technician==tech && nightTab==6 &&
                    OpenTune(leg).Seen && tuneLeg==leg,"repair from score "+item);
                Select("nightSeat"+tech); yield return end;
                CheckThat(nightSeat!=seat && Technician!=tech && tunePanel && tuneLeg<0,"different lead "+item);
                Select("nightFix"+leg); yield return end;
                CheckThat(tuneLeg==leg && nightSeat==seat && Technician==tech &&
                    OpenTune(leg).Result==S.TuneFace(item),"restore repair "+item);
                receipts++;
                if(!whole && (item==0 || item==33 || item==70 || item>=84 && item<88)) Shot("tune-read"+item);
                Select("nightClose"); yield return end;
                if(item==86) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.TuneLog.Length==0,"redo service");
                }
                if(item==S.TuneTotal-1) {
                    Select("turnFilmNext"); yield return end;
                    index=S.TuneStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Tune,"repair wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && tuneList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to repairs "+item);
            }
            if(!whole) CheckThat(System.Array.TrueForAll(models,seen=>seen),"all 320 service combinations");
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==T.Hat?64:i==T.Crew?8:i==T.Cross?3:i>=T.Warranty?1:5)+
                (!whole && i<T.Warranty && i!=T.Hat?64:0) &&
                cueCounts[FirstTuneCue+i]==calls[i],"all repair sounds "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==length && hits==length && receipts==length && devices==31 && finishers>0 && finishers<length,"repair gallery");
            Debug.Log("FESTIVAL_TUNE_OK devices=5 previews="+previews+" hits="+hits+" receipts="+receipts+" sounds="+calls.Length+" finishers="+finishers);
        }
    }
}
#endif
