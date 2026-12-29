using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shiftLevel,shiftReturnFocus;
        bool shiftOpen,specialShow,waiverTour;
        bool ShowSetting => page==Page.Lobby?room.Expedition:page==Page.NightHome ||
            nightMode && (page==Page.Draft || page==Page.Connect) && trialZone<0 && !bossTrial;
        bool ShowEnabled => ShowSetting && (page==Page.Lobby?room.Party:specialShow);
        bool WaiverOn => ShowSetting && (page==Page.Lobby?room.Waiver:waiverTour);
        bool CanSign => ShowSetting && ShiftOwner && (page!=Page.Lobby || room.ClauseRules);
        bool CanSetShow => ShowSetting && ShiftOwner && (page!=Page.Lobby || room.SignalRules);
        bool ShiftOwner => page!=Page.Lobby || (me==0 && room.NewRules);

        string AdventureWarning => (WaiverOn?"보스 규칙":"방송 사고")+"    ·    기록·보상 없음";

        void ShiftButton(float x,float y,float width,float height=60)
        {
            if(!ShowSetting) return;
            Button("shiftMenu","F4   특수 규칙",
                x,y,width,height,Indigo,22);
        }

        bool ShiftKeys(Vector2 pos)
        {
            if(!ShowSetting || menu || edit!="") return false;
            if(Down(KeyCode.F4) && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt)) {
                Activate("shiftMenu"); return true;
            }
            if(Down(KeyCode.F9)) { Activate(ShowEnabled?"shiftRegular":"shiftBroadcast"); return true; }
            if((shiftOpen || page==Page.NightHome || page==Page.Lobby) && Down(KeyCode.Y)) {
                Activate(WaiverOn?"shiftRegular":"shiftWaiver"); return true;
            }
            if(!shiftOpen) return false;
            if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) Activate("shiftMenu");
            else Navigate(pos,false);
            return true;
        }

        void ShiftAction(string id)
        {
            if(!ShowSetting || menu) return;
            if(id=="shiftMenu") {
                if(!shiftOpen) {
                    edit="";
                    shiftReturnFocus=focus;
                    focus=!CanSetShow && !CanSign?3:WaiverOn?2:ShowEnabled?1:0;
                } else focus=shiftReturnFocus;
                shiftOpen=!shiftOpen;
                ClearChoices(options);
                Tone(0);
                return;
            }
            // The three rows are choices. Confirming the selected row again
            // must not send a rule change or cancel another player's ready.
            if(id=="shiftBroadcast" && ShowEnabled || id=="shiftWaiver" && WaiverOn) return;
            if(id=="shiftRegular") {
                if(!ShowEnabled && !WaiverOn) return;
                id=WaiverOn?"shiftWaiver":"shiftBroadcast";
            }
            if(id!="shiftWaiver" && id!="shiftBroadcast") return;
            bool contract=id=="shiftWaiver";
            if(contract?!CanSign:!CanSetShow) {
                if(page==Page.Lobby) Say(me==0?"참가자 모두 최신 버전이 필요합니다.":"방장만 설정을 바꿀 수 있습니다.");
                return;
            }
            if(page==Page.Lobby) {
                if(link!=null) _=link.Command(contract?"waiver":"party",(contract?room.Waiver:room.Party)?0:1,room.Run);
            } else {
                waiverTour=contract && !waiverTour;
                specialShow=!contract && !specialShow;
            }
            Tone(0);
        }

        void ShiftSheet()
        {
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.80f);
            ui.Box(281,128,1038,644,Ink,18);
            ui.Box(281,128,1038,7,Sun);
            ui.Words("특수 규칙",342,165,656,72,47,White,Left);
            ModeRow("shiftRegular","기본","여섯 구역을 돌며 장비를 모읍니다.",273,!ShowEnabled && !WaiverOn,CanSetShow || CanSign);
            ModeRow("shiftBroadcast","방송 사고","각 구역의 첫 전투와 보스전에서 무작위 사건이 일어납니다.",385,ShowEnabled,CanSetShow);
            ModeRow("shiftWaiver","보스 규칙","보스를 만날 때마다 새로운 규칙이 적용됩니다.",497,WaiverOn,CanSign);
            ui.Words("특수 규칙을 켜면 기록과 보상이 남지 않습니다.",344,623,936,48,26,Sun,Left);
            if(page==Page.Lobby)
                ui.Words(me!=0?"방장만 설정을 바꿀 수 있습니다.":!CanSetShow || !CanSign?"일부 참가자의 버전에서는 설정이 제한됩니다.":
                    "설정을 바꾸면 전원 다시 준비해야 합니다.",344,675,928,46,23,Milk,Left);
            Button("shiftMenu","Esc   닫기",1056,171,195,62,Milk,23);
        }

        void ModeRow(string id,string label,string line,int y,bool current,bool enabled)
        {
            Button(id,label,342,y,242,88,current?Aqua:Indigo,28,enabled);
            ui.Words(line,617,y,635,86,24,current?Aqua:Milk,Left);
        }
    }
}
