using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly FightKeys keys=new FightKeys();
        readonly FightKeys pendingKeys=new FightKeys();
        static readonly Func<KeyCode,bool> Down=Input.GetKeyDown,Held=Input.GetKey;
        bool keyEditor,historyOpen,suppressHistory;
        int listening=-1;
        KeyCode contested;
        string keyWarning;
        string moveKey,attackKey,dodgeKey,dashKey,slamKey,cheerKeys,historyKey,historyHint,historyClose;
        string fightHelp,cheerHelp,turnHelp,turnCheers;
        string[] queuedInput,lastGesture;
        string BindingId {
            get {
#if FESTIVAL_PROBE
                return ProfileKey("controls.v1");
#else
                return "festival.controls.v1";
#endif
            }
        }
        void ReadControls()
        {
            keys.Reset(false);
            keys.Load(PlayerPrefs.GetString(BindingId,""));
            ControlHints();
        }
        string quickLogHint,nightLogHint;
        void ControlHints()
        {
            moveKey=keys.Four(0);
            attackKey=keys.Key(FightKeys.Attack)+" / "+keys.Key(FightKeys.ExtraAttack);
            dodgeKey=keys.Key(FightKeys.Dodge);
            dashKey=keys.Key(FightKeys.Dash);
            slamKey=keys.Key(FightKeys.Slam);
            cheerKeys=keys.Four(FightKeys.Cheer);
            historyKey=keys.Key(FightKeys.History);
            string mode=keys.ToggleHistory?" 한 번":" 길게";
            historyHint=historyKey+mode;
            string how=FightKeys.Display(keys[FightKeys.History])+mode+"  ·  ";
            quickLogHint=how+"전투 기록";
            nightLogHint=how+"장비";
            historyClose=keys.ToggleHistory?historyKey+" 다시 눌러 닫기":historyKey+" 놓으면 닫기";
            queuedInput=InputLabels(" 대기");
            lastGesture=InputLabels(" 시도");
            LessonKeys[0]=moveKey;
            LessonKeys[1]=attackKey;
            LessonKeys[2]=dodgeKey;
            LessonKeys[3]=dashKey;
            LessonKeys[4]=slamKey;
            LessonKeys[5]=cheerKeys;
            LessonKeys[6]=historyKey;
            fightHelp=moveKey+" 이동   "+attackKey+" 공격   "+dodgeKey+" 회피   "+dashKey+" 파고들기   "+slamKey+" 찍기";
            turnHelp=TurnKey(0)+" "+Gestures[0]+"    "+TurnKey(1)+" "+Gestures[1];
            turnHelp+="    "+TurnKey(2)+" "+Gestures[2]+"    "+TurnKey(3)+" "+Gestures[3];
            turnCheers=keys.Key(8)+" ㅋㅋㅋ   "+keys.Key(9)+" 미안!   "+keys.Key(10)+" 최고!   "+keys.Key(11)+" 억울해!";
            cheerHelp=turnCheers+"   T 조작 안내";
        }

        int GesturePressed(Func<KeyCode,bool> down)
        {
            for(int i=FightKeys.Slam;i>=FightKeys.Attack;i--)
                if(down(keys[i])) return i+1;
            return down(keys[FightKeys.ExtraAttack])?FightKeys.Attack+1:0;
        }

        void ReadFightControls(Func<KeyCode,bool> down,Func<KeyCode,bool> held)
        {
            if(keys.ToggleHistory) {
                if(down(keys[FightKeys.History])) historyOpen=!historyOpen;
            } else {
                bool reading=held(keys[FightKeys.History]);
                if(!reading || down(keys[FightKeys.History])) suppressHistory=false;
                historyOpen=reading && !suppressHistory;
            }
            if(OnNight && historyOpen) { buffered=0; return; }
            for(int i=0;i<4;i++) if(down(keys[FightKeys.Cheer+i])) {
                SendCheer(i+1);
                break;
            }
            // Buttons consume mouse clicks before remapped shortcuts.
            int press=GesturePressed(down),walk=0;
            for(int i=3;i>=0 && press==0;i--)
                if(down(keys[i])) press=i+1;
            for(int i=3;i>=0 && press==0;i--)
                if(held(keys[i])) { walk=i+1; break; }
            CombatInput(press,walk);
        }

        void ResetCapture(int nextFocus)
        {
            focus=nextFocus;
            listening=-1;
            contested=KeyCode.None;
            keyWarning="";
            ClearChoices(options);
        }

        bool presetSelected;
        void KeyAction(string id)
        {
            if(id=="keyEdit") {
                keyEditor=true;
                presetSelected=false;
                pendingKeys.CopyFrom(keys);
                ResetCapture(0);
            } else if(id=="keySave" || id=="keyDiscard") {
                if(id=="keySave") {
                    keys.CopyFrom(pendingKeys);
                    PlayerPrefs.SetString(BindingId,keys.Serialize());
                    PlayerPrefs.Save();
                    ControlHints();
                    if(page==Page.Game && game?.Phase==Phase.Draw) bingoHint=CardHint();
                }
                keyEditor=false;
                ResetCapture(0);
            } else if(id=="keyDefault" || id=="keyArrows") {
                bool keep=id=="keyArrows" && pendingKeys.ToggleHistory;
                presetSelected=true;
                pendingKeys.Reset(id=="keyArrows");
                pendingKeys.ToggleHistory=keep;
            } else if(id=="keyHistory") {
                pendingKeys.ToggleHistory=!pendingKeys.ToggleHistory;
            } else if(id=="keyKeep" || id=="keySwap") {
                if(id=="keySwap" && contested!=KeyCode.None) pendingKeys.Assign(listening,contested,true);
                ResetCapture(Array.IndexOf(KeyOrder,listening));
            } else {
                int slot=Array.IndexOf(KeyIds,id);
                if(slot<0) return;
                ResetCapture(0);
                listening=slot;
            }
        }

        void ListenForKey(KeyCode code)
        {
            if(listening<0) return;
            if(pendingKeys.Assign(listening,code)) {
                ResetCapture(Array.IndexOf(KeyOrder,listening));
            } else if(pendingKeys.Owner(code)>=0) {
                contested=code;
                focus=0;
                ClearChoices(options);
            } else {
                keyWarning="그 키는 쓸 수 없어.  M · T · V와 메뉴 키는 남겨 둬.";
            }
        }

        static int MoveInControls(int current,int horizontal,int vertical)
        {
            const int stepRow=10, actions=FightKeys.Count;
            // Two columns of five, four movement keys, then the five bottom buttons.
            if(horizontal==0 && vertical==0) return current;
            if(current>=actions) {
                if(horizontal!=0) return actions+(current-actions+horizontal+5)%5;
                if(vertical>0) return current<actions+3?0:5;
                return stepRow+Mathf.Max(0,current-actions-1);
            }
            if(current>=stepRow) {
                if(horizontal!=0) return stepRow+(current-stepRow+horizontal+4)%4;
                if(vertical<0) return current<stepRow+2?4:9;
                return actions+1+current-stepRow;
            }
            if(horizontal!=0) return current<5?current+5:current-5;
            int row=current%5+vertical;
            if(row<0) return current<5?actions:actions+4;
            if(row>4) return current<5?stepRow:stepRow+2;
            return current+vertical;
        }

        bool NavigateSheet()
        {
            if(listening>=0 || options.Count!=KeyOrder.Length+5) return false;
            int dx=Down(KeyCode.RightArrow)?1:Down(KeyCode.LeftArrow)?-1:0;
            int dy=Down(KeyCode.DownArrow)?1:Down(KeyCode.UpArrow)?-1:0;
            if(dx==0 && dy==0) return false;
            focusMouse=false;
            focus=MoveInControls(focus,dx,dy);
            Tone(0);
            return true;
        }

        void EditControls(Vector2 pos)
        {
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.JoystickButton1)) {
                Activate(listening>=0?"keyKeep":"keyDiscard");
                return;
            }
            if(listening>=0 && contested==KeyCode.None) {
                if(Input.GetMouseButtonDown(0) && options.Count==1 && options[0].Bounds.Contains(pos))
                    Activate("keyKeep");
                else if(Input.anyKeyDown) ListenForKey(FightKeys.PressedKey());
                return;
            }
            if(!NavigateSheet()) Navigate(pos,false);
        }

        static readonly string[] KeyIds={
            "keyUp","keyLeft","keyDown","keyRight","keyHit","keyDodge","keyDash","keySlam",
            "keyLaugh","keySorry","keyBravo","keyNo","keyHistoryKey","keyExtra"
        };
        static readonly int[] KeyOrder={4,13,5,6,7,8,9,10,11,12,0,1,2,3};

        bool TurnControls => page==Page.Home || game?.Turn!=null;
        string ControlName(int slot)
        {
            if(slot<FightKeys.Attack) return "무작위 이동 "+(slot+1);
            if(!TurnControls) return FightKeys.Names[slot];
            if(slot==FightKeys.ExtraAttack) return "휘두르기 보조 키";
            return slot>=FightKeys.Attack && slot<=FightKeys.Slam?Gestures[slot-FightKeys.Attack]:FightKeys.Names[slot];
        }

        void ControlSheet()
        {
            ui.Box(0,0,1600,900,Ink,0,.88f);
            ui.Box(96,53,1408,806,Ink,24);
            ui.Box(92,44,1416,808,Milk,24);
            ui.Box(98,50,1404,796,Ink,22);
            ui.Badge(158,83,245,60,Sun);
            ui.Words("전투 키 바꾸기",159,81,245,61,29,Ink);
            if(ShowMenuClock && listening<0) {
                MenuClock(438,80);
                ui.Words("저장하면 바로 적용돼.",1068,80,363,62,25,Milk,TextAnchor.MiddleRight);
            } else ui.Words(network && page==Page.Game?"온라인 경기 진행 중   ·   저장하면 바로 적용돼.":
                "바꿀 동작을 고르고 새 키를 눌러 줘.",438,74,1011,74,28,White,TextAnchor.MiddleLeft);
            ui.Box(153,165,1294,3,Indigo);
            ui.Box(798,186,3,331,Indigo);
            ui.Words(TurnControls?"카드 동작":"전투 동작",167,173,554,43,26,Sun,TextAnchor.MiddleLeft);
            ui.Words("한마디와 기록",864,173,549,43,26,Aqua,TextAnchor.MiddleLeft);
            for(int i=0;i<10;i++) {
                int slot=KeyOrder[i];
                int x=i<5?169:865;
                int y=220+i%5*60;
                ui.Words(ControlName(slot),x,y,243,52,26,White,TextAnchor.MiddleLeft);
                Button(KeyIds[slot],FightKeys.Display(pendingKeys[slot]),x+263,y,286,51,Milk,25);
            }
            ui.Box(153,531,1294,3,Indigo);
            ui.Words("무작위 이동",165,546,315,39,26,Aqua,TextAnchor.MiddleLeft);
            ui.Words(TurnControls?"이동 효과가 나올 때 적용":"이동 방향은 무작위",165,582,316,35,21,White,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++) {
                int slot=KeyOrder[10+i];
                Button(KeyIds[slot],FightKeys.Display(pendingKeys[slot]),501+i*237,551,214,59,Milk,24);
            }
            ui.Box(153,640,1294,3,Indigo);
            Button("keyDefault","기본 배치",161,672,202,62,Milk,25);
            Button("keyArrows","방향키 + ZXC",382,672,221,62,Milk,25);
            Button("keyHistory",pendingKeys.ToggleHistory?"기록   누를 때마다 열기·닫기":"기록   누르는 동안 열기",623,672,390,62,Aqua,23);
            Button("keyDiscard","취소",1037,672,167,62,Indigo,26);
            Button("keySave","저장",1224,672,205,62,Sun,27);
            string note=presetSelected?"저장하면 모든 조작키가 이 배치로 바뀝니다.":
                TurnControls?"카드를 클릭하거나 단축키를 눌러 동작을 선택합니다.":"공격 키는 둘 중 하나만 누르세요.";
            ui.Words(note+"      ·      Esc  취소      ·      Enter  선택",153,750,1294,62,22,presetSelected?Sun:Slate);
            if(listening<0) return;

            ClearChoices(pending);
            ui.Box(0,0,1600,900,Ink,0,.81f);
            if(ShowMenuClock) {
                ui.Box(492,165,616,68,Ink,10);
                MenuClock(516,168);
            }
            ui.Badge(313,248,974,400,Milk,24);
            string title=ControlName(listening);
            if(contested==KeyCode.None) {
                ui.Words("‘"+title+"’에 쓸 키를 눌러 줘",353,280,894,76,39,Ink);
                ui.Words("지금은  "+FightKeys.Display(pendingKeys[listening]),356,357,888,56,28,Indigo);
                ui.Words(keyWarning!=""?keyWarning:"글자 · 숫자 · 방향키 · Space · Tab · Shift · Ctrl · 마우스",
                    347,423,906,60,24,keyWarning!=""?0xac2032:Indigo);
                Button("keyKeep","Esc   취소",602,514,396,73,Sun,28);
            } else {
                int other=pendingKeys.Owner(contested);
                ui.Words("이미 쓰는 키야. 서로 바꿀까?",354,280,892,76,38,Ink);
                ui.Words(title+"    →    "+FightKeys.Display(contested),355,363,890,56,28,Indigo);
                ui.Words(ControlName(other)+"    →    "+FightKeys.Display(pendingKeys[listening]),356,419,888,56,28,Indigo);
                Button("keyKeep","취소",454,514,312,73,Milk,28);
                Button("keySwap","맞바꾸기",833,514,312,73,Sun,28);
            }
        }
    }
}
