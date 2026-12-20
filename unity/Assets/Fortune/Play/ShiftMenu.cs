using System;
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
        int CurrentShift => page==Page.Lobby?room.Level:shiftLevel;
        bool ShiftPage => page==Page.Draft || page==Page.Home || page==Page.NightHome ||
            page==Page.Connect || page==Page.Lobby;
        bool ShiftOwner => page!=Page.Lobby || (me==0 && room.NewRules);
        static readonly int[] ShiftColors={0x92efc2,0x7cecff,Sun,0xffaf68,0xff8983,0xed9ffa};

        void ShiftButton(float x,float y,float width,float height=60)
        {
            int level=CurrentShift;
            Button("shiftMenu",(WaiverOn?"F4   약관   ·   ":ShowEnabled?"F4   특집   ·   ":"F4    난이도   ")+Shift.Names[level],x,y,width,height,
                ShiftColors[Array.IndexOf(Shift.Order,level)],21);
        }

        bool ShiftKeys(Vector2 pos)
        {
            if(!ShiftPage || menu) return false;
            if(ShowSetting && (shiftOpen || page==Page.NightHome || page==Page.Lobby) && Down(KeyCode.Y)) {
                Activate("shiftWaiver"); return true;
            }
            if(ShowSetting && Down(KeyCode.F9)) { Activate("shiftBroadcast"); return true; }
            if(Down(KeyCode.F4) && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt)) {
                Activate("shiftMenu"); return true;
            }
            if(!shiftOpen) return false;
            if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) Activate("shiftMenu");
            else Navigate(pos,false);
            return true;
        }

        void ShiftAction(string id)
        {
            if(!ShiftPage || menu) return;
            if(id=="shiftWaiver") {
                if(!CanSign) {
                    if(page==Page.Lobby) Say(room.ClauseRules?"방장만 약관을 바꿀 수 있어.":"모두 0.26 이상이어야 약관 체험을 켤 수 있어.");
                    return;
                }
                if(page==Page.Lobby) {
                    if(link!=null) _=link.Command("waiver",room.Waiver?0:1,room.Run);
                } else { waiverTour=!waiverTour; specialShow=false; }
                edit="";
                Tone(0);
                return;
            }
            if(id=="shiftBroadcast") {
                if(!CanSetShow) { Say(room.SignalRules?"방장만 방송을 바꿀 수 있어.":"모두 0.23 이상이어야 특집을 켤 수 있어."); return; }
                if(page==Page.Lobby) {
                    if(link!=null) _=link.Command("party",room.Party?0:1,room.Run);
                } else { specialShow=!specialShow; waiverTour=false; }
                edit="";
                Tone(0);
                return;
            }
            if(!shiftOpen) {
                if(id!="shiftMenu") return;
                edit="";
                shiftReturnFocus=focus;
                shiftOpen=true;
                focus=ShiftOwner?Array.IndexOf(Shift.Order,CurrentShift):Shift.Count;
            } else {
                if(id!="shiftMenu") {
                    if(!ShiftOwner || !int.TryParse(id.Substring(5),out int level) || !Shift.Valid(level)) return;
                    if(page==Page.Lobby && level!=room.Level && link!=null)
                        _=link.Command("level",level,room.Run);
                    shiftLevel=level;
                }
                shiftOpen=false;
                focus=shiftReturnFocus;
            }
            ClearChoices(options);
            Tone(0);
        }

        static string ShiftNote(int level) => level==1?"팀 20% 회복":level==2?"합동기 +3":level==3?"동료 피해 3 방어":
            level==4?"한 번 체력 1로 생존":"폭탄 75% · 케이크 1/256";
        void ShiftSheet()
        {
            int level=CurrentShift;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.86f);
            ui.Box(90,56,1420,792,Ink,20);
            ui.Box(90,57,1420,8,Sun);
            ui.Words("오늘 근무 강도",138,83,622,88,55,Sun,Left);
            string hint=page!=Page.Lobby?"혼자 할 때와 내가 만드는 방에 적용돼.":
                !room.NewRules?"구버전이 함께 있으면 보통 난이도로 진행해.":
                ShiftOwner?"방장이 바꾸면 모두 준비를 다시 눌러야 해.":"방장이 정한 난이도로 함께 출발해.";
            ui.Words(hint,144,178,1297,47,25,Milk,Left);
            ui.Words("현재    "+Shift.Names[level],868,105,343,59,31,Aqua,Right);
            for(int i=0;i<Shift.Order.Length;i++) {
                int value=Shift.Order[i];
                bool chosen=level==value;
                int color=ShiftColors[i];
                float x=139+(i%3)*447,y=245+(i/3)*214;
                bool hot=Area("shift"+value,x,y,426,194,ShiftOwner);
                if(hot) ui.Box(x-7,y-6,440,207,Aqua,14);
                ui.Box(x,y,426,194,chosen?color:Milk,12);
                ui.Box(x+1,y+2,12,189,color,8);
                ui.Words(Shift.Names[value],x+31,y+9,215,74,43,Ink,Left);
                if(chosen) {
                    ui.Box(x+287,y+21,110,44,Ink,9);
                    ui.Words("선택 중",x+287,y+20,110,45,20,Milk);
                } else {
                    for(int j=0;j<6;j++) ui.Box(x+277+j*19,y+55-5*j,14,11+5*j,Ink,2,j<=i?1:.16f);
                }
                ui.Words(Shift.Rules[value],x+34,y+85,367,46,26,Indigo,Left);
                bool plan=ShowSetting && (page!=Page.Lobby || room.BandRules);
                ui.Words(plan?(value==0?"둘째 길   /   완장 없음":NightBand.Jobs[value]+"   ·   "+ShiftNote(value)):Shift.Voices[value],
                    x+34,y+136,371,42,20,Ink,Left);
            }
            ui.Box(142,691,1316,1,White,0,.35f);
            if(ShowSetting) {
                ui.Words("적 공격은 최소 1, 방어는 그다음. 끝장 추첨은 그대로야.",145,699,741,46,22,Milk,Left);
                string mode=WaiverOn?"약관 체험   /   보스마다 다른 약관. 수첩·보상 제외.":
                    ShowEnabled?"특집 방송   /   첫 길과 보스 첫 턴에 방송. 수첩·보상 제외.":
                    page==Page.Lobby && !room.ClauseRules?room.SignalRules?"약관 체험은 모두 0.26 이상이어야 해.":"특집은 모두 0.23 이상, 약관은 0.26 이상부터 열려.":
                    "정규   /   방송은 종류당 1억 분의 1, 약관은 10억 분의 1.";
                ui.Words(mode,145,747,745,62,23,Aqua,Left);
                Button("shiftBroadcast",ShowEnabled?"F9   방송 끄기":"F9   특집 방송",
                    903,716,253,77,ShowEnabled?Sun:Aqua,22,CanSetShow);
                Button("shiftWaiver",WaiverOn?"Y   약관 끄기":"Y   약관 체험",
                    1174,716,263,77,WaiverOn?Sun:Milk,22,CanSign);
            } else {
                ui.Words("적이 우리 편에 주는 피해를 조정해. 최소 1, 방어 효과는 그 뒤에 적용돼.",145,705,1311,52,25,Milk,Left);
                ui.Words("행동과 사건을 뽑을 확률은 그대로야. 끝장 추첨과 되갚기는 제외돼.",145,758,1311,49,23,Aqua,Left);
            }
            Button("shiftMenu","Esc   닫기",1257,101,189,63,Milk,22);
        }
    }
}
