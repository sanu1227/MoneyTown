using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int browseTurn=-1,browseCard,postedCard;
        int raisedTurn=-1,raisedCard=-1;
        float raisedAt;

        static Rect TicketBounds(int i) => new Rect(335+311*i,601,300,131);
        bool Mailing(TurnState t) => sentTurn==t.Id && Clock-sentAt<.75f;
        bool Browsing(TurnState t) => !focusMouse && browseTurn==t.Id;
        // While choosing, movement is paused. An arrow bound to a gesture,
        // a cheer or history still belongs to that action.
        bool FreeArrows => keys.Owner(KeyCode.LeftArrow)<FightKeys.Attack &&
            keys.Owner(KeyCode.RightArrow)<FightKeys.Attack;

        // Keyboard navigation is opt-in for each hand. Neither an inherited
        // menu focus nor a cursor parked on a card changes Enter's quick pick.
        bool BrowseTickets(Func<KeyCode,bool> down)
        {
            if(!game.Picking) return false;
            var t=game.Turn;
            if(focusMouse || PinnedReview || !FreeArrows) browseTurn=-1;
            if(!PinnedReview && !(PreviewHandOpen && ShiftFree && HoldHands()) && !t.Chosen(me) && !Mailing(t) && FreeArrows &&
                (down(KeyCode.LeftArrow) || down(KeyCode.RightArrow))) {
                int step=down(KeyCode.RightArrow)?1:-1;
                browseCard=Browsing(t)?(browseCard+4+step)%4:step>0?0:3;
                browseTurn=t.Id;
                focusMouse=false;
                for(int i=0;i<options.Count;i++) if(options[i].Id==TurnButtons[browseCard]) { focus=i; break; }
                Tone(0);
                return true;
            }
            if(!down(KeyCode.Return) && !down(KeyCode.KeypadEnter) && !down(KeyCode.JoystickButton0)) return false;
            StampTurn(5+(Browsing(t) && !PinnedReview?browseCard:0));
            return true;
        }

        // Hovering never draws a number, sends a command or reads other picks.
        // Before the spin, only this client's own card may change a pose.
        int HoverTicket(TurnState t)
        {
            if(menu || turnGuide || ReadingNight || ShowingHistory || ComicOpen || PinnedReview ||
                (PreviewHandOpen && ShiftFree && HoldHands())) return -1;
            if(t.Chosen(me)) return t.Picks[me]-5;
            if(Mailing(t)) return postedCard;
            if(Browsing(t)) return browseCard;
            if(focusMouse)
                for(int i=0;i<4;i++) if(TicketBounds(i).Contains(previousMouse)) return i;
            return -1;
        }

        void RehearseTickets()
        {
            var t=game.Turn;
            if(!t.Picking && t.Step!=TurnStep.Spinning) return;
            int card=t.Picking?HoverTicket(t):-1;
            if(raisedTurn!=t.Id || card!=raisedCard) {
                raisedTurn=t.Id;
                raisedCard=card;
                raisedAt=Clock;
            }
            if(t.Picking) {
                if(feedback==2 && !menu && !turnGuide && !ReadingNight && !ShowingHistory && !PinnedReview)
                    RestingCrew(card);
                if(card<0) return;
            }
            float age=t.Picking?(Clock-raisedAt)*Frame.Rate:Mathf.Max(0,Present-t.At);
            float level=feedback==2?1:feedback==1?.35f:0;
            float amount=t.Picking?Smooth(age/2.4f):Hop(age/TurnTable.Spin);
            for(int i=0;i<game.Count;i++) {
                if(t.Picking && i!=me) continue;
                int choice=t.Picking?card:t.Picks[i]-5;
                if((uint)choice>=4) continue;
                ref var f=ref cast[i];
                f.Pose=StubPoses[choice];
                if(level==0) continue;
                float side=f.Left?-1:1;
                float hop=t.Picking?Hop(age/5):amount;
                float lift=choice==1?17:choice==3?9:3;
                float tilt=choice==1?-11:choice==2?10:choice==3?-7:4;
                f.Lift+=level*(lift*hop+(choice==1?7:1)*amount);
                f.Tilt+=side*level*tilt*amount;
                if(f.Pose!=1) PlantFoot(ref f,game.Players[i].Hero);
            }
        }

        // The ink impression stays on the stub when the other players are
        // still choosing and travels to the draw when the tray slides away.
        void PunchSeal(float cx,float cy,float size,float age)
        {
            float pop=feedback==2?1-Smooth(age/3):0;
            float r=size*(1+.23f*pop);
            ui.Oval(cx,cy,r+6,r+6,Ink);
            ui.Oval(cx,cy,r,r,Mint);
            ui.Oval(cx,cy,r*.83f,r*.83f,Ink,2.3f);
            var center=new Vector2(cx,cy);
            var elbow=center+new Vector2(-.06f,.16f)*r;
            ui.Line(center+new Vector2(-.235f,-.025f)*r,elbow,r*.115f,Ink);
            ui.Line(elbow,center+new Vector2(.215f,-.205f)*r,r*.115f,Ink);
        }

        void PunchedStub(TurnState t,float age)
        {
            float y=92+(feedback==2?9*Mathf.Pow(1-Smooth(age/5),2):0);
            int pick=t.Picks[me]-5;
            ui.Badge(579,y,441,61,Ink,12);
            ui.Box(587,y+5,205,51,Milk,9);
            ui.Oval(791,y+6,17,17,Ink);
            ui.Oval(791,y+55,17,17,Ink);
            ui.Words((t.TimedOut&(1<<me))!=0?"자동 선택":Gestures[pick],647,y+3,134,52,25,Ink);
            float seconds=age/Frame.Rate;
            int holes=TicketPress.Holes(seconds);
            if(feedback==0) ui.Words("추첨 중",803,y+2,202,54,27,Milk);
            else {
                ui.PressStrip(904,y+30,holes,feedback==2?seconds:-1);
                ui.Words("추첨 중",810,y+7,188,38,26,Ink);
            }
#if FESTIVAL_PROBE
            printedHoles=feedback>0?holes:0;
            pressCaption=ui.LastDropText;
#endif
            PunchSeal(619,y+30,39,age);
        }
    }
}
