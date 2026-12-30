using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // One ordinary first turn. All four gestures hit the opponent first,
        // then a teammate hits us. Stop on the visible contact, not the roll.
        // The first hit on us always fires a seal. First aid visibly
        // restores two HP to the same target without a second casualty.
        const uint TutorialDeal=3604103;
        enum TutorialStep { Off, Pick, Attack, EnemyHit, Ally, TeamHit, Remaining, Past, Summary }
        TutorialStep tutorial;
        bool tutorialFromSolo;
        bool Tutoring => tutorial!=TutorialStep.Off;
        string TutorialKey => ProfileKey("tutorial.turn");
        bool NeedsTutorial => PlayerPrefs.GetInt(TutorialKey,0)!=1;

        void EnterSolo()
        {
            nightMode=network=false;
            if(!readStory) { afterStory=Page.Draft; Go(Page.Opening); }
            else { Go(Page.Draft); focus=selected; }
        }

        void BeginTutorial(bool fromSolo)
        {
            if(page!=Page.Home || menu || network) return;
            tutorialFromSolo=fromSolo;
            nightMode=false;
            me=0;
            local=new PracticeRound(TutorialDeal,me,turns:true);
            game=local.State;
            for(int i=0;i<game.DrawTicks;i++) local.Tick();
            Go(Page.Game);
            ChangeTutorial(TutorialStep.Pick);
        }

        void ChangeTutorial(TutorialStep step)
        {
            tutorial=step;
            carry=0;
            focus=0;
            focusMouse=false;
            ClearChoices(options);
        }

        void EndTutorial(bool solo)
        {
            // Closing a voluntary preview early leaves the first solo lesson
            // available. An explicit skip from solo counts as a choice.
            if(tutorialFromSolo && tutorial!=TutorialStep.Summary) RememberTutorial();
            ChangeTutorial(TutorialStep.Off);
            tutorialFromSolo=false;
            local=null;
            game=null;
            me=selected;
            if(solo) EnterSolo();
            else Go(Page.Home);
        }

        void RememberTutorial()
        {
            if(!NeedsTutorial) return;
            PlayerPrefs.SetInt(TutorialKey,1);
            PlayerPrefs.Save();
        }

        void AdvanceTutorial(float elapsed)
        {
            var turn=game.Turn;
            if(tutorial==TutorialStep.Pick && turn.Chosen(me)) ChangeTutorial(TutorialStep.Attack);
            if(tutorial!=TutorialStep.Attack && tutorial!=TutorialStep.Ally && tutorial!=TutorialStep.Remaining) return;
            float budget=Mathf.Min(.25f,elapsed);
            while(TurnPace.Next(ref budget,ref carry,1)) {
                local.Tick();
                if(game.Phase!=Phase.Fight) {
                    // Never run the result or reward path, even if a later
                    // rule change makes this example end the round early.
                    EndTutorial(tutorialFromSolo);
                    return;
                }
                if(game.Picking && turn.Number>1) {
                    ChangeTutorial(TutorialStep.Past);
                    Tone(DealCue,.55f);
                    return;
                }
                if(tutorial==TutorialStep.Remaining || game.Latest==null ||
                    game.Now<game.Latest.At+HitBeat.Flight+4) continue;
                if(game.Hits.Count==1 && tutorial==TutorialStep.Attack) {
                    ChangeTutorial(TutorialStep.EnemyHit);
                    return;
                }
                if(game.Hits.Count==2 && tutorial==TutorialStep.Ally) {
                    ChangeTutorial(TutorialStep.TeamHit);
                    return;
                }
            }
        }

        bool TutorialKeys(Func<KeyCode,bool> down)
        {
            if(down(KeyCode.Escape) || down(KeyCode.JoystickButton1)) {
                TutorialAction(tutorial==TutorialStep.Summary?"tutorialHome":"tutorialExit");
                return true;
            }
            if(down(KeyCode.M)) { AdjustAudio("mute"); return true; }
            if(down(KeyCode.V)) { SetFeedback((feedback+2)%3); return true; }
            if(tutorial==TutorialStep.Pick) {
                if(BrowseTickets(down)) return true;
                // Only a visible button or card can consume a left click.
                if(down(KeyCode.Mouse0)) return false;
                int verb=GesturePressed(down);
                return verb!=0 && StampTurn(verb);
            }
            bool confirm=down(KeyCode.Space) || down(KeyCode.Return) || down(KeyCode.KeypadEnter) || down(KeyCode.JoystickButton0);
            if(tutorial==TutorialStep.Summary) {
                if(down(KeyCode.Tab) || down(KeyCode.RightArrow) || down(KeyCode.DownArrow)) MoveChoice(1);
                else if(down(KeyCode.LeftArrow) || down(KeyCode.UpArrow)) MoveChoice(-1);
                else if(confirm && focus<options.Count) TutorialAction(options[focus].Id);
                else return false;
                return true;
            }
            if(confirm || tutorial==TutorialStep.Past && down(KeyCode.Home)) {
                TutorialAction("tutorialNext");
                return true;
            }
            return false;
        }

        void TutorialAction(string id)
        {
            if(id=="tutorialExit") {
                Tone(0);
                EndTutorial(tutorialFromSolo);
                return;
            }
            if(tutorial==TutorialStep.Pick) {
                int card=Array.IndexOf(TurnButtons,id);
                if(card>=0) StampTurn(card+5);
                return;
            }
            if(tutorial==TutorialStep.Summary) {
                if(id!="tutorialSolo" && id!="tutorialHome") return;
                Tone(0);
                EndTutorial(id=="tutorialSolo");
                return;
            }
            if(id!="tutorialNext") return;
            switch(tutorial) {
                case TutorialStep.EnemyHit: ChangeTutorial(TutorialStep.Ally); break;
                case TutorialStep.TeamHit: ChangeTutorial(TutorialStep.Remaining); break;
                case TutorialStep.Past:
                    RememberTutorial();
                    ChangeTutorial(TutorialStep.Summary);
                    break;
                default: return;
            }
            Tone(0);
        }
    }
}
