#if FESTIVAL_PROBE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckStore()
        {
            int mark=CutMark, before=shelf?.Count??0;
            Select("storeFilm");
            CheckThat(shelf.Count==before+1 && shelf[0].Mark==mark && shelf[0].Seat==me &&
                Wire.Encode(shelf[0].Scene)==Wire.Encode(film),"store exact chain and seat");
            Select("storeFilm");
            CheckThat(shelf.Count==before+1 && shelfNote==WriteMessage(ShelfWrite.Already),"no duplicate clip");
            var json=Wire.Encode(shelf[0]);
            CheckThat(!json.Contains("Ticket") && !json.Contains("Code") && !json.Contains("Name") &&
                !json.Contains("Seed") && !json.Contains("Address"),"no identity or transport in local play");
        }

        IEnumerator CheckFullShelf()
        {
            var end=new WaitForEndOfFrame();
            string before=Wire.Encode(game);
            int stage=-1,mark=-1;
            // Find a genuine marked strike not already represented by a
            // bingo stamp. Keep the gameplay RNG independent of the probe.
            for(int i=0;i<game.Moments.Count && stage<0;i++) {
                var clip=game.Moments[i];
                for(int j=0;j<clip.Hits.Count;j++) {
                    var candidate=SavedPlay.Take(game,me,clip,j);
                    bool duplicate=false;
                    for(int r=0;r<shelf.Count;r++) if(shelf[r].SameCut(candidate)) duplicate=true;
                    if(!duplicate) { stage=i; mark=j; break; }
                }
            }
            CheckThat(stage>=0 && shelf.Count==ClipShelf.Limit,"full board presents an extra real scene");
            Select("film"+stage);
            yield return end;
            Select("beat"+mark);
            yield return end;
            string oldest=Wire.Encode(shelf[shelf.Count-1]);
            string previous=Wire.Encode(shelf[shelf.Count-2]);
            Select("storeFilm");
            yield return end;
            CheckThat(swapPlay!=null && swapIndex==shelf.Count-1 && options[0].Id=="cancelSwap","full prompt");
            Select("nextSwap");
            yield return end;
            CheckThat(swapIndex==0,"wrap candidate list");
            Select("cancelSwap");
            yield return end;
            CheckThat(swapPlay==null && film!=null && FilmIndex==mark && pausedAt>=0 &&
                oldest==Wire.Encode(shelf[shelf.Count-1]),"cancel preserves original clip and frame");
            Select("storeFilm");
            yield return end;
            Select("prevSwap");
            yield return end;
            CheckThat(swapIndex==ClipShelf.Limit-2,"select second oldest");
            Shot("shelf-swap");
            Select("confirmSwap");
            yield return end;
            CheckThat(swapPlay==null && shelf[0].Mark==mark && shelf.Count==ClipShelf.Limit &&
                Wire.Encode(shelf[0].Scene)==Wire.Encode(film) && oldest==Wire.Encode(shelf[shelf.Count-1]) &&
                Wire.Encode(game)==before,"only selected scene replaced, result unchanged");
            for(int i=0;i<shelf.Count;i++) CheckThat(Wire.Encode(shelf[i])!=previous,"old clip not duplicated");
            Select("return");
            yield return end;
            Debug.Log("FESTIVAL_SWAP_OK preserved current film and full list");
        }

        IEnumerator CheckPreviousOpening(string version)
        {
            // The closing crew already debuted in 0.15. Its readers should enter
            // the draft immediately. Visiting the new book must leave their progress intact.
            if(version=="0.15.0" || version=="0.16.0" || version=="0.17.0" || version=="0.18.0" || version=="0.19.0" || version=="0.20.0" || version=="0.21.0") {
                int saved=collected,previousLines=bestBingo;
                var frame=new WaitForEndOfFrame();
                CheckThat(readStory && PlayerPrefs.GetInt(CrewStoryKey)==1,"existing closing crew reader");
                Select("nightHome"); yield return frame;
                Select("nightJournal"); yield return frame;
                CheckThat(page==Page.Journal && Notes.Shifts==0 && Notes.Found==0 && Notes.Completed==0,
                    "separate empty expedition book");
                Shot("upgrade-book");
                Select("nightHome"); yield return frame;
                Select("nightLeave"); yield return frame;
                Select("solo"); yield return frame;
                CheckThat(page==Page.Draft && collected==saved && bestBingo==previousLines && fresh==0,
                    "preserve prior album, bingo and read flag");
                Select("back"); yield return frame;
                CheckThat(page==Page.Home,"leave quick draft after expedition visit");
                Debug.Log("FESTIVAL_UPGRADE_OK from="+version+" crew retained, clean expedition book, album and bingo preserved");
                yield break;
            }
            // 0.12 recorded the old comic globally. 0.14 scopes its flag to the QA session.
            string former=version=="0.12.0"?"festival.story":ParkStoryKey;
            CheckThat(!readStory && PlayerPrefs.GetInt(former,0)==1,"older opening recorded");
            int album=collected,lines=bestBingo;
            var end=new WaitForEndOfFrame();
            Select("solo");
            yield return end;
            CheckThat(page==Page.Opening && !readStory,"crew story for returning players");
            yield return new WaitForSecondsRealtime(ConditionAt+.15f);
            yield return end;
            Shot("upgrade");
            Select("continue");
            yield return end;
            CheckThat(page==Page.Draft && readStory && PlayerPrefs.GetInt(CrewStoryKey)==1,"remember crew story");
            Select("back");
            yield return end;
            Select("solo");
            yield return end;
            CheckThat(page==Page.Draft && collected==album && bestBingo==lines && fresh==0 &&
                PlayerPrefs.GetInt(former)==1,"keep previous progress and skip second opening");
            Select("back");
            yield return end;
            CheckThat(page==Page.Home,"leave draft after upgrade");
            Debug.Log("FESTIVAL_UPGRADE_OK from="+version+" first visit, skip, previous story, album and bingo preserved");
        }

        IEnumerator InspectSavedCuts()
        {
            var end=new WaitForEndOfFrame();
            int contacts=0,marks=0,positions=0;
            for(int i=0;i<shelf.Count;i++) {
                if(shelfPage!=i/PerLeaf) {
                    Select("nextShelf");
                    yield return end;
                }
                var saved=shelf[i];
                string before=Wire.Encode(saved);
                Select("saved"+i%PerLeaf);
                yield return end;
                CheckThat(shelfIndex==i && film==saved.Scene && review!=null && game==null &&
                    me==saved.Seat && review.Count==saved.Heroes.Length,"open saved scene "+i);
                if(saved.Mark>=0) {
                    CheckThat(pausedAt>=0 && FilmIndex==saved.Mark,"saved mark "+i);
                    marks++;
                } else CheckThat(pausedAt<0,"unmarked scene starts playing");
                for(int hit=0;hit<film.Hits.Count;hit++) {
                    Select("beat"+hit);
                    yield return end;
                    var shown=new HitBeat(review,FilmTick);
                    CheckThat(shown.Landed && shown.Index==hit && Wire.Encode(shown.Hit)==Wire.Encode(film.Hits[hit]),
                        "saved contact "+i+" / "+hit);
                    contacts++;
                    for(int seat=0;seat<review.Count;seat++) {
                        var pose=review.Players[seat];
                        int offset=2*(hit*review.Count+seat);
                        CheckThat(pose.Hero==saved.Heroes[seat] && pose.X==film.Feet[offset] &&
                            pose.Y==film.Feet[offset+1],"saved hero and position "+i+" / "+hit+" / "+seat);
                        positions++;
                    }
                }
                Select("return");
                yield return end;
                CheckThat(page==Page.Shelf && film==null && review==null && before==Wire.Encode(shelf[i]),
                    "viewing leaves saved data intact");
            }
            while(shelfPage>0) { Select("prevShelf"); yield return end; }
            Debug.Log("FESTIVAL_ALL_CUTS_OK clips="+shelf.Count+" marks="+marks+" contacts="+contacts+
                " positions="+positions);
        }

        IEnumerator CheckShelfReboot()
        {
            var end=new WaitForEndOfFrame();
            Select("shelf");
            yield return end;
            int count=shelf.Count;
            string baseline=File.ReadAllText(Path.Combine(folder,"first-clip.json"));
            if(!string.IsNullOrEmpty(Arg("previous"))) {
                // An older recording has no expedition-only hit fields. Compare the
                // entire upgraded structure and require zero for every new value.
                var previous=Wire.Decode<SavedPlay>(baseline);
                CheckThat(previous!=null && previous.Valid(),"original saved play");
                foreach(var h in previous.Scene.Hits)
                    CheckThat((h.Source|h.Blocked|h.Overflow|h.Original|h.Raw|h.Aid)==0,"no expedition effects on old hit");
                baseline=Wire.Encode(previous);
            }
            CheckThat(page==Page.Shelf && shelf.State==ShelfState.Ready && count>PerLeaf && count<=ClipShelf.Limit &&
                Wire.Encode(shelf[0])==baseline,"shelf on separate boot");
            Shot("shelf");
            yield return InspectSavedCuts();
            Select("nextShelf");
            yield return end;
            CheckThat(shelfPage==1,"second leaf");
            Shot("shelf-next");
            Select("saved0");
            yield return end;
            CheckThat(shelfIndex==PerLeaf && film!=null && game==null && review!=null,"open second page without a match");
            yield return ProbeNews("news-shelf",false);
            Select("return");
            yield return end;
            Select("prevShelf");
            yield return end;
            Select("saved0");
            yield return end;
            var actor=shelf[0];
            var impact=new HitBeat(review,FilmTick);
            CheckThat(me==actor.Seat && actor.Mark>=0 && FilmIndex==actor.Mark && pausedAt>=0 && impact.Landed &&
                impact.Hit.At==actor.Scene.Hits[actor.Mark].At && review.Players[me].Hero==actor.Heroes[me] &&
                review.Players[me].X==actor.Scene.Feet[(actor.Mark*review.Count+me)*2],"resume exact strike and pose");
            CheckThat(!options.Exists(c=>c.Id=="storeFilm" || c.Id=="offerShow"),"local scenes never enter a room");
            Shot("shelf-play");
            Select("repeat");
            yield return end;
            Select("askErase");
            yield return end;
            CheckThat(confirmingErase && pausedAt>=0 && options.Count==2 && options[0].Id=="keepFilm","safe delete default");
            Shot("shelf-question");
            Select("keepFilm");
            yield return end;
            CheckThat(!confirmingErase && pausedAt<0 && shelf.Count==count && film!=null,"cancel and resume");
            Select("beat0");
            yield return end;
            Select("askErase");
            yield return end;
            Select("eraseFilm");
            yield return end;
            CheckThat(shelf.Count==count-1 && !confirmingErase && film==null,"confirmed erase");
            Select("leaveShelf");
            yield return end;
            CheckThat(page==Page.Home,"return home after delete");

            // Exercise Mono's real file replacement and recovery on a private
            // copy. Leave the actual QA shelf intact for visual inspection.
            string area=Path.Combine(folder,"recovery");
            var sample=new ClipShelf(area);
            CheckThat(sample.Add(actor)==ShelfWrite.Ok && sample.Add(shelf[0])==ShelfWrite.Ok,"QA replica");
            string path=Path.Combine(area,"plays.json");
            File.WriteAllText(path,"{\"Version\":1,\"Items\":[");
            sample.Reload();
            CheckThat(sample.State==ShelfState.Recovered && sample[0].SameCut(actor),"Unity backup read");
            CheckThat(sample.Add(shelf[0])==ShelfWrite.Ok && new ClipShelf(area).Count==2,"Unity backup repair");
            File.WriteAllText(path,"{\"Version\":99,\"Items\":[]}");
            sample.Reload();
            CheckThat(sample.State==ShelfState.Newer && sample.Add(actor)==ShelfWrite.Blocked,"reject new version");
            Debug.Log("FESTIVAL_SHELF_OK count="+count+" restore, replay, cancel, delete, backup, version");
        }
    }
}
#endif
