#if FESTIVAL_PROBE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckScreening(int people)
        {
            var end=new WaitForEndOfFrame();
            var before=Wire.Encode(game);
            bool host=kind=="host", skip=kind=="guest3", reading=kind=="guest2";
            bool inComic=kind=="guest" && people==3;
            bool inPhoto=kind=="guest" && people==2;
            int square=-1,longest=0;
            bool finish=room.CanShareFinish && people==4;
            if(host && finish) {
                Select("lastPlay");
                yield return end;
                CheckThat(PlayingFinish && CanOffer,"deciding play is shareable");
                Select("beat"+(film.Hits.Count-1));
                yield return end;
            } else if(host) {
                for(int i=0;i<game.Bingo.Length;i++) {
                    var clip=Bingo.Replay(game,i,out _);
                    if(clip!=null && clip.Hits.Count>longest) {
                        longest=clip.Hits.Count;
                        square=i;
                    }
                }
                if(square>=0) {
                    Select("bingo");
                    yield return end;
                    Select("stamp"+square);
                } else Select("film0");
                yield return end;
            }
            if(reading) {
                Select("film0");
                yield return end;
                Select("beat0");
                yield return end;
            }
            if(skip) {
                Select("bingo");
                yield return end;
            }
            if(inComic || inPhoto) {
                Select("ending");
                yield return end;
                endingAt=Clock-3;
                yield return end;
                if(inPhoto) {
                    Select("photo");
                    yield return end;
                }
            } else if(kind=="guest") {
                Select("readSlip");
                yield return end;
                Select("slipWho0");
                yield return end;
                Select("slipRound0");
                yield return end;
            }
            float cursor=film==null?-1:FilmProgress;
            bool frozen=pausedAt>=0;
            var previous=film;
            var previousPhoto=news;
            File.WriteAllText(Path.Combine(folder,kind+"-watch.ready"),"ready");
            float until=Clock+28;
            while(Directory.GetFiles(folder,"*-watch.ready").Length<people) {
                CheckThat(Clock<until && page==Page.Game,"wait for each private film");
                yield return end;
            }
            if(host) {
                Shot("offer");
                Select("offerShow");
            }
            while(Show==null) {
                CheckThat(Clock<until && page==Page.Game,"wait for invitation");
                yield return end;
            }
            if(!host) {
                CheckThat(!Watching && previous==film && Invited,"invitation never takes over a screen");
                if(inComic) {
                    var join=options.Find(o=>o.Id=="joinShow").Bounds;
                    var decline=options.Find(o=>o.Id=="hideShow").Bounds;
                    var leave=options.Find(o=>o.Id=="closeEnding").Bounds;
                    var picture=options.Find(o=>o.Id=="photo").Bounds;
                    CheckThat(join.y>=800 && !join.Overlaps(decline) && !decline.Overlaps(picture) &&
                        !picture.Overlaps(leave),
                        "ticket, friend and three separate choices");
                }
                Shot("invite");
                yield return new WaitForSecondsRealtime(.4f);
                Select(skip?"hideShow":inPhoto?"newsJoin":"joinShow");
            }
            if(skip) {
                yield return end;
                CheckThat(!Invited && bingoOpen && !Watching,"dismiss and keep browsing");
            } else {
                while(!Watching || Show.Start<0) {
                    CheckThat(Clock<until && page==Page.Game && Show!=null,"screening start");
                    yield return end;
                }
                CheckThat(!room.Seats[me].Ready && !options.Exists(c=>c.Id=="hold" || c.Id=="beat0"),
                    "screening clock stays with room");
                Shot("count-in");
            }
            while(Show!=null && !Show.Started) {
                CheckThat(Clock<until && page==Page.Game,"wait for countdown");
                yield return end;
            }
            int viewers=people==4?3:people;
            CheckThat(Show!=null && Show.Count==viewers && Show.Contains(me)!=skip && Watching!=skip,
                "only viewers who accepted are seated");
            var original=Screening.Resolve(game,Show.Pick,out int cell,out int mark);
            CheckThat(original!=null,"source exists");
            if(finish) {
                CheckThat(cell==Screening.FinishCell && mark==game.Latest.Order &&
                    original.Hits[mark].At==game.Latest.At && original.Hits[mark].Root==game.Latest.Root &&
                    original.Hits[mark].Delta==game.Latest.Delta,"invitation resolves to deciding blow");
                Debug.Log("FESTIVAL_SHARED_FINISH hits="+original.Hits.Count+" at="+game.Latest.At);
            }
            if(!skip) {
                CheckThat(filmCell==cell && markedHit==mark && film.Hits[markedHit].At==original.Hits[mark].At,
                    "same recorded contact on every screen");
                Select("clap"+me);
            }
            string signature=Show.Pick+","+Show.Start+","+Show.Duration+","+original.Hits[mark].At+","+viewers;
            File.WriteAllText(Path.Combine(folder,kind+"-screen.txt"),signature);
            int last=-1;
            bool captured=false,decided=false;
            while(Show!=null) {
                CheckThat(page==Page.Game && Clock<until && Show.Age>=last,"uninterrupted room clock");
                last=Show.Age;
                if(skip) CheckThat(bingoOpen && !Watching && !Show.Contains(me),"independent card browsing");
                else {
                    float progress=Mathf.Clamp01((Show.Age-Show.Start)/(float)Show.Duration);
                    CheckThat(FilmProgress>=progress-.001f && FilmProgress<=progress+.11f,"shared cursor tracks relay");
                }
                int voices=0;
                for(int i=0;i<people;i++) if(Show.Cheers[i]==i+1) voices++;
                if(!captured && voices==viewers && Show.Age-Show.Start>=12) {
                    Shot(skip?"browsing":"cinema");
                    captured=true;
                }
                if(finish && !skip && !decided && FilmProgress>=HitBeat.Inspect(mark,original.Hits.Count)) {
                    CheckThat(FilmIndex==mark,"shared deciding hit appears on screen");
                    Shot("finale");
                    decided=true;
                }
                yield return end;
            }
            CheckThat((skip || !finish || decided) && captured && !Watching && previous==film && bingoOpen==skip && before==Wire.Encode(game),
                "return to previous view without changing the result");
            if(inPhoto) {
                CheckThat(ShowingPrint && PrintingPhoto && previousPhoto && previousPhoto==news &&
                    PrintedName==null && PrintCount==0,"return to the unsaved group photo");
                Shot("photo-restored");
                Select("newsBack");
                yield return end;
                Select("closeEnding");
                yield return end;
                Debug.Log("FESTIVAL_PHOTO_RESTORED shared screening");
            } else if(inComic) {
                CheckThat(endingOpen && CanReadEnding && options[0].Id=="closeEnding","return to same ending");
                Shot("ending-restored");
                Select("closeEnding");
                yield return end;
                Debug.Log("FESTIVAL_ENDING_RESTORED shared screening");
            } else if(kind=="guest") {
                CheckThat(receiptOpen && receiptStage==0 && receiptSeat==-1,"return to same receipt");
                Select("closeSlip");
                yield return end;
            }
            if(frozen) CheckThat(FilmProgress==cursor && pausedAt>=0,"keep exact private position");
            if(film!=null) {
                Select("return");
                yield return end;
            }
            if(bingoOpen) {
                Select("closeBingo");
                yield return end;
            }
            Debug.Log("FESTIVAL_SCREEN_OK viewers="+viewers+" cell="+cell+" contact="+mark+" skipped="+skip);
        }
    }
}
#endif
