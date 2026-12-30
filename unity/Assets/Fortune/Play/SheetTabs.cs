using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] SheetPages={"장비","노선표","전투 기록","장비 조합","부업·합작","돌발 탑승","짝짝이","인계품","출동","직업병"};
        static readonly string[] SheetKeys={"","","","","F6","F7","F8","F10","H","K"};
        // Stable tab IDs are shared by the shortcuts and the old relay.
        const int PrimarySheets=4;
        const string DirectoryButton="nightSections";
        bool sheetDirectory;
        static readonly int[] SheetOrder={0,3,1,2,4,5,6,7,8,9};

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

        // Only the room can confirm a pick. A local stamp in transit is
        // distinct from both a pending input and an acknowledged choice.
        string PanelClock(out bool due)
        {
            var t=game.Turn;
            bool sending=Mailing(t);
            if(!t.Chosen(me) && (sending || automatic)) {
                due=false;
                return (sending?"보내는 중   ·   ":"자동 선택 중   ·   ")+t.Seconds+"초";
            }
            return ChoiceClock(t,me,out due);
        }

        static readonly KeyCode[] SheetShortcuts={
            KeyCode.F6,KeyCode.F7,KeyCode.F8,KeyCode.F10,KeyCode.H,KeyCode.K
        };
        static readonly string[] SheetLinks={
            "nightWork","nightRide","nightMix","nightCarry","nightTraffic","nightHabit"
        };

        void JumpSheet(int pageId,bool fromKeys=true)
        {
            if((uint)pageId>=SheetCount) return;
            sheetDirectory=false;
            nightTab=pageId;
            ForgetPreview();
            // The close button, then four tabs, then the directory.
            focus=1+Mathf.Min(PrimarySheets,System.Array.IndexOf(SheetOrder,pageId));
            if(fromKeys) focusMouse=false;
            ClearChoices(options);
        }

        void ToggleDirectory()
        {
            if(!ReadingNight || SheetCount<=PrimarySheets) return;
            sheetDirectory=!sheetDirectory;
            ForgetPreview();
            focus=sheetDirectory?PrimarySheets+2+Mathf.Max(0,nightTab-PrimarySheets):PrimarySheets+1;
            ClearChoices(options);
        }

        bool DirectoryKeys(System.Func<KeyCode,bool> down)
        {
            int start=PrimarySheets+2;
            if(focus<start) return false;
            int last=start+SheetCount-PrimarySheets-1;
            if(down(KeyCode.UpArrow)) focus=focus<start+2?start-1:focus-2;
            else if(down(KeyCode.DownArrow)) focus=focus+2<=last?focus+2:0;
            else return false;
            focusMouse=false;
            Tone(0);
            return true;
        }

        void SeatInSheet(int seat)
        {
            ForgetPreview();
            nightSeat=seat; baseSkillView=false; actLeg=billLeg=cupLeg=courtLeg=kickLeg=pitcherSeat=tuneLeg=-1;
            if(nightTab==1 || nightTab==2 || nightTab==7 || nightTab==8) nightTab=0;
        }

        bool ReadSheetKeys(System.Func<KeyCode,bool> down,System.Func<KeyCode,bool> held)
        {
            bool open=ReadingNight;
            if(!open) sheetDirectory=false;
            if(down(KeyCode.Home) && options.Exists(c=>c.Id=="nightPrevious")) {
                Activate("nightPrevious");
                return true;
            }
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
                else if(!sheetDirectory && nightTab==i+4) NightSheet(false);
                else {
                    if(i==3) caseView=-1;
                    if(sample!=null && ((sample.Mix || sample.Bonus || sample.Rescue || sample.Drink || sample.Charm || sample.Dodge || sample.Kick || sample.Tune) && i==2 || sample.Habit && i==5)) nightSeat=sample.Employee;
                    if(sample!=null && sample.Tune && i==2 && HaveTools && !tunePanel) SwitchTools();
                    JumpSheet(i+4);
                }
                return true;
            }
            if(!open) return false;
            for(int i=0;i<game.Count;i++) {
                if(!down(KeyCode.Alpha1+i) && !down(KeyCode.Keypad1+i)) continue;
                if(sheetDirectory) JumpSheet(0);
                SeatInSheet(i); return true;
            }
            if(down(KeyCode.PageDown) || down(KeyCode.PageUp)) {
                JumpSheet(ShiftTab(nightTab,SheetCount,down(KeyCode.PageDown)?1:-1));
                return true;
            }
            if(sheetDirectory) return DirectoryKeys(down);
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
                SelectClosest(down(KeyCode.Comma)); return true;
            }
            if(nightTab==1 && !Trip.IsRehearsal && (down(KeyCode.LeftBracket) || down(KeyCode.RightBracket))) {
                ShiftStop(down(KeyCode.LeftBracket)?-1:1); return true;
            }
            return false;
        }

        enum GearPage { Outfit, Drink, Pendant, Court, Shoe, Repair }

        // Use the visible panel to label F8, including while another tab is open.
        GearPage CurrentGear => tunePanel && HaveTools?GearPage.Repair:
            kickPanel && HaveShoes?GearPage.Shoe:dodgePanel && HaveCourt?GearPage.Court:
            charmPanel && HavePendants?GearPage.Pendant:drinkPanel && Trip.Drinks?GearPage.Drink:GearPage.Outfit;

        string SheetTitle(int id)
        {
            if(id==4 && Trip.Tandems && duetSheet) return NightTandem.Title;
            if(id!=6) return SheetPages[id];
            switch(CurrentGear) {
                case GearPage.Repair: return NightTune.Title;
                case GearPage.Shoe: return NightKick.Title;
                case GearPage.Court: return NightDodge.Title;
                case GearPage.Pendant: return NightCharm.Title;
                case GearPage.Drink: return "리필 컵";
                default: return Trip.Rescues && NightRescue.Id(Trip.Kits[nightSeat])>=0?
                    NightRescue.Title:Trip.Bonuses?"옷 조합":SheetPages[id];
            }
        }

        void PageStrip()
        {
            bool extras=SheetCount>PrimarySheets;
            int step=extras?219:300;
            for(int i=0;i<PrimarySheets;i++) {
                int id=SheetOrder[i], x=46+i*step;
                bool active=!sheetDirectory && id==nightTab;
                bool hot=Area("nightTab"+id,x,105,step-14,67);
                ui.Badge(x,105,step-14,67,active?Sun:hot?Milk:Indigo,11);
                ui.Words(SheetPages[id],x+6,104,step-26,67,27,hot||active?Ink:White);
                if(active || hot) ui.Box(x,171,step-14,5,hot?Aqua:Sun);
            }
            if(!extras) return;
            bool here=nightTab>=PrimarySheets;
            bool over=Area(DirectoryButton,922,105,309,67);
            int fill=over?Milk:sheetDirectory?Aqua:here?Sun:Indigo;
            ui.Badge(922,105,309,67,fill,11);
            string title=sheetDirectory?"목록 접기":here?SheetKeys[nightTab]+"   "+SheetTitle(nightTab):"더 보기";
            ui.Words(title,938,104,240,67,26,fill==Indigo?Aqua:Ink);
            ui.Words(sheetDirectory?"‹":"›",1176,101,45,67,38,fill==Indigo?Aqua:Ink);
            if(here || over) ui.Box(922,171,309,5,over?Aqua:Sun);
        }

        const float SmallRide=.39f, RideBase=30;
        static float RideOffset(int leg) => leg==1 || leg==5?7:0;
        static RideMotion DirectoryVehicle(int zone,int x,int y) =>
            new RideMotion(new RoadMotion(zone,x,y+33,.54f));

        void DirectoryArt(int id,int x,int y)
        {
            switch(id) {
                case 4: ui.Clapper(1,x,y,110,.8f,-7); break;
                case 5: StuntDisplay(game.Players[nightSeat].Hero,Trip.Leg,x+RideOffset(Trip.Leg),y+RideBase,SmallRide); break;
                case 6:
                    switch(CurrentGear) {
                        case GearPage.Repair: ui.RepairUnit(0,x,y,106,-5); break;
                        case GearPage.Shoe: ui.KickBoot(0,x,y,110,-8); break;
                        case GearPage.Court: ui.CourtBall(0,x,y,102,-5); break;
                        case GearPage.Pendant: CharmPin(Trip.Zones[Trip.Leg-1],x,y,107,-6); break;
                        case GearPage.Drink: ui.SodaCup(0,x,y,103,0,-8); break;
                        default: ui.Item(2*C.Category.Length+9,x,y,103,1,-8); break;
                    }
                    break;
                case 7: Trunk(ui,new Vector2(x,y),0,108,6); break;
                case 8: ui.Midway(DirectoryVehicle(Trip.Zone,x,y)); break;
                case 9: ui.HabitPin(1,x,y,108,-6); break;
            }
        }

        string PageHint(int id)
        {
            switch(id) {
                case 4: return Trip.Tandems && duetSheet?"같이 나간 기술과 두 사람의 역할":Trip.Tandems?"부업 도장과 동료 합작기":"부업 조건과 모은 도장";
                case 5: return "놀이기구를 탈 조건과 위력";
                case 6:
                    switch(CurrentGear) {
                        case GearPage.Repair: return "누가 어떤 기계를 고쳤는지";
                        case GearPage.Shoe: return "신발과 세 번째 특성이 정한 슛";
                        case GearPage.Court: return "공을 던진 친구와 맞은 상대";
                        case GearPage.Pendant: return "지난 보스가 남긴 키링 효과";
                        case GearPage.Drink: return "넘친 회복량으로 터지는 효과";
                        default: return "입은 장비로 일어나는 일";
                    }
                case 7: return "앞 구역에서 보낸 짐과 배달 결과";
                case 8: return "어느 길에 무슨 차가 나타났는지";
                default: return "직원별 직업병과 발동 조건";
            }
        }

        void InspectDirectory()
        {
            for(int id=PrimarySheets;id<SheetCount;id++) {
                int index=id-PrimarySheets;
                int x=44+index%2*765, y=230+index/2*194;
                bool hot=Area("nightTab"+id,x,y,732,166);
                bool here=nightTab==id;
                if(hot || here) ui.Box(x-6,y-6,744,178,hot?Aqua:Sun,10);
                ui.Box(x,y,732,166,Ink,10);
                ui.Box(x+5,y+5,722,156,hot?White:here?0xffedac:Milk,8);
                ui.Box(x+16,y+15,151,136,0xe4e6f3,5);
                DirectoryArt(id,x+91,y+81);
                ui.Badge(x+192,y+28,88,51,Ink,7);
                ui.Words(SheetKeys[id],x+192,y+27,88,51,26,Sun);
                ui.Words(SheetTitle(id),x+302,y+18,344,68,34,Ink,Left);
                ui.Words(PageHint(id),x+194,y+87,467,55,24,Indigo,Left);
                ui.Words("›",x+655,y+43,63,72,49,Ink);
            }
            ui.Words("1~4   동료 장비        PgUp / PgDn   탭 이동        Enter   선택",125,810,1350,60,24,White);
        }

        void SheetHeader()
        {
            var n=Trip;
            NightTop(n.IsRehearsal?"연습 정보":"모험 정보",
                C.Zone[n.Zone]+"   /   "+(Street?n.Mission:C.Stage[n.Enemy]),592);
            bool timed=network && game.Picking, due=false;
            string status=timed?PanelClock(out due):game.Phase==Phase.Result?"경기 종료":
                network?"온라인 진행 중":nightSheet?"일시 정지":"전투 중";
            bool urgent=due && game.Turn.Seconds<=3;
            if(timed) {
                float left=1f-(float)game.Turn.Waited/(TurnTable.OnlineSeconds*Frame.Rate);
                ui.Box(949,74,358,6,Indigo);
                ui.Box(949,74,358*left,6,urgent?Coral:due?Sun:Aqua);
            }
            ui.Words(status,925,13,385,62,24,urgent?Coral:due?Sun:Aqua,Right);
            Button("nightClose",due?"고르러 가기":"Esc    닫기",1343,20,212,61,due?Sun:Milk,24);
            ui.Box(0,91,1600,99,Ink,0,.94f);
            PageStrip();
            string detail=n.IsStreetTrial?n.SingleStreet?PracticeName(n):"통과 "+(n.Wins-(PendingWin?1:0))+" / 3":n.IsRehearsal?"보스 연습":
                n.Played+"번째 경기   ·   승차권 "+TicketDisplay+"장";
            ui.Words(detail,1267,95,283,40,20,White,Right);
            ui.Words(timed?"준비  "+game.Turn.Ready+" / "+game.Count+"명":RuleName(game.Rule)+"   ·   PgUp / PgDn",
                1267,139,283,41,19,Slate,Right);
        }
    }
}
