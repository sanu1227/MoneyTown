using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] SheetPages={"장비","노선표","전투 기록","조합 확률","부업·합작","돌발 탑승","짝짝이","인계품","출동","직업병"};
        static readonly string[] SheetKeys={"","","","","F6","F7","F8","F10","H","K"};
        // Stable tab IDs are shared by the shortcuts and the old relay.
        static readonly int[] SheetOrder={0,3,6,7,9,1,2,4,5,8};

        static int ShiftTab(int current,int count,int step)
        {
            int column=System.Array.IndexOf(SheetOrder,current);
            for(int i=0;i<SheetOrder.Length;i++) {
                column=(column+SheetOrder.Length+step)%SheetOrder.Length;
                if(SheetOrder[column]<count) return SheetOrder[column];
            }
            return 0;
        }

        static string ChoiceClock(TurnState turn,int seat,out bool due)
        {
            due=!turn.Chosen(seat);
            return (due?"자동 선택까지  ":"선택 완료   ·   ")+turn.Seconds+"초";
        }

        static readonly KeyCode[] SheetShortcuts={
            KeyCode.F6,KeyCode.F7,KeyCode.F8,KeyCode.F10,KeyCode.H,KeyCode.K
        };
        static readonly string[] SheetLinks={
            "nightWork","nightRide","nightMix","nightCarry","nightTraffic","nightHabit"
        };

        void JumpSheet(int pageId)
        {
            nightTab=pageId;
            string id="nightTab"+pageId;
            focus=1;
            for(int i=1;i<options.Count;i++) if(options[i].Id==id) { focus=i; break; }
            focusMouse=false;
        }

        void SeatInSheet(int seat)
        {
            nightSeat=seat; baseSkillView=false; actLeg=billLeg=cupLeg=courtLeg=kickLeg=pitcherSeat=tuneLeg=-1;
            if(nightTab==1 || nightTab==2 || nightTab==7 || nightTab==8) nightTab=0;
        }

        bool ReadSheetKeys(System.Func<KeyCode,bool> down,System.Func<KeyCode,bool> held)
        {
            bool open=ReadingNight;
            if(open && (down(KeyCode.Escape) || down(KeyCode.JoystickButton1) ||
                down(KeyCode.I) || down(KeyCode.Tab) || down(keys[FightKeys.History]) ||
                historyOpen && !keys.ToggleHistory && !held(keys[FightKeys.History]))) {
                NightSheet(false);
                return true;
            }
            for(int i=0;i<SheetShortcuts.Length && i+4<SheetCount;i++) {
                var key=SheetShortcuts[i];
                if(!down(key) || !open && InFight && keys.Owner(key)>=0) continue;
                if(!open) Activate(SheetLinks[i]);
                else if(nightTab==i+4) NightSheet(false);
                else {
                    if(i==3) caseView=-1;
                    if(sample!=null && ((sample.Mix || sample.Bonus || sample.Rescue || sample.Drink || sample.Charm || sample.Dodge || sample.Kick || sample.Tune) && i==2 || sample.Habit && i==5)) nightSeat=sample.Employee;
                    if(sample!=null && sample.Tune && i==2 && HaveTools && !tunePanel) SwitchTools();
                    JumpSheet(i+4);
                }
                return true;
            }
            if(!open) return false;
            if(nightTab==6 && HaveTools) {
                if(down(KeyCode.F)) { SwitchTools(); return true; }
                if(tunePanel && (down(KeyCode.LeftBracket) || down(KeyCode.RightBracket))) {
                    MoveTech(down(KeyCode.LeftBracket)?-1:1); return true;
                }
            }
            if(nightTab==6 && HaveShoes && down(KeyCode.E)) { SwitchShoes(); return true; }
            if(nightTab==6 && HaveCourt) {
                if(down(KeyCode.Z)) { SwitchCourt(); return true; }
                if(dodgePanel && (down(KeyCode.LeftBracket) || down(KeyCode.RightBracket))) {
                    ShiftPitcher(down(KeyCode.LeftBracket)?-1:1); return true;
                }
            }
            if(nightTab==6 && HavePendants && down(KeyCode.Q)) {
                SwitchPendants(); return true;
            }
            if(nightTab==6 && Trip.Drinks && down(KeyCode.G)) {
                SwitchCups(); return true;
            }
            if(nightTab==4 && Trip.Tandems && down(KeyCode.J)) {
                ToggleActSheet(); return true;
            }
            if(nightTab==1 && !Trip.IsRehearsal && (down(KeyCode.Comma) || down(KeyCode.Period))) {
                SelectUpset(down(KeyCode.Comma)); return true;
            }
            if(nightTab==1 && !Trip.IsRehearsal && (down(KeyCode.LeftBracket) || down(KeyCode.RightBracket))) {
                ShiftStop(down(KeyCode.LeftBracket)?-1:1); return true;
            }
            for(int i=0;i<game.Count;i++) {
                if(!down(KeyCode.Alpha1+i) && !down(KeyCode.Keypad1+i)) continue;
                SeatInSheet(i); return true;
            }
            if(down(KeyCode.PageDown) || down(KeyCode.PageUp)) {
                JumpSheet(ShiftTab(nightTab,SheetCount,down(KeyCode.PageDown)?1:-1));
                return true;
            }
            return false;
        }

        void SheetHeader()
        {
            var n=Trip;
            NightTop(n.IsRehearsal?"연습 직원증":"원정 직원증",
                C.Zone[n.Zone]+"   /   "+(Street?n.Mission:C.Stage[n.Enemy]),592);
            bool timed=network && game.Picking, due=false;
            string status=timed?ChoiceClock(game.Turn,me,out due):game.Phase==Phase.Result?"이번 원정":
                network?"온라인 진행 중":nightSheet?"읽는 동안 멈춤":"실시간으로 보는 중";
            bool urgent=due && game.Turn.Seconds<=3;
            if(timed) {
                float left=1f-(float)game.Turn.Waited/(TurnTable.OnlineSeconds*Frame.Rate);
                ui.Box(949,74,358,6,Indigo);
                ui.Box(949,74,358*left,6,urgent?Coral:due?Sun:Aqua);
            }
            ui.Words(status,925,13,385,62,24,urgent?Coral:due?Sun:Aqua,Right);
            Button("nightClose",due?"고르러 가기":"Esc    닫기",1343,20,212,61,due?Sun:Milk,24);
            ui.Box(0,91,1600,99,Ink,0,.94f);
            for(int row=0;row<2;row++) {
                int number=0,which=5*row;
                for(int i=which;i<which+5;i++) if(SheetOrder[i]<SheetCount) number++;
                int hue=row==0?Aqua:Sun;
                float y=93+row*48;
                ui.Box(44,y,112,42,hue,6);
                ui.Words(row==0?"빌드":"원정",45,y-1,108,43,22,Ink);
                float pitch=1100f/number;
                int col=0;
                for(int i=which;i<which+5;i++) {
                    int id=SheetOrder[i];
                    if(id>=SheetCount) continue;
                    float x=168+pitch*col++, w=pitch-10;
                    bool chosen=id==nightTab,hot=Area("nightTab"+id,x,y,w,42);
                    bool secondary=id>=4 && !hot && !chosen;
                    int ink=hot || chosen?Ink:secondary?Slate:White;
                    if(!secondary) ui.Box(x,y,w,42,hot?Milk:chosen?hue:Indigo,7);
                    string key=SheetKeys[id];
                    float pad=0;
                    if(key!="") {
                        pad=50;
                        ui.Box(x+10,y+6,49,30,secondary?Indigo:Ink,3);
                        ui.Words(key,x+11,y+5,46,31,18,hue);
                    }
                    ui.Words(id==4 && Trip.Tandems && duetSheet?NightTandem.Title:id==6 && tunePanel && HaveTools?NightTune.Title:id==6 && kickPanel && HaveShoes?NightKick.Title:id==6 && dodgePanel && HaveCourt?NightDodge.Title:id==6 && charmPanel && HavePendants?NightCharm.Title:id==6 && drinkPanel && Trip.Drinks?"리필 컵":id==6 && Trip.Bonuses?"옷 조합":SheetPages[id],x+pad+3,y-1,w-pad-6,43,22,ink);
                }
            }
            string detail=n.IsStreetTrial?n.SingleStreet?PracticeName(n):"통과 "+(n.Wins-(PendingWin?1:0))+" / 3":n.IsRehearsal?"보스 연습":
                n.Played+"번째 경기   ·   승차권 "+TicketDisplay+"장";
            ui.Words(detail,1267,95,283,40,20,White,Right);
            ui.Words(timed?"준비  "+game.Turn.Ready+" / "+game.Count+"명":RuleName(game.Rule)+"   ·   PgUp / PgDn",
                1267,139,283,41,19,Slate,Right);
        }
    }
}
