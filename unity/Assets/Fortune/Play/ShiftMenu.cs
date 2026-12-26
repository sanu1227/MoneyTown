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
            Button("shiftMenu",(page==Page.NightHome?"F4    난이도   ":WaiverOn?"F4   약관   ·   ":ShowEnabled?"F4   특집   ·   ":"F4    난이도   ")+Shift.Names[level],x,y,width,height,
                page==Page.Home || page==Page.Draft || page==Page.Connect && internet?Indigo:ShiftColors[Array.IndexOf(Shift.Order,level)],21);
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
            if(SurveyAction(id)) return;
            if(id=="shiftRegular" && page==Page.NightHome && !shiftOpen) {
                specialShow=waiverTour=false;
                Tone(0);
                return;
            }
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
                surveyNight=false;
                surveySeats=page==Page.Connect?2:4;
                shiftReturnFocus=focus;
                shiftOpen=true;
                focus=ShiftOwner?Array.IndexOf(Shift.Order,CurrentShift):Shift.Count+(ShowSetting?2:0);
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
        int surveySeats=4;
        bool surveyNight;
        bool SurveyPractice => page==Page.Draft && (trialZone>=0 || bossTrial);
        bool CanSurvey => !SurveyPractice && (page!=Page.Lobby || (room.Expedition?room.ScratchRules:room.GoldRules));
        int SurveySeats => page==Page.Lobby?Mathf.Clamp(room.Seats.Length,2,4):surveySeats;
        SurveyRoute SurveyMode => page==Page.Home?(surveyNight?SurveyRoute.Regular:SurveyRoute.Quick):
            WaiverOn?SurveyRoute.Contract:ShowEnabled?SurveyRoute.Broadcast:ShowSetting?SurveyRoute.Regular:SurveyRoute.Quick;

        // The preview only selects an offline sample. It may never issue a
        // room command, change the programme, or assign a different employee.
        bool SurveyAction(string id)
        {
            if(!shiftOpen || !CanSurvey || page==Page.Lobby) return false;
            if(id=="shiftRoute" && page==Page.Home) surveyNight=!surveyNight;
            else if(id=="shiftParty2" || id=="shiftParty3" || id=="shiftParty4") surveySeats=id[id.Length-1]-'0';
            else return false;
            Tone(0);
            return true;
        }

        void SurveyHeader(SurveyRoute route)
        {
            ui.Words("오늘 근무 강도",138,73,435,83,51,Sun,Left);
            if(!CanSurvey) {
                ui.Words("현재   "+Shift.Names[CurrentShift],866,89,342,56,31,Aqua,Right);
                string note=SurveyPractice?"연습에서는 한 판 전체의 승률과 시간을 표시하지 않아.":
                    room.Expedition && room.KickRules && !room.TuneRules?"야매 수리가 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.TuneRules && !room.ScratchRules?"복권이 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.DodgeRules && !room.KickRules?"퇴근 슛이 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.CharmRules && !room.DodgeRules?"피구가 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.DrinkRules && !room.CharmRules?"키링이 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.RescueRules && !room.DrinkRules?"리필이 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.ParadeRules && !room.RescueRules?"수습반이 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    room.Expedition && room.BonusRules && !room.ParadeRules?"퍼레이드가 없는 방이야. 이번 경기 확률은 입장 후 확인해.":
                    "이 방의 전투 규칙이 달라 승률과 시간을 표시하지 않아.";
                ui.Words(note,143,166,1275,53,26,Milk,Left);
                return;
            }
            string name=route==SurveyRoute.Quick?"빠른 한 판":route==SurveyRoute.Contract?"약관 체험":
                route==SurveyRoute.Broadcast?"특집 방송":"정규 원정";
            if(page==Page.Home)
                Button("shiftRoute",name+"    ›",559,87,220,59,Aqua,25);
            else ui.Words(name,541,82,225,66,31,Aqua,Right);
            if(page==Page.Lobby) {
                ui.Words(room.Seats.Length<2?"친구 초대 전   ·   2인 기준":"이 방   "+SurveySeats+"인",804,82,385,66,28,Milk,Right);
            } else {
                ui.Words("인원 비교",787,86,128,61,23,Milk,Right);
                for(int n=2;n<=4;n++) {
                    float x=939+(n-2)*93;
                    bool hot=Area("shiftParty"+n,x,87,83,59);
                    bool chosen=n==SurveySeats;
                    ui.Box(x,87,83,59,hot?Sun:chosen?Aqua:Indigo,7);
                    ui.Words(n+"인",x,87,83,58,25,hot || chosen?Ink:Milk);
                    if(chosen) ui.Box(x+18,152,48,4,Aqua,1);
                }
            }
            string what=route==SurveyRoute.Quick?"최종 승률":"막차 탈출률";
            ui.Words(SurveySeats+"인    "+what+"  ·  평균 시간",143,166,613,53,28,Milk,Left);
            ui.Words((route==SurveyRoute.Quick?"":"모든 장치 개방   /   ")+"각 1만 판   /   기본 속도   /   입력 대기 제외",
                731,168,713,50,23,Slate,Right);
        }

        SurveyRoute ChosenTour => waiverTour?SurveyRoute.Contract:specialShow?SurveyRoute.Broadcast:SurveyRoute.Regular;

        static string SurveyChance(ShiftSurvey cell) => cell.Wins/100+"."+(cell.Wins%100).ToString("00")+"%";
        static string SurveyTime(int seconds) => seconds<60?seconds+"초":seconds/60+"분 "+(seconds%60).ToString("00")+"초";

        string TravelRange(bool tour)
        {
            var route=tour?ChosenTour:SurveyRoute.Quick;
            int low=int.MaxValue,high=0;
            for(int n=2;n<=4;n++) {
                int seconds=new ShiftSurvey(route,n,shiftLevel).Seconds;
                int minutes=(seconds+30)/60;
                low=Mathf.Min(low,minutes);
                high=Mathf.Max(high,minutes);
            }
            return "약 "+low+(low==high?"":"~"+high)+"분";
        }

        void SurveyClock(float x,float y,float size,int ink)
        {
            ui.Oval(x,y,24*size,24*size,ink,3*size);
            ui.Box(x-1.5f*size,y-8*size,3*size,9*size,ink);
            ui.Line(new Vector2(x,y),new Vector2(x+6*size,y+3*size),3*size,ink);
        }

        void SurveyCard(float x,float y,int order,SurveyRoute route,bool chosen)
        {
            int value=Shift.Order[order];
            int color=ShiftColors[order];
            bool hot=Area("shift"+value,x,y,426,194,ShiftOwner);
            if(hot) ui.Box(x-7,y-6,440,207,Aqua,14);
            ui.Box(x,y,426,194,chosen?color:Milk,12);
            ui.Box(x+1,y+2,12,189,color,8);
            ui.Words(Shift.Names[value],x+31,y+6,114,66,39,Ink,Left);
            if(chosen) {
                ui.Box(x+140,y+18,90,40,Ink,7);
                ui.Words("선택 중",x+140,y+17,90,41,19,Milk);
            }
            ui.Words(Shift.Rules[value],x+32,y+65,203,42,24,Indigo,Left);
            if(CanSurvey) {
                var cell=new ShiftSurvey(route,SurveySeats,value);
                string wins=SurveyChance(cell);
                ui.Words(wins,x+240,y+5,152,69,36,Ink,Right);
                float gap=cell.Seconds<60?56:cell.Seconds<600?96:119;
                SurveyClock(x+377-gap,y+86,1,Indigo);
                ui.Words(SurveyTime(cell.Seconds),x+277,y+65,115,42,23,Indigo,Right);
                ui.Box(x+32,y+117,360,9,Ink,2,.15f);
                ui.Box(x+32,y+117,360f*cell.Wins/ShiftSurvey.Trials,9,Ink,2);
            } else {
                for(int j=0;j<6;j++) ui.Box(x+277+j*19,y+55-5*j,14,11+5*j,Ink,2,j<=order?1:.16f);
                ui.Box(x+32,y+117,360,2,Ink,0,.15f);
            }
            bool plan=route!=SurveyRoute.Quick && (page!=Page.Lobby || room.BandRules);
            ui.Words(plan?(value==0?"둘째 길   /   완장 없음":NightBand.Jobs[value]+"   ·   "+ShiftNote(value)):Shift.Voices[value],
                x+32,y+135,370,43,21,Ink,Left);
        }

        void ShiftSheet()
        {
            int level=CurrentShift;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.86f);
            ui.Box(90,56,1420,792,Ink,20);
            ui.Box(90,57,1420,8,Sun);
            var route=SurveyMode;
            for(int i=0;i<Shift.Order.Length;i++)
                SurveyCard(139+(i%3)*447,240+(i/3)*217,i,route,level==Shift.Order[i]);
            SurveyHeader(route);
            string hint=page!=Page.Lobby?SurveyPractice?"연습에서 고른 난이도는 다음 출발에도 쓰여.":
                page==Page.Connect?"방을 열면 여기서 고른 난이도로 시작해. 인원은 들어온 친구 수에 따라 달라져.":
                "혼자 하면 동료 셋과 4인으로 출발해. 인원 비교는 표시만 바꿔.":
                !room.NewRules?"구버전이 함께 있으면 보통 난이도로 진행해.":
                ShiftOwner?"난이도를 바꾸면 다 같이 다시 준비해야 해.":"방장이 정한 난이도로 함께 출발해.";
            ui.Box(142,691,1316,1,White,0,.35f);
            if(ShowSetting) {
                ui.Words(hint,145,699,736,46,22,Milk,Left);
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
                ui.Words(hint,145,705,1311,52,25,Milk,Left);
                ui.Words(page==Page.Home?"위쪽 경기 이름을 눌러 원정과 빠른 한 판을 비교해 봐. 난이도는 양쪽에 적용돼.":"적 공격은 최소 1, 방어는 그다음. 행동과 사건을 뽑을 확률은 그대로야.",145,758,1311,49,23,Aqua,Left);
            }
            Button("shiftMenu","Esc   닫기",1257,85,189,63,Milk,22);
        }
    }
}
