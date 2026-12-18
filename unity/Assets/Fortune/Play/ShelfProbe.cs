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

        IEnumerator CheckShelfReboot()
        {
            var end=new WaitForEndOfFrame();
            Select("shelf");
            yield return end;
            int count=shelf.Count;
            CheckThat(page==Page.Shelf && shelf.State==ShelfState.Ready && count>PerLeaf && count<=ClipShelf.Limit &&
                Wire.Encode(shelf[0])==File.ReadAllText(Path.Combine(folder,"first-clip.json")),"shelf on separate boot");
            Shot("shelf");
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
