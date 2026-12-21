#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int lessonFrame,introSeats,readySeats;
        UnityEngine.UI.Text pickPrompt,pastLabel,trayClock;

        void CheckEntrySeats(TurnState t)
        {
            int locks=0;
            for(int seat=0;seat<game.Count;seat++) if(t.Chosen(seat)) locks|=1<<seat;
            CheckThat(pickPrompt && pickPrompt.text=="동작 하나 선택" &&
                pickPrompt.cachedTextGenerator.fontSizeUsedForBestFit>=29 &&
                !pastLabel && introSeats==(1<<game.Count)-1 && readySeats==locks,"first pick and ready seats");
        }
        UnityEngine.UI.Text lessonText,replayCaption;

        IEnumerator CheckTurnLesson()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            nightMode=false; feedback=2; selected=2;
            bool original=coaching,oldHands=showHands;
            showHands=true;
            int signals=0;
            if(coaching) ToggleCoach();
            ToggleCoach();
            Practice(188);
            displayAt=Clock+90;
            yield return end;
            Select("skip");
            for(int pass=0;pass<=TurnTipCount;pass++) {
                int limit=5000;
                while(game.Phase!=Phase.Result && !game.Picking && --limit>0) local.Tick();
                yield return end;
                var t=game.Turn;
                CheckThat(t.Picking && shownTipTurn==t.Id && coaching && turnTip==Mathf.Max(0,pass-1),
                    "one inline lesson "+pass+" / "+turnTip+" at "+t.Id);
                if(pass==0) {
                    CheckEntrySeats(t);
                    for(int j=0;j<4*Frame.Rate && t.Ready<game.Count-1;j++) local.Tick();
                    yield return end;
                    CheckThat(t.Ready==game.Count-1 && !t.Chosen(me),"other seats first");
                    CheckEntrySeats(t);
                    int now=game.Now;
                    showHands=false; yield return end;
                    CheckThat(!pastLabel && introSeats==0 && game.Now==now && !t.Chosen(me),"explicit trait setting");
                    showHands=true; yield return end;
                }
                if(pass==2) {
                    CheckThat(!pickPrompt && introSeats==0 && pastLabel && pastLabel.text.Contains("지난 턴") &&
                        pastLabel.cachedTextGenerator.fontSizeUsedForBestFit>=19 &&
                        receiptTip && !oddsTip && lessonFrame==me && lessonText &&
                        t.Hits[me+1]==3 && t.Team[me+1]==2 && t.Foe[me+1]==0 &&
                        lessonText.text=="내 차례 합계   팀 +2" &&
                        lessonText.cachedTextGenerator.fontSizeUsedForBestFit>=19,"own result explanation");
                    var cut=options.Find(c=>c.Id=="turnCut");
                    CheckThat(cut.Active && cut.Bounds.Contains(new Vector2(770,167)) &&
                        options.FindAll(c=>c.Id=="turnCut").Count==1 && replayCaption &&
                        replayCaption.cachedTextGenerator.fontSizeUsedForBestFit>=19 &&
                        replayCaption.text.Contains("적만 칠게!") && replayCaption.text.EndsWith("피해 4"),
                        "one readable replay link");
                    int now=game.Now;
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && comicIndex==0 && comicTurn==t.Id && !t.Chosen(me),"replay previous joke");
                    Select("turnCutBack"); yield return end;
                    CheckThat(!ComicOpen && game.Now==now && turnTip==1 && !t.Chosen(me),"return without picking");
                    showHands=false;
                    yield return end;
                    CheckThat(!receiptTip && !pastLabel && lessonFrame==-1,"respect hidden totals");
                    showHands=true;
                    yield return end;
                    signals++;
                }
                if(pass==3) {
                    CheckThat(oddsTip && !receiptTip && lessonText && lessonText.text.StartsWith("F2") &&
                        lessonFrame<0,"odds hint");
                    int now=game.Now;
                    Select("turnGuide"); yield return end;
                    CheckThat(turnGuide && turnTip==2 && !t.Chosen(me) && game.Now==now,"read before stamping");
                    ToggleTurnGuide(); yield return end;
                    CheckThat(!turnGuide && oddsTip && shownTipTurn==t.Id,"odds hint restored");
                    signals++;
                }
                Shot("lesson"+pass);
                if(pass==0) {
                    automatic=true;
                    pickingAt=Clock-1;
                    AdvanceTurns();
                    automatic=false;
                } else {
                    Select(TurnButtons[pass-1]);
                    CheckThat(!StampTurn(8),"no second pick for an extra lesson");
                }
                yield return end;
                CheckThat(t.Chosen(me) && (pass<TurnTipCount?coaching && turnTip==pass:!coaching),
                    "credit only manual stamp "+pass);
                while(t.Picking && --limit>0) local.Tick();
                CheckThat(limit>0,"lesson spin");
            }
            ToggleCoach();
            CheckThat(coaching && turnTip==0 && manualTipTurn==-1,"can replay turn tips");
            if(!original) ToggleCoach();
            showHands=oldHands;
            CheckThat(signals==2,"both guidance cues");
            Debug.Log("FESTIVAL_TURN_TIPS_OK manual=3 auto=1 replay=1 cues=2");
        }

        void CheckPaceKeys(int scene)
        {
            var t=game.Turn;
            int before=game.Players[me].Inputs, ready=t.Ready;
            bool Step(KeyCode code,int want) => PaceKeys(k=>k==code) && soloSpeed==want &&
                t.Ready==ready && !t.Chosen(me) && game.Players[me].Inputs==before && game.Picking;
            CheckThat(soloSpeed==0 && Step(KeyCode.Minus,0) && Step(KeyCode.Equals,1) &&
                Step(KeyCode.KeypadPlus,2) && Step(KeyCode.Plus,2) && Step(KeyCode.KeypadMinus,1) &&
                Step(KeyCode.Minus,0) && !PaceKeys(k=>k==KeyCode.Plus || k==KeyCode.Minus) &&
                !PaceKeys(k=>k==KeyCode.J) && soloSpeed==0,"solo speed keys never stamp a move");
            Debug.Log("FESTIVAL_PACE_KEYS_OK scene="+scene);
        }

        IEnumerator CheckTicketPose(int scene)
        {
            var end=new WaitForEndOfFrame();
            var t=game.Turn;
            CheckPaceKeys(scene);
            int inputs=game.Players[me].Inputs,now=game.Now,ready=t.Ready;
            var before=new FightKeys();
            before.CopyFrom(keys);
            keys.Reset(true);
            bool Press(KeyCode k) => BrowseTickets(x=>x==k);
            focusMouse=true;
            CheckThat(Press(KeyCode.RightArrow) && browseCard==0 && Press(KeyCode.LeftArrow) && browseCard==3 &&
                !t.Chosen(me) && inputs==game.Players[me].Inputs && t.Ready==ready,"movement preset previews while paused");
            for(int slot=FightKeys.Attack;slot<FightKeys.Count;slot++) {
                keys.Reset(true);
                CheckThat(keys.Assign(slot,KeyCode.LeftArrow,true) && !Press(KeyCode.LeftArrow) &&
                    !Press(KeyCode.RightArrow) && !Browsing(t),"other arrow action takes priority "+slot);
            }
            keys.Reset(false);
            int[] originals=new int[game.Count];
            for(int i=0;i<originals.Length;i++) originals[i]=cast[i].Pose;
            for(int card=0;card<4;card++) {
                focusMouse=true;
                previousMouse=options.Find(c=>c.Id==TurnButtons[card]).Bounds.center;
                ui.Begin(); PaintPage();
                CheckThat(raisedCard==card && cast[me].Pose==StubPoses[card] && !visibleTurn.Active(me),"my own ticket "+card);
                for(int i=0;i<game.Count;i++)
                    if(i!=me) CheckThat(cast[i].Pose==originals[i],"no advance peek "+i);
                CheckThat(t.Ready==ready && game.Now==now && inputs==game.Players[me].Inputs &&
                    !t.Chosen(me) && game.Hits.Count==0,"hover is free");
            }
            previousMouse=new Vector2(642,649); // gap between the first two stubs
            ui.Begin(); PaintPage();
            CheckThat(raisedCard<0 && cast[me].Pose==0,"release over gap");
            previousMouse=ui.Pointer();
            focusMouse=true;
            CheckThat(Press(KeyCode.LeftArrow) && browseCard==3 && !focusMouse,"left starts at far end");
            for(int j=0;j<4;j++) {
                CheckThat(Press(KeyCode.RightArrow) && browseCard==j,"browse including wrap");
                yield return end;
                CheckThat(raisedCard==j && t.Ready==ready && !t.Chosen(me) && cast[me].Pose==StubPoses[j],"key pose "+j);
                if(scene==2 || j==scene) Shot("preview-"+scene+"-"+j);
            }
            feedback=0;
            yield return end;
            CheckThat(cast[me].Pose==StubPoses[3] && cast[me].Tilt==0 && cast[me].Lift==0,"static preview");
            feedback=2;
            if(scene==1) {
                testHoldHands=true;
                yield return end;
                CheckThat(raisedCard<0 && !t.Chosen(me),"hand held above preview");
                testHoldHands=null;
            }
            menu=true;
            ui.Begin(); PaintPage();
            CheckThat(raisedCard<0 && !t.Chosen(me),"menu clears preview");
            menu=false;
            focusMouse=true;
            previousMouse=ui.Pointer();
            CheckThat(Press(KeyCode.RightArrow) && Press(KeyCode.RightArrow) && browseCard==1,"browse after dismiss");
            CheckThat(Press(scene==0?KeyCode.Return:scene==1?KeyCode.KeypadEnter:KeyCode.JoystickButton0) &&
                t.Picks[me]==6 && !Press(KeyCode.RightArrow) && !StampTurn(7),"keep first punch");
            yield return end;
            CheckThat(raisedCard==1 && game.Players[me].Inputs==inputs+1 && game.Now==now,"punched once");
            Shot("punch-"+scene);
            keys.CopyFrom(before);
            int remaining=40;
            while(t.Picking && --remaining>0) local.Tick();
            CheckThat(t.Step==TurnStep.Spinning && t.Ready==game.Count,"all stamped");
            for(int j=0;j<3;j++) local.Tick();
            yield return end;
            CheckThat(t.Step==TurnStep.Spinning && game.Hits.Count==0 && t.Stub==0 && raisedCard<0,"still a sealed ticket");
            CheckThat(!ChoosingOption && !Press(KeyCode.Return),"repeated Enter cannot open controls during spin");
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && ChoosingOption,"keyboard navigation inside odds guide");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && !ChoosingOption,"resume with no background button focused");
            for(int i=0;i<game.Count;i++) CheckThat(cast[i].Pose==StubPoses[t.Picks[i]-5],"show pose at draw "+i);
            Shot("draw-"+scene);
            Debug.Log("FESTIVAL_TICKETS_OK scene="+scene+" hover=4 arrows=4 stamped=1 players="+game.Count);
        }
    }
}
#endif
