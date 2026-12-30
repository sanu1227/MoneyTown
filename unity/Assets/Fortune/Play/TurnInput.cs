using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool automatic,turnGuide;
        enum GuidePage { Main, Black, Gold, Signal, Clause, Band, Visitor, Mask, Summary }
        GuidePage guidePage;
        bool blackGuide => guidePage==GuidePage.Black;
        bool goldGuide => guidePage==GuidePage.Gold;
        bool signalGuide => guidePage==GuidePage.Signal;
        bool clauseGuide => guidePage==GuidePage.Clause;
        bool bandGuide => guidePage==GuidePage.Band;
        int soloSpeed;
        bool SpeedControl => TurnFight && !network && local!=null && sample==null && !game.Turn.Online;
        int sentTurn=-1,noticedTurn=-1,openedTurn=-1,pickingTurn=-1;
        float pickingAt,sentAt;
        bool autoHeld;
        static readonly string[] TurnButtons={"turnHit","turnHop","turnDash","turnSlam"};
        static readonly string[] Gestures={"휘두르기","점프","돌진","내려찍기"};
        static readonly string[] PreviewTitles=Array.ConvertAll(Gestures,s=>s+" 미리 보기");
        bool TurnFight => InFight && game.Turn!=null;
        bool TicketsCovered => menu || ReadingNight || ShowingHistory || turnGuide || ComicOpen;
        bool CanGuide => page==Page.Game && game?.Turn!=null && !menu && !ReadingNight &&
            film==null && !albumOpen && !bingoOpen && !ShowingPrint && !receiptOpen && !endingOpen && !Watching;

        void ClearTurns()
        {
            coachNoticeUntil=0;
            sample=null;
            comic=null;
            turnJournal.Reset();
            reelTurn=resultTurn=-1;
            seatLinks=0;
            handRecall.Reset();
            ResetPeek();
            suppressRecap=false;
            turnGuide=autoHeld=false;
            sentTurn=noticedTurn=openedTurn=pickingTurn=browseTurn=raisedTurn=-1;
            shownTipTurn=manualTipTurn=firstPickTurn=-1;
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
            if(HasMasks && Down(KeyCode.O) && (turnGuide || !InFight || keys.Owner(KeyCode.O)<0)) {
                Activate("turnMasks"); return true;
            }
            if(HasVisitors && Down(KeyCode.U) && (turnGuide || !InFight || keys.Owner(KeyCode.U)<0)) {
                Activate("turnVisitors"); return true;
            }
            if(HasBands && BandKey()) { Activate("turnBands"); return true; }
            if(HasClauses && Down(KeyCode.Y) && (turnGuide || !InFight || keys.Owner(KeyCode.Y)<0)) {
                Activate("turnClauses"); return true;
            }
            if(HasSignals && Down(KeyCode.F9)) { Activate("turnSignals"); return true; }
            if(turnGuide) {
                if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) ToggleTurnGuide();
                else if(HasMasks && guidePage==GuidePage.Mask && (Down(KeyCode.PageUp) || Down(KeyCode.PageDown)))
                    Activate("turnMaskArea"+((maskPage+(Down(KeyCode.PageUp)?MaskTicket.Suits-1:1))%MaskTicket.Suits));
                else if(game.Turn.Expanded && Down(KeyCode.B)) Activate("turnBlack");
                else if(game.Turn.Gold && Down(KeyCode.G)) Activate("turnGold");
                else Navigate(pos,false);
                return true;
            }
            if(!TurnFight) return false;
            if(ReviewKeys(Down)) return true;
            if(Down(KeyCode.F3)) { Activate("turnAuto"); return true; }
            if(PaceKeys(Down) || BrowseTickets(Down)) return true;
            return turnJournal.Pinned && !Input.GetMouseButtonDown(0) &&
                WheelPicture(pos,Input.mouseScrollDelta.y);
        }

        bool PaceKeys(Func<KeyCode,bool> down)
        {
            if(!SpeedControl || !CanGuide || turnGuide || ShowingHistory || ComicOpen) return false;
            // The number row sends Equals on keyboards where + needs Shift.
            bool up=down(KeyCode.Equals) || down(KeyCode.Plus) || down(KeyCode.KeypadPlus);
            bool lower=down(KeyCode.Minus) || down(KeyCode.KeypadMinus);
            if(up==lower) return false;
            SetSoloPace(Mathf.Clamp(soloSpeed+(up?1:-1),0,2));
            return true;
        }

        void SetSoloPace(int speed)
        {
            if(speed==soloSpeed) return;
            soloSpeed=speed;
            Tone(0);
        }

        void ToggleTurnGuide()
        {
            if(!turnGuide && !CanGuide) return;
            turnGuide=!turnGuide;
            if(!turnGuide && CanRead && OnNight) readingFocus="turnGuide";
            guidePage=turnGuide && game.Phase!=Phase.Result?GuidePage.Summary:GuidePage.Main;
            buffered=0;
            if(!turnGuide && game.Phase==Phase.Result) { ReturnToResult("turnGuide"); return; }
            focus=0;
            ClearChoices(options);
        }

        bool GuideAction(string id)
        {
            if(!turnGuide && !CanGuide) return false;
            if(turnGuide && guidePage==GuidePage.Mask && HasMasks &&
                id.StartsWith("turnMaskZone",StringComparison.Ordinal) && int.TryParse(id.Substring(12),out int group) &&
                (uint)group<MaskTicket.Groups) {
                maskPage=group*MaskTicket.PerGroup+maskPage%MaskTicket.PerGroup;
                Tone(0);
                return true;
            }
            if(turnGuide && guidePage==GuidePage.Mask && HasMasks &&
                id.StartsWith("turnMaskArea",StringComparison.Ordinal) && int.TryParse(id.Substring(12),out int zone) &&
                (uint)zone<MaskTicket.Suits) {
                maskPage=zone;
                Tone(0);
                return true;
            }
            if(turnGuide && guidePage==GuidePage.Visitor && HasVisitors &&
                id.StartsWith("turnGuest",StringComparison.Ordinal) && int.TryParse(id.Substring(9),out int guest) &&
                (uint)guest<VisitorTicket.Guests) {
                visitorPage=guest;
                Tone(0);
                return true;
            }
            GuidePage target;
            switch(id) {
                case "turnSummary" when turnGuide && game.Phase!=Phase.Result: target=GuidePage.Summary; break;
                case "turnBase" when turnGuide: target=GuidePage.Main; break;
                case "turnBlack" when turnGuide && game.Turn.Expanded: target=GuidePage.Black; break;
                case "turnGold" when turnGuide && game.Turn.Gold: target=GuidePage.Gold; break;
                case "turnSignals" when HasSignals: target=GuidePage.Signal; break;
                case "turnClauses" when HasClauses: target=GuidePage.Clause; break;
                case "turnMasks" when HasMasks:
                    target=GuidePage.Mask;
                    if(MaskTicket.Is(game.Turn.Stub)) maskPage=MaskTicket.Suit(game.Turn.Stub);
                    break;
                case "turnVisitors" when HasVisitors:
                    target=GuidePage.Visitor;
                    if(VisitorTicket.Is(game.Turn.Stub)) visitorPage=VisitorTicket.Guest(game.Turn.Stub);
                    break;
                case "turnBands" when HasBands: target=GuidePage.Band; break;
                default: return false;
            }
            if(!turnGuide) ToggleTurnGuide();
            guidePage=target==guidePage?GuidePage.Main:target;
            ClearChoices(options);
            focus=0;
            Tone(0);
            return true;
        }

        void TurnAction(string id)
        {
            if(id.StartsWith("turnCut",StringComparison.Ordinal)) { ComicAction(id); return; }
            if(ComicOpen) return;
            if(id.StartsWith("turnFilm",StringComparison.Ordinal)) { CinemaAction(id); return; }
            if(id=="turnGuide") { ToggleTurnGuide(); return; }
            if(GuideAction(id)) return;
            bool pauseControl=PauseCard && (id=="turnAuto" || id=="turnPace");
            if(!TurnFight || menu && !pauseControl || ReadingNight || turnGuide) return;
            if(ReviewAction(id)) return;
            if(id=="turnDetails") { SwitchTurnView(); return; }
            if(id=="turnPace" && SpeedControl) { SetSoloPace((soloSpeed+1)%3); return; }
            if(id=="turnAuto") { automatic=!automatic; Tone(0); return; }
            if(id=="turnRecord") { inspecting=!inspecting; return; }
            int button=Array.IndexOf(TurnButtons,id);
            if(button>=0) StampTurn(button+5);
        }

        bool StampTurn(int verb,bool autoPick=false)
        {
            if(!TurnFight || !game.Picking || verb<5 || verb>8) return false;
            // F3 follows the room clock. A key or click meant for a panel
            // must never choose the card underneath it.
            if(TicketsCovered && !(network && automatic && autoPick)) return false;
            if(network && (link==null || link.Closed || room?.Playing!=true)) return false;
            var t=game.Turn;
            if(t.Chosen(me) || Mailing(t)) return false;
            if(network) _=link.Command("stamp",verb,room.Run,t.Id);
            else if(!local.Stamp(t.Id,verb)) return false;
            // Choosing the next card below a photo still counts if the player
            // actually saw this tip before opening the photo.
            manualTipTurn=!autoPick && coaching && sample==null && !automatic && shownTipTurn==t.Id?t.Id:-1;
            reelTurn=-1;
            postedCard=verb-5;
            manualReceipt=!autoPick && !automatic && !network && sample==null;
            sentTurn=t.Id;
            sentAt=Clock;
            Tone(PunchCue,.78f,.96f+(verb-5)*.047f);
            return true;
        }

        void AdvanceTurns()
        {
            if(!CanGuide || turnGuide || ShowingHistory || ComicOpen) browseTurn=-1;
            if(!CanGuide) turnGuide=false;
            // A live room may reach the results with a sheet still open.
            if(turnGuide && guidePage==GuidePage.Summary && game.Phase==Phase.Result) {
                guidePage=GuidePage.Main;
                focus=0;
                ClearChoices(options);
            }
            if(ComicOpen && (!CanComic || network && comicTurn!=game.Turn.Id)) CloseComic();
            if(reelTurn>=0 && (!PlayingPhoto || Clock-reelAt>=reelSize*PhotoSpan)) reelTurn=-1;
            if(!TurnFight) { if(game?.Turn!=null) inspecting=false; return; }
            var t=game.Turn;
            CreditTurnTip(t);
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
                // Hold Shift or pin a replay to read in solo play. A mouse
                // parked on a portrait must not stall automatic play.
                bool reading=!network && (PinnedReview || TicketsCovered || HoldingHands);
                if(autoHeld && !reading && !network) pickingAt=Clock;
                autoHeld=reading && automatic;
                if(automatic && !autoHeld && Clock-pickingAt>=.43f) StampTurn(5+((t.Id+me)%4),true);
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
