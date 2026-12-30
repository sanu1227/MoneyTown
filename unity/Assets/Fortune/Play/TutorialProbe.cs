#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Wait for the rendered stop, including the two flight ticks. Keep one
        // full real-time run. Accelerate repeats only by supplying frame time.
        IEnumerator ReachLesson(TutorialStep target,bool realtime)
        {
            var end=new WaitForEndOfFrame();
            for(int i=0;i<1200 && Tutoring && tutorial!=target;i++) {
                if(!realtime) {
                    AdvanceTutorial(.25f);
                    if(Tutoring) turnJournal.Observe(game);
                }
                yield return end;
            }
            CheckThat(tutorial==target,"lesson "+target+" stopped at "+tutorial);
            int now=game.Now;
            yield return end;
            CheckThat(game.Now==now && carry==0,"wait for player "+target);
        }

        IEnumerator CheckTutorial()
        {
            var end=new WaitForEndOfFrame();
            bool Key(KeyCode key) => TutorialKeys(k=>k==key);
            bool StartKey(KeyCode key) => HomeNumber(k=>k==key);
            selected=3;
            readStory=false;
            coaching=true;
            int shifts=Notes.Shifts,album=collected,level=shiftLevel;
            int draws=0;
            probeDifficulty=()=>{ draws++; return 2; };
            CheckThat(NeedsTutorial && link==null,"new lesson profile");
            EntryLabel("튜토리얼",27,"tutorial");
            Shot("tutorial-home");
            SimpleClick("multi");
            yield return end;
            CheckThat(page==Page.Connect && !Tutoring && NeedsTutorial && link==null,"no lesson on multiplayer");
            ExitRoom();
            yield return end;
            SimpleClick("tutorial");
            yield return end;
            CheckThat(!tutorialFromSolo && tutorial==TutorialStep.Pick,"manual lesson");
            SimpleClick("tutorialExit");
            yield return end;
            CheckThat(page==Page.Home && NeedsTutorial && !readStory,"preview exit");
            CheckThat(StartKey(KeyCode.Alpha1),"first solo");
            yield return end;
            CheckThat(tutorialFromSolo && tutorial==TutorialStep.Pick && !readStory,"guide before story");
            SimpleClick("tutorialExit");
            yield return end;
            CheckThat(!NeedsTutorial && !Tutoring && page==Page.Opening && local==null && game==null,"skip to story");
            SimpleClick("continue");
            yield return end;
            CheckThat(page==Page.Draft && selected==3 && focus==3,"preserve crew");
            SimpleClick("back");
            yield return end;
            SimpleClick("solo");
            yield return end;
            CheckThat(page==Page.Draft && !Tutoring,"skip remembered");
            SimpleClick("back");
            yield return end;
            PlayerPrefs.DeleteKey(TutorialKey);
            coaching=false;
            ticketPointer=new Vector2(970,612);
            for(int i=0;i<4;i++) {
                bool first=i==0;
                showHands=i!=3;
                feedback=i%3;
                detailedBattle=i==3;
                if(i==1) { keys.Reset(true); ControlHints(); }
                if(first) SimpleClick("solo");
                else if(i==1) SimpleClick("tutorial");
                else CheckThat(StartKey(KeyCode.T),"replay with T");
                yield return end;
                CheckThat(tutorial==TutorialStep.Pick && tutorialFromSolo==first && !network &&
                    SimpleFight && me==0 && selected==3 && readStory && game.Picking && !automatic,
                    "returning player can learn "+i);
                EntryControls("tutorialExit","turnHit","turnHop","turnDash","turnSlam");
                for(int j=0;j<4;j++) {
                    CheckThat(TicketBounds(j)==SimpleTarget(TurnButtons[j]),"normal ticket regions");
                    CheckStripLabel(entryActions[j],Gestures[j]);
                    CheckStripLabel(entryKeys[j],TurnKey(j));
                }
                int start=game.Now;
                Key(KeyCode.F3); Key(KeyCode.F2); Key(KeyCode.Home);
                CheckThat(ClickOption(new Vector2(820,410)) && !Key(KeyCode.Mouse0) && !game.Turn.Chosen(me),"no ground selection");
                AdvanceTutorial(10);
                yield return end;
                CheckThat(game.Now==start && !game.Turn.Chosen(me) && !turnGuide && !automatic,"no timeout or autoplay");
                EntryLabel("건우의 동작을 골라 보세요",30);
                EntryLabel("동작만 달라요. 누가 맞거나 회복할지는 무작위예요.",22);
                if(first) Shot("tutorial-pick");
                if(i==0) SimpleClick("turnHit");
                if(i==1) {
                    CheckThat(Key(KeyCode.Return) && !game.Turn.Chosen(me),"first Enter is a preview");
                    yield return end;
                    EntryLabel("Enter로 확정",27);
                    CheckThat(Key(KeyCode.Space),"jump binding");
                }
                if(i==2) CheckThat(Key(KeyCode.X),"remapped dash");
                if(i==3) {
                    CheckThat(Key(KeyCode.LeftArrow),"preview left");
                    yield return end;
                    CheckThat(raisedCard==3 && Browsing(game.Turn),"keyboard preview");
                    Shot("tutorial-remap");
                    CheckThat(Key(KeyCode.KeypadEnter),"preview choice");
                }
                CheckThat(game.Turn.Picks[me]==5+i && !StampTurn(5+(i+1)%4),"one stamp");
                yield return end;
                Key(KeyCode.Return);
                yield return ReachLesson(TutorialStep.EnemyHit,first);
                EntryControls("tutorialExit","tutorialNext");
                var h=renderBeat.Hit;
                CheckThat(renderBeat.Landed && h.From==0 && h.Verb==i+5 && h.To<0 && h.Delta==-4 &&
                    renderBeat.Team==80 && renderBeat.Enemy==24,"first contact "+i);
                EntryLabel("적 체력    28 → 24",27);
                if(first || i==2) Shot("tutorial-hit"+i);
                if(i==0) SimpleClick("tutorialNext"); else Key(i==1?KeyCode.Space:KeyCode.Return);
                yield return ReachLesson(TutorialStep.TeamHit,first);
                EntryControls("tutorialExit","tutorialNext");
                h=renderBeat.Hit;
                CheckThat(renderBeat.Landed && h.From==2 && h.To==0 && h.Verb==6 && h.Delta==-4 &&
                    renderBeat.Team==76 && renderBeat.Enemy==24,"friendly contact "+i);
                EntryLabel("팀 체력    80 → 76",27);
                for(int actor=0;actor<game.Count;actor++)
                    CheckThat(balloons[actor].width==0,"no chatter behind the lesson panel");
                if(first || i==2) Shot("tutorial-team"+i);
                Key(KeyCode.JoystickButton0);
                yield return end;
                EntryLabel("건우의 도장   ·   맞으면 팀 체력 +2",22);
                if(first) {
                    for(int k=0;k<180 && game.Hits.Count<4;k++) {
                        if(game.Hits.Count==3 && renderBeat.Landed && renderBeat.Team==78) {
                            Shot("tutorial-aid");
                            break;
                        }
                        yield return end;
                    }
                    CheckThat(game.Hits.Count==3 && renderBeat.Team==78,"automatic seal heals at contact");
                }
                yield return ReachLesson(TutorialStep.Past,first);
                CheckThat(game.Turn.Number==2 && game.Picking && turnJournal.Ready(game) &&
                    game.Hits.Count==6 && !game.Turn.Chosen(me),"past turn available");
                EntryLabel(showHands?"Enter   지난 턴":"Enter   기록",24,"tutorialNext");
                if(first) Shot("tutorial-past");
                if(first) Key(KeyCode.Home);
                else if(i==1) Key(KeyCode.Return);
                else SimpleClick("tutorialNext");
                yield return end;
                EntryControls("tutorialSolo","tutorialHome");
                CheckThat(tutorial==TutorialStep.Summary && !NeedsTutorial && focus==0 &&
                    game.Turn.Foe[4]==4 && !game.Turn.Chosen(me),"review without input leak");
                VisibleLines("팀   80 → 70"); VisibleLines("적   28 → 24"); VisibleLines("적  +4");
                EntryLabel("건우 피해 4",22);
                EntryLabel("건우 도장",22);
                EntryLabel("응급처치   ›   건우 회복 2",22);
                EntryLabel("우리 팀  -4",22);
                EntryLabel("우리 팀  +2",22);
                EntryLabel("꿀꺽통 회복 4",22);
                if(first) Shot("tutorial-results");
                if(i==0) Key(KeyCode.Return);
                if(i==1) {
                    var before=EntryLabel("메인 메뉴",28,"tutorialHome");
                    Key(KeyCode.LeftArrow);
                    yield return end;
                    var after=EntryLabel("메인 메뉴",28,"tutorialHome");
                    CheckThat(ChoosingOption && focus==1 && after.y<before.y,"summary keyboard highlight");
                    Shot("tutorial-focus");
                    Key(KeyCode.Return);
                }
                if(i==2) SimpleClick("tutorialHome");
                if(i==3) Key(KeyCode.Escape);
                yield return end;
                CheckThat(!Tutoring && page==(first?Page.Draft:Page.Home) && !network && link==null &&
                    game==null && local==null && selected==3 && !coaching && turnTip==0 && showHands==(i!=3) &&
                    detailedBattle==(i==3) && shifts==Notes.Shifts && album==collected &&
                    shiftLevel==level && draws==0,"clean exit "+i);
                if(first) { SimpleClick("back"); yield return end; }
            }
            SimpleClick("solo");
            yield return end;
            CheckThat(page==Page.Draft && focus==3,"completion remembered");
            SimpleClick("start");
            yield return end;
            CheckThat(!Tutoring && me==3 && !OnNight && game.Phase==Phase.Draw && game.Turn.Level==2 &&
                draws==1 && local.State==game && game.Hits.Count==0,"fresh random match after lesson");
            probeDifficulty=null;
            Debug.Log("FESTIVAL_TUTORIAL_OK picks=4 stops=2 history=1 skip=1 replay=3 levelDraws=1");
        }
    }
}
#endif
