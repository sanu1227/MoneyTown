#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckPreviewNumbers()
        {
            // Read the live values by their column. Two rates may be equal.
            Text win=null;
            var values=new Text[4];
            foreach(var label in GetComponentsInChildren<Text>()) {
                if(!label.isActiveAndEnabled) continue;
                var p=label.rectTransform.anchoredPosition;
                if(p.x>460 && p.x<770 && -p.y>178 && -p.y<300) win=label;
                if(p.x<88 || p.x>=803 || -p.y<450 || -p.y>506) continue;
                int column=(int)((p.x-88)*4/715);
                values[column]=label;
            }
            CheckStripLabel(win,OnNight?WinGuess():estimate);
            for(int i=0;i<4;i++) {
                CheckStripLabel(values[i],OddsValues[i]);
                CheckThat(OddsValues[i]==ActionOdds.Percent(OddsFaces[i])+"%","printed face split "+i);
            }
        }

        IEnumerator CheckBriefing()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            coaching=true;
            turnTip=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            ticketPointer=new Vector2(820,728);
            for(int scene=0;scene<4;scene++) {
                nightMode=scene!=0;
                trialZone=scene==2?6:-1;
                bossTrial=scene==3;
                feedback=scene==2?0:2;
                Practice((uint)(188+scene*131));
                for(int i=0;i<30 && game.Phase==Phase.Draw;i++) local.Tick();
                displayAt=Clock+90;
                float until=Clock+30;
                do { yield return end; }
                while((scene==0?openingWins<0:prediction.Battles==0) && Clock<until);
                CheckThat(CanRead && ShortPreview && !detailedBattle,"opening layout "+scene);
                if(scene==0) CheckOdds();
                else CheckExpeditionOdds();
                CheckThat(options[0].Id=="skip" && !options.Exists(c=>c.Id=="oddsMore" || c.Id=="nightSheet"),
                    "start is first and deep pages stay folded");
                int initial=VisibleLines("이번 경기 예상 승률"),now=game.Now;
                CheckPreviewNumbers();
                Shot("brief-start"+scene);
                SimpleClick("viewDraw");
                yield return end;
                int full=VisibleLines("간단히");
                CheckThat(fullPreview && !ShortPreview && full>initial && game.Now==now,"expand without advancing "+scene);
                if(scene<2) Shot("brief-more"+scene);
                SimpleClick("viewDraw");
                yield return end;
                CheckThat(ShortPreview && VisibleLines()==initial && game.Now==now,"return to same public draw");
                SimpleClick("turnGuide");
                yield return end;
                CheckThat(turnGuide && !options.Exists(c=>c.Id=="skip"),"odds cover start");
                Activate("turnGuide");
                yield return end;
                if(scene==0) {
                    Activate("oddsMore");
                    yield return end;
                    CheckThat(detailsOpen && !ShortPreview,"P studies odds");
                    Activate("oddsMore");
                    yield return end;
                    Activate("readMore");
                    yield return end;
                    CheckThat(allFirstStamps && !ShortPreview,"R expands starting seals");
                    Activate("readMore");
                    yield return end;
                } else if(scene==1) {
                    Activate("nightTeamGear");
                    yield return end;
                    CheckThat(teamGear && !ShortPreview,"V expands team equipment");
                    Activate("nightTeamGear");
                    yield return end;
                } else SimpleTarget("nightRoll");
                CheckThat(ShortPreview && game.Now==now,"reading keeps the draw");
                CheckPreviewNumbers();
                SimpleClick("skip");
                yield return end;
                CheckThat(SimpleFight && game.Picking && !detailedBattle,"start to four actions "+scene);
                SimpleCards();
                Debug.Log("FESTIVAL_BRIEF_LABELS scene="+scene+" simple="+initial+" full="+full);
            }
            ticketPointer=null;
            Debug.Log("FESTIVAL_BRIEF_OK scenes=4 rates=16 predictions=4 starts=4");
        }
    }
}
#endif
