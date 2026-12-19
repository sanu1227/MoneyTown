using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool endingOpen;
        float endingAt;

        // This is a private view of a finished match. It must never send a vote,
        // affect the lobby timer, or hide a friend's invitation to a replay.
        bool CanReadEnding => page==Page.Game && session?.Phase==Phase.Result &&
            !menu && !albumOpen && !bingoOpen && !receiptOpen && !Watching && film==null;

        void ToggleEnding(bool open)
        {
            if(endingOpen==open || !CanReadEnding) return;
            endingOpen=open;
            printError=null;
            if(open) endingAt=Clock;
            focus=0;
            ClearChoices(options);
        }

        bool EndingKeys(Vector2 pointer)
        {
            if(!CanReadEnding) return false;
            if(Input.GetKeyDown(KeyCode.E)) {
                Activate(endingOpen?"closeEnding":"ending");
                return true;
            }
            if(!endingOpen) return false;
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton1))
                Activate("closeEnding");
            else if(Input.GetKeyDown(KeyCode.P)) Activate("photo");
            else if(Invited && Input.GetKeyDown(KeyCode.G)) AcceptFilm();
            else if(Input.GetKeyDown(KeyCode.M)) Activate("mute");
            else Navigate(pointer,false);
            return true;
        }

        void EndingTicket()
        {
            const float left=733,width=269;
            bool hot=Area("ending",left,30,width,68);
            float y=hot?27:30;
            int paper=hot?Sun:Milk;
            ui.Box(left-4,y-4,width+8,76,hot?Aqua:Ink);
            ui.Box(left,y,width,68,paper);
            ui.Box(left+5,y+5,width-10,58,Ink);
            ui.Box(left+8,y+8,width-16,52,paper);
            for(int j=0;j<6;j++) ui.Box(left+66,y+6+j*10,3,6,Ink);
            for(int j=0;j<2;j++) ui.Oval(left+j*width,y+34,23,23,Ink);
            ui.Words("E",left+13,y,52,65,29,Ink);
            ui.Words("뒷이야기   ›",left+74,y,182,65,27,Ink);
        }

        void Ending()
        {
            if(ShowingPrint) { DrawNews(); return; }
            const int ink=0x211b1a;
            float age=feedback==0?3:Clock-endingAt;
            if(session.Won) {
                ui.Art("Turnstile",-1,0,0,1600,900);
                ui.Balloon(52,62,407,231,239,403,true);
                ui.Words("잠깐, 얘 왜\n안 빠져?!",102,85,302,179,52,ink,lettering:lettering,rotation:5);
                if(age>=.65f) {
                    ui.Balloon(563,57,414,184,780,324);
                    ui.Words("나 원래 이래.",581,59,374,170,50,ink,lettering:lettering);
                }
                if(age>=1.42f) {
                    ui.Balloon(1131,92,426,203,1478,338);
                    ui.Words("방금 숨\n들이켰잖아.",1157,99,369,182,47,ink,lettering:lettering,rotation:-3);
                }
            } else {
                ui.Art("Refund",-1,0,0,1600,900);
                ui.Balloon(202,89,478,234,615,495);
                ui.Words("진짜 없네.\n그냥 집에 가자.",226,95,425,210,47,ink,lettering:lettering,rotation:3);
                if(age>=.65f) {
                    ui.Balloon(750,61,359,207,970,442);
                    ui.Words("이거 환불\n안 되나?",770,67,317,185,48,ink,lettering:lettering);
                }
                if(age>=1.42f) {
                    ui.Balloon(1178,145,390,162,1311,367);
                    ui.Words("…어느 부분을?",1200,150,346,144,44,ink,lettering:lettering,rotation:-2);
                }
            }
            Button("closeEnding","결산으로   Esc",1315,804,236,67,Sun,26);
            Button("photo","P   기념사진",1051,804,232,67,Milk,26);
            if(Invited) Invitation(true,comic:true);
            else if(printError!=null) {
                ui.Box(300,804,705,66,Ink,11);
                ui.Words(printError,310,804,685,65,25,Sun);
            }
        }
    }
}
