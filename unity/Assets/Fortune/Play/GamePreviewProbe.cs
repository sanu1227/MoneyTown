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

        IEnumerator CheckFirstPicks()
        {
            var end=new WaitForEndOfFrame();
            int doors=0;
            for(int lesson=0;lesson<3;lesson++) {
                var t=game.Turn;
                int now=game.Now,id=t.Id;
                CheckThat(SimpleFight && t.Picking && shownTipTurn==id && coaching && turnTip==lesson,
                    "visible first choices "+lesson);
                if(lesson==0) {
                    VisibleLines("네 장 모두 확률은 같아");
                    CheckThat(!receiptTip && !logTip && !oddsTip,"no secondary cue at first");
                } else if(lesson==1) {
                    CheckThat(receiptTip && !logTip && !oddsTip,"one history cue");
                    VisibleLines("지난 턴 결과 보기  ›");
                    Shot("brief-coach-review");
                    showHands=false;
                    yield return end;
                    CheckThat(!receiptTip && logTip && !pastLink,"record cue when prior totals hidden");
                    SimpleClick("turnRecord");
                    yield return end;
                    CheckThat(ShowingHistory && !StampTurn(5),"read record instead of stamping");
                    Select("turnRecord");
                    showHands=true;
                    yield return end;
                    CheckThat(!ShowingHistory && receiptTip,"recover previous suggestion");
                    doors++;
                } else {
                    CheckThat(oddsTip && !receiptTip && !logTip,"one probability cue");
                    Shot("brief-coach-odds");
                    SimpleClick("turnGuide");
                    yield return end;
                    CheckThat(turnGuide && !StampTurn(5),"read odds instead of stamping");
                    Activate("turnGuide");
                    yield return end;
                    CheckThat(!turnGuide && oddsTip,"return to probability cue");
                    doors++;
                }
                CheckThat(game.Now==now && turnTip==lesson && !t.Chosen(me),"no credit for opening details");
                SimpleClick(TurnButtons[lesson]);
                yield return end;
                CheckThat(t.Chosen(me) && (lesson==2?!coaching:turnTip==lesson+1),"credit manual selection "+lesson);
                if(lesson==2) break;
                for(int tick=0;tick<5000 && game.Phase!=Phase.Result && (!game.Picking || game.Turn.Id==id);tick++) {
                    local.Tick();
                    turnJournal.Observe(game);
                }
                yield return end;
            }
            ToggleCoach();
            CheckThat(coaching && turnTip==0,"T can restart the short guide");
            Debug.Log("FESTIVAL_BRIEF_LESSON_OK picks=3 tabs="+doors+" restart=1");
        }

        // Use the shipping buttons from title to title. Only shorten ticks
        // when no human decision is pending, and fix the test seed.
        IEnumerator CheckFirstRun()
        {
            var end=new WaitForEndOfFrame();
            ExitRoom();
            readStory=false;
            coaching=showHands=true;
            turnTip=0;
            ticketPointer=new Vector2(780,804);
            yield return end;
            SimpleClick("solo");
            yield return end;
            CheckThat(page==Page.Opening,"first story");
            SimpleClick("continue");
            yield return end;
            CheckThat(page==Page.Draft,"story leads to staff");
            SimpleClick("hero2");
            yield return end;
            turnRunSeed=FindQuickResult(true);
            marathonTurns=true;
            SimpleClick("start");
            marathonTurns=false;
            displayAt=Clock+180;
            yield return end;
            CheckThat(ShortPreview && !OnNight && me==2,"new player preview");
            int previews=0,picks=0,limit=24000;
            while(game.Phase!=Phase.Result && --limit>0) {
                if(game.Phase==Phase.Draw) {
                    yield return end;
                    CheckThat(ShortPreview && options[0].Id=="skip","next stage starts folded "+previews);
                    SimpleClick("skip");
                    previews++;
                    continue;
                }
                if(game.Picking && !game.Turn.Chosen(me)) {
                    yield return end;
                    SimpleCards();
                    SimpleClick(TurnButtons[picks%4]);
                    yield return end;
                    CheckThat(game.Turn.Chosen(me),"manual confirmation "+picks);
                    picks++;
                }
                local.Tick();
                turnJournal.Observe(game);
            }
            yield return end;
            CheckThat(limit>0 && picks>=3 && previews>1 && ShortResult && !coaching && game.Won,"first run result");
            SimpleClick("exit");
            yield return end;
            CheckThat(page==Page.Home && !network && game==null && !homeExtras,"home after full game");
            Debug.Log("FESTIVAL_BRIEF_PATH_OK stages="+previews+" choices="+picks+" exit=home");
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
                if(scene==0) yield return CheckFirstPicks();
                Debug.Log("FESTIVAL_BRIEF_LABELS scene="+scene+" simple="+initial+" full="+full);
            }
            yield return CheckFirstRun();
            ticketPointer=null;
            Debug.Log("FESTIVAL_BRIEF_OK scenes=4 rates=16 predictions=4 starts=4");
        }
    }
}
#endif
