using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool automatic,turnGuide,blackGuide,goldGuide,signalGuide;
        int soloSpeed;
        bool SpeedControl => TurnFight && !network && local!=null && sample==null && !game.Turn.Online;
        int sentTurn=-1,noticedTurn=-1,openedTurn=-1,pickingTurn=-1;
        float pickingAt,sentAt;
        static readonly string[] TurnButtons={"turnHit","turnHop","turnDash","turnSlam"};
        static readonly string[] Gestures={"휘두르기","점프","돌진","내려찍기"};
        bool TurnFight => InFight && game.Turn!=null;
        bool CanGuide => page==Page.Game && game?.Turn!=null && !menu && !ReadingNight &&
            film==null && !albumOpen && !bingoOpen && !ShowingPrint && !receiptOpen && !endingOpen && !Watching;

        void ClearTurns()
        {
            sample=null;
            comic=null;
            turnJournal.Reset();
            turnGuide=false;
            sentTurn=noticedTurn=openedTurn=pickingTurn=-1;
            if(page!=Page.Lost && page!=Page.Waiting) automatic=false;
        }

        bool TurnKeys(Vector2 pos)
        {
            if(ComicKeys(pos) || CinemaKeys(pos)) return true;
            if(inspecting && TurnFight && !OnNight && !menu && !turnGuide) {
                if(Down(KeyCode.Escape) || Down(keys[FightKeys.History]) || Down(KeyCode.JoystickButton1))
                    inspecting=false;
                else Navigate(pos,false);
                return true;
            }
            if(!CanGuide && !turnGuide) return false;
            if(Down(KeyCode.F2)) { ToggleTurnGuide(); return true; }
            if(HasBands && BandKey()) { Activate("turnBands"); return true; }
            if(HasClauses && Down(KeyCode.Y) && (turnGuide || !InFight || keys.Owner(KeyCode.Y)<0)) {
                Activate("turnClauses"); return true;
            }
            if(HasSignals && Down(KeyCode.F9)) { Activate("turnSignals"); return true; }
            if(turnGuide) {
                if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) ToggleTurnGuide();
                else if(game.Turn.Expanded && Down(KeyCode.B)) Activate("turnBlack");
                else if(game.Turn.Gold && Down(KeyCode.G)) Activate("turnGold");
                else Navigate(pos,false);
                return true;
            }
            if(!TurnFight) return false;
            if(Down(KeyCode.F3)) { Activate("turnAuto"); return true; }
            if(game.Picking && (Down(KeyCode.Return) || Down(KeyCode.KeypadEnter) || Down(KeyCode.JoystickButton0))) {
                StampTurn(5);
                return true;
            }
            return false;
        }

        void ToggleTurnGuide()
        {
            if(!turnGuide && !CanGuide) return;
            turnGuide=!turnGuide;
            bandGuide=blackGuide=goldGuide=signalGuide=clauseGuide=false;
            focus=0;
            buffered=0;
            ClearChoices(options);
        }

        void TurnAction(string id)
        {
            if(id.StartsWith("turnCut",StringComparison.Ordinal)) { ComicAction(id); return; }
            if(ComicOpen) return;
            if(id.StartsWith("turnFilm",StringComparison.Ordinal)) { CinemaAction(id); return; }
            if(id=="turnGuide") { ToggleTurnGuide(); return; }
            if((id=="turnBands" || id=="turnBandsHint") && HasBands && (CanGuide || turnGuide)) {
                if(!turnGuide) ToggleTurnGuide();
                blackGuide=goldGuide=signalGuide=clauseGuide=false;
                bandGuide=!bandGuide; ClearChoices(options); focus=0; Tone(0); return;
            }
            if(id=="turnClauses" && HasClauses && (CanGuide || turnGuide)) {
                if(!turnGuide) ToggleTurnGuide();
                bandGuide=blackGuide=goldGuide=signalGuide=false;
                clauseGuide=!clauseGuide; ClearChoices(options); focus=0; Tone(0); return;
            }
            if(id=="turnSignals" && HasSignals && (CanGuide || turnGuide)) {
                if(!turnGuide) ToggleTurnGuide();
                bandGuide=clauseGuide=blackGuide=goldGuide=false;
                signalGuide=!signalGuide; ClearChoices(options); focus=0; Tone(0); return;
            }
            if(id=="turnBlack" && turnGuide && game.Turn.Expanded) {
                bandGuide=clauseGuide=signalGuide=goldGuide=false; blackGuide=!blackGuide; ClearChoices(options); focus=0; Tone(0); return;
            }
            if(id=="turnGold" && turnGuide && game.Turn.Gold) {
                bandGuide=clauseGuide=signalGuide=blackGuide=false; goldGuide=!goldGuide; ClearChoices(options); focus=0; Tone(0); return;
            }
            if(!TurnFight || menu || ReadingNight || turnGuide) return;
            if(id=="turnRecap" && game.Picking) { turnJournal.Pinned=!turnJournal.Pinned; Tone(0); return; }
            if(id=="turnPace" && SpeedControl) { soloSpeed=(soloSpeed+1)%3; Tone(0); return; }
            if(id=="turnAuto") { automatic=!automatic; Tone(0); return; }
            if(id=="turnRecord") { inspecting=!inspecting; return; }
            int button=Array.IndexOf(TurnButtons,id);
            if(button>=0) StampTurn(button+5);
        }

        bool StampTurn(int verb)
        {
            if(!TurnFight || !game.Picking || verb<5 || verb>8 || menu || ReadingNight || ShowingHistory || turnGuide || ComicOpen) return false;
            var t=game.Turn;
            if(t.Chosen(me) || (sentTurn==t.Id && Clock-sentAt<.75f)) return false;
            if(network) _=link.Command("stamp",verb,room.Run,t.Id);
            else if(!local.Stamp(t.Id,verb)) return false;
            sentTurn=t.Id;
            sentAt=Clock;
            Tone(PunchCue,.78f,.96f+(verb-5)*.047f);
            return true;
        }

        void AdvanceTurns()
        {
            if(!CanGuide) turnGuide=false;
            if(ComicOpen && (!CanComic || network && comicTurn!=game.Turn.Id)) CloseComic();
            if(!TurnFight) { if(game?.Turn!=null) inspecting=false; return; }
            var t=game.Turn;
            if(t.Picking) {
                if(pickingTurn!=t.Id) {
                    pickingTurn=t.Id; pickingAt=Clock;
                    buffered=0;
                    if(!menu && !turnGuide && !ReadingNight) {
                        focusMouse=true;
                        if(t.Number>1) Tone(DealCue,.55f);
                    }
                }
                // Auto still uses the same public operation. Hands change poses
                // only. Give manual input the first opportunity on each turn.
                if(automatic && Clock-pickingAt>=.43f) StampTurn(5+((t.Id+me)%4));
            }
            if(t.Step==TurnStep.Spinning && noticedTurn!=t.Id) {
                noticedTurn=t.Id;
                Tone(SpinCue,.63f);
            }
            if(t.Step==TurnStep.Showing && openedTurn!=t.Id) {
                openedTurn=t.Id;
                if(game.Now-t.At<8) Tone(RevealCue+(int)t.Kind,t.Kind==Surprise.Normal?.47f:.94f);
            }
        }
    }
}
