#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        string testFilmClipboard;
        Text searchPreview,posterOdds,posterLine,posterFrequency,selectedRate;
        readonly Text[] searchTitles=new Text[SceneSearch.PageSize],searchLines=new Text[SceneSearch.PageSize];

        IEnumerator CheckCinemaSearch()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            bool Press(KeyCode key,string typed="",string ime="",bool control=false) =>
                ReadQuery(k=>k==key,typed,ime,control,control && key==KeyCode.V);
            int pool=scenes.Remaining;
            Select("turnFilm"); yield return end;
            Select("turnFilmGroup2"); yield return end;
            Select("turnFilmCharms"); yield return end;
            Select("turnFilmArea2"); yield return end;
            Shot("find-open");
            Select("turnFilmFind"); yield return end;
            CheckThat(Finding && finder.Count==TurnSample.Total && finder.Cursor==0,"search catalogue");
            Shot("find-all");
            int cards=0,pages=finder.Pages;
            for(int p=0;p<pages;p++) {
                CheckThat(finder.Page==p && searchPreview.text.Contains("사건 이름"),"page "+p);
                foreach(var c in options) if(c.Id.StartsWith("turnFilmMatch",System.StringComparison.Ordinal)) {
                    int index=int.Parse(c.Id.Substring("turnFilmMatch".Length));
                    var card=finder.Caption(index);
                    CheckThat(index==cards,"stable result order");
                    int cell=cards%SceneSearch.PageSize;
                    CheckStripLabel(searchTitles[cell],card.Title);
                    CheckStripLabel(searchLines[cell],card.Line);
                    foreach(var other in options)
                        CheckThat(other.Id==c.Id || !other.Bounds.Contains(c.Bounds.center),"reachable film "+index);
                    cards++;
                }
                if(p==TurnSample.RoadStart/SceneSearch.PageSize+1) Shot("find-ride");
                if(p==TurnSample.MaskStart/SceneSearch.PageSize+1) Shot("find-mask");
                if(p==pages-1) Shot("find-last");
                if(p%2==0) Select("turnFilmFindNext"); else Press(KeyCode.PageDown);
                yield return end;
            }
            CheckThat(cards==TurnSample.Total && finder.Page==0 && scenes.Remaining==pool,"search without drawing");
            int posters=0,ratios=0;
            for(int i=0;i<cards;i++) {
                SetQuery("#"+(i+1));
                yield return end;
                var card=finder.Caption(i);
                var section=SceneRack.At(i);
                var part=SceneRack.Get(section);
                CheckThat(finder.Selected==i && options.Exists(c=>c.Id=="turnFilmPoster"),"poster "+i);
                string rate=card.Odds(i);
                CheckStripLabel(posterOdds,rate!=""?rate:"시연 "+(i-part.Start+1)+" / "+part.Count);
                string oneIn=finder.OneIn(i);
                if(oneIn.Length!=0) {
                    CheckStripLabel(posterFrequency,oneIn);
                    CheckThat(posterFrequency.cachedTextGenerator.fontSizeUsedForBestFit>=21 &&
                        posterOdds.cachedTextGenerator.fontSizeUsedForBestFit>=21,"frequency size "+i);
                    ratios++;
                } else CheckThat(posterFrequency==null,"stale frequency "+i);
                if(i==TurnSample.TuneStart+87) Shot("find-billion");
                if(i==TurnSample.SignalStart) Shot("find-broadcast-rate");
                string note=PosterNote(section,i-part.Start,card);
                var print=posterLine.cachedTextGenerator;
                CheckThat(posterLine.text==note && posterLine.isActiveAndEnabled && print.lineCount<=2 &&
                    print.characterCountVisible>=note.Length && print.fontSizeUsedForBestFit>=19,
                    "poster "+i+" lines="+print.lineCount+" size="+print.fontSizeUsedForBestFit+" "+note);
                if(i==part.Start) Shot("find-cover-"+section);
                posters++;
            }
            SetQuery("10억 분의 1");
            yield return end;
            CheckThat(finder.Count==14 && finder.Selected==TurnSample.ClauseStart,"rare card list");
            CheckStripLabel(selectedRate,"정규 원정 턴당   0.0000001%");
            Shot("find-rate-list");
            Press(KeyCode.PageDown); yield return end;
            for(int n=0;n<4;n++) Press(KeyCode.RightArrow);
            yield return end;
            CheckThat(finder.Selected==TurnSample.TuneStart+86,"reach last rare pair");
            CheckStripLabel(selectedRate,"수리 한 번에   0.0000001%");
            SetQuery("야매 수리 10억 분의 1");
            yield return end;
            CheckThat(finder.Count==2 && finder.FilteredByRate && finder.Selected==TurnSample.TuneStart+86,
                "two rare workshop results");
            CheckStripLabel(posterFrequency,"10억 분의 1");
            CheckStripLabel(posterOdds,"수리 한 번에   0.0000001%");
            Shot("find-rate-pair");
            SetQuery("1%");
            yield return end;
            CheckThat(finder.Count==0 && finder.FilteredByRate && !options.Exists(c=>c.Id=="turnFilmPoster"),
                "one percent is not a suffix");
            Shot("find-rate-empty");
            SetQuery("퇴근 슛 1/100000000");
            yield return end;
            CheckThat(finder.Count==2 && finder.Selected==TurnSample.KickStart+78,"exact kick ratio");
            CheckStripLabel(posterFrequency,"1억 분의 1");
            CheckThat(ratios>0 && scenes.Remaining==pool,"lookup does not start a turn");
            Debug.Log("FESTIVAL_FREQUENCY_OK posters="+ratios+" pairs=2 suffix=0");
            SetQuery("");
            Press(KeyCode.None,"","보");
            CheckThat(finder.Query=="보" && searchText=="","input in progress");
            Press(KeyCode.Backspace,"","");
            CheckThat(searchText=="" && finder.Count==TurnSample.Total,"erase composition");
            Press(KeyCode.None,"보스 ","ㅋ");
            CheckThat(finder.Query=="보스 ㅋ" && searchText=="보스 ","composition after committed characters");
            Press(KeyCode.Return,"ㅋ\r");
            CheckThat(Finding && finder.Query=="보스 ㅋ","commit without playing");
            Press(KeyCode.None,"ㄹ");
            yield return end;
            CheckStripLabel(searchPreview,"보스 ㅋㄹ");
            Shot("find-mixed");
            Press(KeyCode.A,"","",true);
            Press(KeyCode.None,"ㅈㅇㅇㄱ");
            yield return end;
            CheckThat(finder.Selected==TurnSample.CharmStart+31 && finder.Count>0,"initials priority");
            CheckStripLabel(searchPreview,"ㅈㅇㅇㄱ");
            Shot("find-initial");
            testFilmClipboard="";
            Press(KeyCode.F6); yield return end;
            CheckThat(testFilmClipboard=="#"+(TurnSample.CharmStart+32).ToString("000"),"copy number");
            Shot("find-copy");
            Select("turnFilmPoster"); yield return end;
            CheckThat(sample?.Index==TurnSample.CharmStart+31 && game.Picking,"open poster");
            Select("turnDash");
            int finish=800;
            while(!SampleFinished && --finish>0) local.Tick();
            yield return end;
            CheckThat(finish>0 && !options.Exists(c=>c.Id=="turnFilmNext"),"no duplicate single result");
            Shot("find-one-end");
            Select("turnFilmList"); yield return end;
            CheckThat(Finding && finder.Count==1 && finder.Query=="ㅈㅇㅇㄱ","single poster persists");
            pool=scenes.Remaining;
            Press(KeyCode.V,"zxxx","",true);
            yield return end;
            Press(KeyCode.Return);
            CheckThat(finder.Count==0 && Finding && !options.Exists(c=>c.Id.StartsWith("turnFilmMatch",System.StringComparison.Ordinal)),
                "no match blocks stale Enter");
            Shot("find-empty");
            CheckThat(!CopyNumber() && !options.Exists(c=>c.Id=="turnFilmCopy"),"no empty clipboard action");
            Press(KeyCode.V,testFilmClipboard,"",true);
            yield return end;
            CheckThat(finder.Count==1 && finder.Selected==TurnSample.CharmStart+31,"paste shared scene over old query");
            testFilmClipboard=null;
            Select("turnFilmTag2"); yield return end;
            CheckThat(finder.Query=="동전 세우기" && finder.Count>=3,"filter special orders");
            Shot("find-coin");
            Press(KeyCode.DownArrow); yield return end;
            CheckThat(finder.Cursor==1,"one row down in the single column");
            Shot("find-coin-win");
            Select("turnFilmClear"); yield return end;
            Press(KeyCode.None,"#"+TurnSample.Total);
            yield return end;
            CheckThat(finder.Count==1 && finder.Selected==TurnSample.Total-1 && !FindAction("turnFilmMatch0"),"unique film");
            Press(KeyCode.Backspace);
            CheckThat(finder.Selected==(TurnSample.Total/10)-1,"delete one digit");
            Select("turnFilmTag0"); yield return end;
            CheckThat(finder.Count>=32 && scenes.Remaining==pool,"keyrings");
            Press(KeyCode.PageDown); Press(KeyCode.RightArrow); Press(KeyCode.DownArrow);
            yield return end;
            int cursor=finder.Cursor,first=finder.Selected,second=finder.Index(cursor+1);
            CheckThat(cursor==11 && SceneRack.At(first)==Reel.Charms && !FindAction("turnFilmMatch"+finder.Index(0)),"offscreen row");
            Shot("find-page");
            Press(KeyCode.Return); yield return end;
            CheckThat(sample?.Index==first && !Finding && searching && Trip.IsRehearsal && game.Picking,"start exact search result");
            Select("turnSlam");
            int guard=800;
            while(!SampleFinished && --guard>0) local.Tick();
            yield return end;
            CheckThat(guard>0 && Notes.Shifts==0 && options.Exists(c=>c.Id=="turnFilmNext"),"special screening");
            Shot("find-end");
            Select("turnFilmAgain"); yield return end;
            CheckThat(sample.Index==first && finder.Cursor==cursor,"again");
            Select("turnHop");
            while(!SampleFinished && --guard>0) local.Tick();
            yield return end;
            Select("turnFilmNext"); yield return end;
            CheckThat(guard>0 && sample.Index==second && game.Picking,"next matching film");
            Select("turnFilmList"); yield return end;
            CheckThat(Finding && finder.Selected==second && finder.Query=="보스 키링" &&
                finder.Cursor==cursor+1 && finder.Page==1 && scenes.Remaining==pool-2,"same page on return");
            Select("turnFilmMatch"+second); yield return end;
            CheckThat(sample.Index==second,"select by pointer");
            Select("turnFilmList"); yield return end;
            Press(KeyCode.Escape); yield return end;
            CheckThat(!searching && charmList && district==2 && scenes.Remaining==pool-2,"restore original section");
            Select("turnFilmBack"); yield return end;
            CheckThat(page==Page.Home && Notes.Shifts==0,"leave without a stamp");
            Debug.Log("FESTIVAL_SEARCH_OK cards="+cards+" pages="+pages+" initial=1 sample=2 resume=1 posters="+posters);
        }
    }
}
#endif
