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

        Rect TicketBounds(int i) => new Rect(335+311*i,TrayTop+11,300,131);
        bool Mailing(TurnState t) => sentTurn==t.Id && Clock-sentAt<.75f;
        bool Browsing(TurnState t) => !focusMouse && browseTurn==t.Id;
        // While choosing, movement is paused. An arrow bound to a gesture,
        // a cheer or history still belongs to that action.
        bool FreeArrows => keys.Owner(KeyCode.LeftArrow)<FightKeys.Attack &&
            keys.Owner(KeyCode.RightArrow)<FightKeys.Attack;

        // A fresh hand has no implicit default. Enter first shows the card
        // that will be confirmed. Direct gesture keys still take one press.
        bool BrowseTickets(Func<KeyCode,bool> down)
        {
            if(!game.Picking) return false;
            var t=game.Turn;
            if(focusMouse || PinnedReview) browseTurn=-1;
            if(PinnedReview && SimpleFight) return BrowseReview(down);
            bool confirm=down(KeyCode.Return) || down(KeyCode.KeypadEnter) || down(KeyCode.JoystickButton0);
            if(PinnedReview || HoldingHands || t.Chosen(me) || Mailing(t)) return confirm;
            if(down(KeyCode.LeftArrow) || down(KeyCode.RightArrow)) {
                if(!FreeArrows) { browseTurn=-1; return false; }
                int step=down(KeyCode.RightArrow)?1:-1;
                browseCard=Browsing(t)?(browseCard+4+step)%4:step>0?0:3;
            } else if(confirm) {
                if(Browsing(t)) { StampTurn(5+browseCard); return true; }
                int pointer=HoverTicket(t);
                browseCard=pointer>=0?pointer:0;
            } else return false;
            browseTurn=t.Id;
            focusMouse=false;
            for(int i=0;i<options.Count;i++) if(options[i].Id==TurnButtons[browseCard]) { focus=i; break; }
            Tone(0);
            return true;
        }

        // Hovering never draws a number, sends a command or reads other picks.
        // Before the spin, only this client's own card may change a pose.
        int HoverTicket(TurnState t)
        {
            if(TicketsCovered || PinnedReview || HoldingHands) return -1;
            if(t.Chosen(me)) return t.Picks[me]-5;
            if(Mailing(t)) return postedCard;
            if(Browsing(t)) return browseCard;
            if(focusMouse)
                for(int i=0;i<4;i++) if(TicketBounds(i).Contains(previousMouse)) return i;
            return -1;
        }

        static float CardPoseAt(int card) => card==0?4:card==1?5:card==2?6:7;

        // Fit every preview to the public draw. A single quadratic keeps
        // the swing, jump, dash and slam on their ticket pose on tick 3
        // without a speed change there. No target or future result is used.
        static float RevealAge(int choice,float t)
        {
            const float peak=3f/TurnTable.Spin;
            return 12*t+(CardPoseAt(choice)-12*peak)*Hop(t)/Hop(peak);
        }

        // A single rehearsal on the local clock. The real draw can start at
        // any point and always owns the public pose from then on.
        static void PreviewGesture(ref Figure f,int hero,int card,float age)
        {
            if(age>=12) return;
            float side=f.Left?-1:1;
            float load=Hop(age/2);
            float tilt,step=0,air=0;
            int pose;
            switch(card) {
                case 0: // Wind up, swing through, then take the weight back.
                    pose=age<2?4:age<5.5f?2:age<9?5:0;
                    tilt=7*load-8*Hop((age-2)/4)+3*Hop((age-6)/5);
                    break;
                case 1: // Pull the feet up together. The shadow stays below.
                    pose=age<2?4:age<8?1:age<10?4:0;
                    air=Hop((age-2)/6)*(hero==0?.23f:hero==3?.33f:.29f);
                    tilt=-6*load-12*Hop((age-2)/4)+6*Hop((age-6)/2)-5*Hop((age-8)/3);
                    break;
                case 2: // A short run out and back, with the lead foot braced.
                    pose=age<2?4:age<5?1:age<9?4:0;
                    step=-.035f*load+.13f*(Smooth((age-2)/3)-Smooth((age-6)/5));
                    air=.07f*Hop((age-2)/3);
                    tilt=5*load-13*Hop((age-2)/3)-6*Hop((age-5)/4);
                    break;
                default: // Raise the prop, hit the low pose, recover.
                    pose=age<2?4:age<6?2:age<10?5:0;
                    air=.17f*Hop((age-2)/4);
                    tilt=5*load+9*Hop((age-2)/4)-8*Hop((age-6)/3)+2*Hop((age-9)/3);
                    break;
            }
            f.Pose=pose;
            f.Ground.x+=side*step*f.Size;
            f.Tilt+=side*tilt;
            f.Lift+=air*f.Size;
            if(pose!=1) PlantFoot(ref f,hero);
        }

        (int card,float age) localRehearsal;

        void ShowGesture(int seat,int card,float age)
        {
            PreviewGesture(ref cast[seat],game.Players[seat].Hero,card,age);
            if(seat==me) localRehearsal=(card,age);
        }

        void RehearseTickets()
        {
            localRehearsal=(-1,0);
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
                float elapsed=(Clock-raisedAt)*Frame.Rate;
#if FESTIVAL_PROBE
                elapsed=previewAge??elapsed;
#endif
                if(feedback==2) ShowGesture(me,card,elapsed);
                else if(feedback==0 || elapsed<7) cast[me].Pose=StubPoses[card];
                return;
            }

            float tDraw=Mathf.Clamp01((Present-t.At)/TurnTable.Spin);
            for(int i=0;i<game.Count;i++) {
                int choice=t.Picks[i]-5;
                if((uint)choice>=4) continue;
                if(feedback==2) {
                    ShowGesture(i,choice,RevealAge(choice,tDraw));
                    continue;
                }
                ref var f=ref cast[i];
                int hero=game.Players[i].Hero;
                f.Pose=StubPoses[choice];
                if(feedback==0) continue;
                float amount=.35f*Hop(tDraw);
                float side=f.Left?-1:1;
                float lift=choice==1?24:choice==3?10:4;
                float tilt=choice==1?-11:choice==2?10:choice==3?-7:4;
                f.Lift+=lift*amount;
                f.Tilt+=side*tilt*amount;
                if(f.Pose!=1) PlantFoot(ref f,hero);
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
