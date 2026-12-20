#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int menuFlights;
        IEnumerator CheckMenuTrials()
        {
            var end=new WaitForEndOfFrame();
            Select("turnFilm"); yield return end;
            yield return CheckMenuScenes();
            Select("turnFilmBack"); yield return end;
            CheckThat(Notes.Shifts==0 && page==Page.Home,"menu demonstrations do not write");
        }

        IEnumerator CheckMenuScenes()
        {
            var end=new WaitForEndOfFrame();
            int total=TurnSample.MaskStart-TurnSample.MenuStart,contacts=0,cards=0,bonuses=0,pages=0;
            int savedLevel=feedback;
            menuFlights=0;
            Select("turnFilmGroup3"); yield return end;
            Select("turnFilmRecipes"); yield return end;
            CheckThat(recipeList && ReelPages==9 && total==54,"menu pages");
            for(int item=0;item<total;item++) {
                int index=TurnSample.MenuStart+item;
                if(item%6==0) {
                    Select("turnFilmArea"+item/6); yield return end;
                    CheckThat(district==item/6 && options[9].Id=="turnFilmPick"+index,"menu page "+item);
                    Shot("menu-list"+district);
                    pages++;
                }
                int order=TurnSample.Dish(item),code=NightRecipe.Start+order;
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"order slot "+item);
                Select("turnFilmPick"+index); yield return end;
                CheckThat(sample.Menu && game.Picking && !Trip.Scored && Trip.Recipes &&
                    NightRecipe.Id(Trip.Kits[sample.Employee])==order && Trip.Valid(game) &&
                    Trip.Boss==(item>=48),"ordinary practice order "+item);
                int began=game.Now,guard=760;
                feedback=item==5?0:item==6?1:2;
                Select(TurnButtons[index%4]);
                bool first=true;
                while(!SampleFinished && --guard>0) {
                    local.Tick();
                    displayAt=Clock+115;
                    turnJournal.Observe(game);
                    var h=game.Latest;
                    if(h==null || game.Now<=began || h.At+1!=game.Now) continue;
                    if(h.Drawn==code+1 && h.From==sample.Employee) {
                        CheckThat(h==sample.MenuHit && h.At>began,"menu owner "+item); cards++;
                        yield return end;
                    }
                    if(h.Source!=code+1 || sample.MenuHit==null || h.At<=sample.MenuHit.At) continue;
                    CheckThat(Trip.Valid(game),"actual menu effect "+item);
                    contacts++;
                    if(first) {
                        yield return end;
                        if(item==0 || item==15 || item>=48) Shot("menu-flight"+item);
                        first=false;
                    }
                }
                yield return end;
                var open=sample.MenuHit;
                CheckThat(guard>0 && SampleFinished && Trip.Valid(game) && !Trip.Scored &&
                    open!=null && open.At>began && open.Drawn==code+1,"menu result "+item);
                if(item==0 || item==7 || item==22 || item==35 || item>=48) Shot("menu-result"+item);
                if(item>=48) {
                    Impact direct=null;
                    foreach(var strike in game.Hits) if(strike.Root==open.Root && strike.Source==open.Drawn) direct=strike;
                    CheckThat(direct!=null && direct.Delta<0 && (direct.To<0)==(item%2==0) &&
                        (item>=50 || direct.Delta==-16),"extreme order "+item);
                    bonuses++;
                }
                int expected=index;
                if(item==total-1) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(game.Picking && sample.Menu && district==0 && sample.Index==TurnSample.MenuStart,"new order after bonuses");
                    expected=sample.Index;
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && recipeList && options[CurrentReel.Focus(expected)].Id=="turnFilmPick"+expected,
                    "return to correct recipe "+item);
            }
            CheckThat(pages==9 && bonuses==6 && cards==total && contacts>=24 && menuFlights>0,"menu coverage "+cards+"/"+contacts);
            Select("turnFilmGroup0"); yield return end;
            Select("turnFilmRare"); yield return end;
            feedback=savedLevel;
            Debug.Log("FESTIVAL_RECIPE_OK pages="+pages+" orders="+cards+" bonus="+bonuses+" hits="+contacts+" flying="+menuFlights);
        }
    }
}
#endif
